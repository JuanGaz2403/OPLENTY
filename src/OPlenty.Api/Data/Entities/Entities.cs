using OPlenty.Shared.Enums;

namespace OPlenty.Api.Data.Entities;

public class Farm
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public decimal TotalHectares { get; set; }

    public ICollection<LandLot> LandLots { get; set; } = new List<LandLot>();
}

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
}

/// <summary>Módulo 1 CRUD — Terreno / Lote.</summary>
public class LandLot
{
    public int Id { get; set; }
    public int FarmId { get; set; }
    public Farm? Farm { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal AreaHectares { get; set; }
    public string? Location { get; set; }
    /// <summary>GeoJSON Polygon (coordenadas [lon, lat]).</summary>
    public string? BoundaryGeoJson { get; set; }
    public LotHealthStatus HealthStatus { get; set; }
    public decimal MoistureThresholdPct { get; set; }
    public decimal EstimatedMonthlyProfitUsd { get; set; }

    public ICollection<Crop> Crops { get; set; } = new List<Crop>();
    public ICollection<IoTNode> Nodes { get; set; } = new List<IoTNode>();
    public ICollection<SensorReading> Readings { get; set; } = new List<SensorReading>();
    public ICollection<FieldAlert> Alerts { get; set; } = new List<FieldAlert>();
    public AlertSettings? AlertSettings { get; set; }
}

/// <summary>Módulo 1 CRUD — Cultivo.</summary>
public class Crop
{
    public int Id { get; set; }
    public int LandLotId { get; set; }
    public LandLot? LandLot { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Variety { get; set; }
    public decimal AreaHectares { get; set; }
    public DateTime PlantingDate { get; set; }
    public string? PhenologicalStage { get; set; }
    public string? RecommendedAction { get; set; }
}

/// <summary>Módulo 2 CRUD — Sensores y cámaras.</summary>
public class IoTNode
{
    public int Id { get; set; }
    public int LandLotId { get; set; }
    public LandLot? LandLot { get; set; }
    public string Code { get; set; } = string.Empty;
    public NodeType Type { get; set; }
    public NodeStatus Status { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int SamplingIntervalMinutes { get; set; }
    public DateTime? LastSeenAt { get; set; }

    public ICollection<SensorReading> Readings { get; set; } = new List<SensorReading>();
    public ICollection<CameraCapture> Captures { get; set; } = new List<CameraCapture>();
}

public class SensorReading
{
    public long Id { get; set; }
    public int IoTNodeId { get; set; }
    public IoTNode? IoTNode { get; set; }
    public int LandLotId { get; set; }
    public LandLot? LandLot { get; set; }
    public decimal SoilMoisturePct { get; set; }
    public decimal TemperatureC { get; set; }
    public DateTime RecordedAt { get; set; }
}

public class CameraCapture
{
    public int Id { get; set; }
    public int IoTNodeId { get; set; }
    public IoTNode? IoTNode { get; set; }
    public int LandLotId { get; set; }
    public LandLot? LandLot { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string AiSummaryTitle { get; set; } = string.Empty;
    public string? AiSummaryDetail { get; set; }
    public AlertSeverity? Severity { get; set; }
    public CaptureReviewStatus ReviewStatus { get; set; }
    public DateTime CapturedAt { get; set; }
}

/// <summary>Módulo 3 CRUD — Diagnóstico fitosanitario IA.</summary>
public class PhytosanitaryDiagnostic
{
    public int Id { get; set; }
    public int LandLotId { get; set; }
    public LandLot? LandLot { get; set; }
    public string CropName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? SymptomsText { get; set; }
    public string? DurationText { get; set; }
    public string? HsvJsonSummary { get; set; }
    public decimal? SoilMoistureSnapshot { get; set; }
    public decimal? TemperatureSnapshot { get; set; }
    public string AiResultTitle { get; set; } = string.Empty;
    public string AiResultDetail { get; set; } = string.Empty;
    /// <summary>JSON array de strings.</summary>
    public string? OtherPossibleCauses { get; set; }
    /// <summary>JSON array de strings.</summary>
    public string? RecommendedStepsJson { get; set; }
    public AlertSeverity? Severity { get; set; }
    public int? ConfidencePct { get; set; }
    public string? ModelUsed { get; set; }
    public bool UsedFallback { get; set; }
    public long LatencyMs { get; set; }
    public decimal EstimatedTokenSavingsPct { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>Módulo 3 CRUD — Alerta de campo.</summary>
public class FieldAlert
{
    public int Id { get; set; }
    public int LandLotId { get; set; }
    public LandLot? LandLot { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public AlertSeverity Severity { get; set; }
    public AlertStatus Status { get; set; }
    public decimal? SoilMoisturePct { get; set; }
    public decimal? TemperatureC { get; set; }
    public string? TechnicianNotes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}

/// <summary>Umbrales y notificaciones por lote.</summary>
public class AlertSettings
{
    public int Id { get; set; }
    public int LandLotId { get; set; }
    public LandLot? LandLot { get; set; }
    public decimal MoistureThresholdPct { get; set; }
    public AlertSeverity SeverityLevel { get; set; }
    public bool NotifyInApp { get; set; }
    public bool NotifyEmail { get; set; }
    public string? RecipientEmail { get; set; }
}
