using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data;
using OPlenty.Api.Data.Entities;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;
using OPlenty.Shared.Rules;

namespace OPlenty.Api.Services;

/// <summary>Consultas agregadas de campo reutilizadas por Dashboard, Lotes y Asistente IA.</summary>
public interface IFieldInsightsService
{
    Task<List<LotSummaryDto>> GetLotSummariesAsync(CancellationToken ct = default);
    Task<SensorReading?> GetLatestReadingAsync(int landLotId, CancellationToken ct = default);
    Task<AlertCountersDto> GetAlertCountersAsync(CancellationToken ct = default);
    EconomicProjectionDto BuildEconomics(IEnumerable<LotSummaryDto> lots);
}

public class FieldInsightsService(OPlentyDbContext db) : IFieldInsightsService
{
    public async Task<List<LotSummaryDto>> GetLotSummariesAsync(CancellationToken ct = default)
    {
        var lots = await db.LandLots.AsNoTracking()
            .Include(l => l.Crops)
            .Include(l => l.Nodes)
            .OrderBy(l => l.Name)
            .ToListAsync(ct);

        var lotIds = lots.Select(l => l.Id).ToList();

        // Última lectura por lote (compatible con SQL Server y SQLite).
        var readings = await db.SensorReadings.AsNoTracking()
            .Where(r => lotIds.Contains(r.LandLotId))
            .GroupBy(r => r.LandLotId)
            .Select(g => g.OrderByDescending(r => r.RecordedAt).First())
            .ToListAsync(ct);

        var openAlerts = await db.FieldAlerts.AsNoTracking()
            .Where(a => a.Status == AlertStatus.Pendiente || a.Status == AlertStatus.EnRevision)
            .GroupBy(a => a.LandLotId)
            .Select(g => new { LotId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.LotId, x => x.Count, ct);

        return lots.Select(l =>
        {
            var latest = readings.FirstOrDefault(r => r.LandLotId == l.Id);
            var crop = l.Crops.OrderByDescending(c => c.PlantingDate).FirstOrDefault();
            return new LotSummaryDto
            {
                Id = l.Id,
                Name = l.Name,
                CropName = crop?.Name ?? "Sin cultivo",
                AreaHectares = l.AreaHectares,
                SoilMoisturePct = latest?.SoilMoisturePct,
                TemperatureC = latest?.TemperatureC,
                HealthStatus = l.HealthStatus,
                MoistureThresholdPct = l.MoistureThresholdPct,
                CameraCode = l.Nodes.FirstOrDefault(n => n.Type == NodeType.CamaraCultivo)?.Code,
                SensorCode = l.Nodes.FirstOrDefault(n => n.Type == NodeType.SensorSuelo)?.Code,
                RecommendedAction = crop?.RecommendedAction ?? HealthRules.RecommendedActionFor(l.HealthStatus),
                EstimatedMonthlyProfitUsd = l.EstimatedMonthlyProfitUsd,
                BoundaryGeoJson = l.BoundaryGeoJson,
                LastReadingAt = latest?.RecordedAt,
                OpenAlerts = openAlerts.GetValueOrDefault(l.Id)
            };
        }).ToList();
    }

    public Task<SensorReading?> GetLatestReadingAsync(int landLotId, CancellationToken ct = default) =>
        db.SensorReadings.AsNoTracking()
            .Include(r => r.IoTNode)
            .Where(r => r.LandLotId == landLotId)
            .OrderByDescending(r => r.RecordedAt)
            .FirstOrDefaultAsync(ct);

    public async Task<AlertCountersDto> GetAlertCountersAsync(CancellationToken ct = default)
    {
        var all = await db.FieldAlerts.AsNoTracking()
            .Select(a => new { a.Severity, a.Status })
            .ToListAsync(ct);

        var open = all.Where(a => a.Status.IsOpen()).ToList();
        return new AlertCountersDto
        {
            Critical = open.Count(a => a.Severity == AlertSeverity.Critica),
            High = open.Count(a => a.Severity == AlertSeverity.Alta),
            Warning = open.Count(a => a.Severity == AlertSeverity.Alerta),
            Active = open.Count,
            Resolved = all.Count(a => a.Status == AlertStatus.Atendida),
            Dismissed = all.Count(a => a.Status == AlertStatus.Descartada)
        };
    }

    public EconomicProjectionDto BuildEconomics(IEnumerable<LotSummaryDto> lots)
    {
        var items = lots.Select(l =>
        {
            var risk = l.HealthStatus switch
            {
                LotHealthStatus.Critico => 0.35m,
                LotHealthStatus.Alerta => 0.15m,
                _ => 0m
            };
            return new LotProfitDto
            {
                LotId = l.Id, LotName = l.Name, CropName = l.CropName,
                MonthlyProfitUsd = l.EstimatedMonthlyProfitUsd, RiskFactor = risk,
                AtRiskUsd = Math.Round(l.EstimatedMonthlyProfitUsd * risk, 2)
            };
        }).ToList();

        var total = items.Sum(i => i.MonthlyProfitUsd);
        var atRisk = items.Sum(i => i.AtRiskUsd);
        return new EconomicProjectionDto
        {
            TotalMonthlyProfitUsd = total,
            AtRiskMonthlyUsd = atRisk,
            ProtectedMonthlyUsd = total - atRisk,
            ProjectedAnnualProfitUsd = (total - atRisk) * 12,
            Lots = items
        };
    }
}
