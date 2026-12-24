using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data.Entities;
using OPlenty.Api.Infrastructure;
using OPlenty.Shared.Constants;
using OPlenty.Shared.Enums;

namespace OPlenty.Api.Data;

/// <summary>
/// Precarga el escenario exacto del prototipo (ARCHITECTURE.md §6) cuando la base está vacía.
/// </summary>
public static class SeedData
{
    public const string DemoPassword = "OPlenty2026!";

    public static async Task InitializeAsync(OPlentyDbContext db, ILogger logger, CancellationToken ct = default)
    {
        if (await db.Farms.AnyAsync(ct))
        {
            logger.LogInformation("SeedData: la base ya contiene datos; se omite la siembra.");
            return;
        }

        var now = DateTime.UtcNow;

        var farm = new Farm
        {
            Name = OPlentyConstants.DefaultFarmName,
            Location = OPlentyConstants.DefaultFarmLocation,
            TotalHectares = 27.4m
        };

        db.Users.AddRange(
            new User
            {
                FullName = "María Rodríguez",
                Email = "admin@tufinca.com",
                PasswordHash = PasswordHasher.Hash(DemoPassword),
                Role = UserRole.Administrador
            },
            new User
            {
                FullName = "Técnico de Campo",
                Email = "tecnico@tufinca.com",
                PasswordHash = PasswordHasher.Hash(DemoPassword),
                Role = UserRole.Tecnico
            });

        // Polígonos aproximados en Santo Domingo de Los Tsáchilas (GeoJSON usa [lon, lat]).
        var lot1 = BuildLot(farm, "Lote 1", 12.4m, "Sector norte · acceso principal",
            -79.2000, -0.2500, -79.1964, -0.2472, LotHealthStatus.Optimo, 50m, 3720m);
        var lot2 = BuildLot(farm, "Lote 2", 8.2m, "Sector centro · junto al reservorio",
            -79.1960, -0.2500, -79.1933, -0.2475, LotHealthStatus.Alerta, 45m, 1940m);
        var lot3 = BuildLot(farm, "Lote 3", 6.8m, "Sector sur · invernadero abierto",
            -79.1929, -0.2500, -79.19056, -0.2476, LotHealthStatus.Critico, 30m, 4080m);
        farm.LandLots = new List<LandLot> { lot1, lot2, lot3 };

        lot1.Crops.Add(new Crop
        {
            Name = "Maíz", Variety = "INIAP H-553", AreaHectares = 12.4m,
            PlantingDate = now.Date.AddDays(-68), PhenologicalStage = "V10 · Desarrollo vegetativo",
            RecommendedAction = "Crecimiento saludable. Mantener el riego."
        });
        lot2.Crops.Add(new Crop
        {
            Name = "Trigo", Variety = "INIAP Cojitambo", AreaHectares = 8.2m,
            PlantingDate = now.Date.AddDays(-52), PhenologicalStage = "Macollamiento",
            RecommendedAction = "Humedad baja. Programar riego hoy."
        });
        lot3.Crops.Add(new Crop
        {
            Name = "Tomate", Variety = "Chonto Santa Cruz", AreaHectares = 6.8m,
            PlantingDate = now.Date.AddDays(-45), PhenologicalStage = "Floración y cuajado",
            RecommendedAction = "Estrés hídrico. Revisar riego y hojas."
        });

        var cam1 = Node(lot1, "CAM-01", NodeType.CamaraCultivo, -0.24855, -79.19830, 30, now);
        var sen1 = Node(lot1, "SEN-01", NodeType.SensorSuelo, -0.24870, -79.19790, 15, now);
        var cam2 = Node(lot2, "CAM-02", NodeType.CamaraCultivo, -0.24870, -79.19480, 30, now);
        var sen2 = Node(lot2, "SEN-02", NodeType.SensorSuelo, -0.24885, -79.19450, 15, now);
        var cam3 = Node(lot3, "CAM-03", NodeType.CamaraCultivo, -0.24875, -79.19190, 30, now);
        var sen3 = Node(lot3, "SEN-03", NodeType.SensorSuelo, -0.24890, -79.19160, 15, now);

        // Telemetría inicial: historial de 24 h que termina exactamente en los valores del prototipo.
        AddHistory(lot1, sen1, now, [(74, 22.5m), (72, 23.0m), (71, 23.8m), (70, 24.6m), (69, 24.2m), (68, 24m)]);
        AddHistory(lot2, sen2, now, [(51, 24.0m), (49, 25.1m), (47, 26.0m), (45, 27.2m), (43, 27.5m), (42, 27m)]);
        AddHistory(lot3, sen3, now, [(39, 26.5m), (36, 28.0m), (33, 29.4m), (31, 30.8m), (29, 31.5m), (28, 31m)]);

        lot1.AlertSettings = Settings(50m);
        lot2.AlertSettings = Settings(45m);
        lot3.AlertSettings = Settings(30m);

        lot3.Alerts.Add(new FieldAlert
        {
            Title = "Estrés hídrico",
            Description = "Estrés hídrico — 28 % de humedad · 31 °C. La humedad del suelo está por debajo del umbral (30 %) en el cultivo de tomate en floración.",
            Severity = AlertSeverity.Critica,
            Status = AlertStatus.Pendiente,
            SoilMoisturePct = 28m,
            TemperatureC = 31m,
            CreatedAt = now.AddMinutes(-35)
        });
        lot2.Alerts.Add(new FieldAlert
        {
            Title = "Humedad baja",
            Description = "Humedad baja — 42 % de humedad · 27 °C. El trigo en macollamiento está por debajo del umbral configurado (45 %).",
            Severity = AlertSeverity.Alta,
            Status = AlertStatus.EnRevision,
            SoilMoisturePct = 42m,
            TemperatureC = 27m,
            TechnicianNotes = "Técnico en camino para verificar goteros del sector centro.",
            CreatedAt = now.AddHours(-2)
        });

        db.Farms.Add(farm);
        await db.SaveChangesAsync(ct);

        db.CameraCaptures.AddRange(
            new CameraCapture
            {
                IoTNodeId = cam3.Id, LandLotId = lot3.Id,
                ImageUrl = "/images/captures/cam-03-tomate.jpg",
                AiSummaryTitle = "Posible estrés hídrico",
                AiSummaryDetail = "Hojas con enrollamiento y pérdida de turgencia; 18 % de píxeles amarillentos en el análisis HSV. Coincide con 28 % de humedad y 31 °C.",
                Severity = AlertSeverity.Critica, ReviewStatus = CaptureReviewStatus.PorRevisar,
                CapturedAt = now.AddMinutes(-20)
            },
            new CameraCapture
            {
                IoTNodeId = cam2.Id, LandLotId = lot2.Id,
                ImageUrl = "/images/captures/cam-02-trigo.jpg",
                AiSummaryTitle = "Humedad baja; vigilar el cultivo",
                AiSummaryDetail = "Follaje mayormente verde con leve decoloración en puntas. Vigilar evolución tras el próximo riego.",
                Severity = AlertSeverity.Alta, ReviewStatus = CaptureReviewStatus.EnRevision,
                CapturedAt = now.AddHours(-1)
            },
            new CameraCapture
            {
                IoTNodeId = cam1.Id, LandLotId = lot1.Id,
                ImageUrl = "/images/captures/cam-01-maiz.jpg",
                AiSummaryTitle = "Sin anomalías visibles relevantes",
                AiSummaryDetail = "Cobertura verde uniforme (86 % de píxeles sanos). Desarrollo vegetativo acorde a la etapa.",
                Severity = null, ReviewStatus = CaptureReviewStatus.Revisada,
                CapturedAt = now.AddHours(-3)
            });

        await db.SaveChangesAsync(ct);
        logger.LogInformation("SeedData: Finca La Esperanza sembrada (3 lotes, 6 nodos, 2 alertas, 3 capturas, 2 usuarios).");
    }

    private static LandLot BuildLot(Farm farm, string name, decimal area, string location,
        double minLon, double minLat, double maxLon, double maxLat,
        LotHealthStatus status, decimal threshold, decimal profit) => new()
    {
        Farm = farm,
        Name = name,
        AreaHectares = area,
        Location = location,
        BoundaryGeoJson = Polygon(minLon, minLat, maxLon, maxLat),
        HealthStatus = status,
        MoistureThresholdPct = threshold,
        EstimatedMonthlyProfitUsd = profit
    };

    private static string Polygon(double minLon, double minLat, double maxLon, double maxLat)
    {
        static string P(double lon, double lat) => FormattableString.Invariant($"[{lon},{lat}]");
        return "{\"type\":\"Polygon\",\"coordinates\":[[" +
               string.Join(",", P(minLon, minLat), P(maxLon, minLat), P(maxLon, maxLat), P(minLon, maxLat), P(minLon, minLat)) +
               "]]}";
    }

    private static IoTNode Node(LandLot lot, string code, NodeType type, double lat, double lon, int interval, DateTime now)
    {
        var node = new IoTNode
        {
            Code = code, Type = type, Status = NodeStatus.Activo,
            Latitude = lat, Longitude = lon,
            SamplingIntervalMinutes = interval, LastSeenAt = now.AddMinutes(-2)
        };
        lot.Nodes.Add(node);
        return node;
    }

    private static void AddHistory(LandLot lot, IoTNode sensor, DateTime now, (int moisture, decimal temp)[] points)
    {
        for (var i = 0; i < points.Length; i++)
        {
            var hoursAgo = (points.Length - 1 - i) * 4;
            lot.Readings.Add(new SensorReading
            {
                IoTNode = sensor,
                SoilMoisturePct = points[i].moisture,
                TemperatureC = points[i].temp,
                RecordedAt = now.AddHours(-hoursAgo).AddMinutes(i == points.Length - 1 ? -5 : 0)
            });
        }
    }

    private static AlertSettings Settings(decimal threshold) => new()
    {
        MoistureThresholdPct = threshold,
        SeverityLevel = AlertSeverity.Alta,
        NotifyInApp = true,
        NotifyEmail = true,
        RecipientEmail = "admin@tufinca.com"
    };
}
