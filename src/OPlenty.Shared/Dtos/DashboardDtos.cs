using OPlenty.Shared.Enums;

namespace OPlenty.Shared.Dtos;

public class FarmDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public decimal TotalHectares { get; set; }
    public int LotCount { get; set; }
}

public class WeatherDto
{
    public string Location { get; set; } = string.Empty;
    public string Condition { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal TemperatureC { get; set; }
    public decimal WindSpeedKmh { get; set; }
    public string WindDirection { get; set; } = string.Empty;
    public int RainProbabilityPct { get; set; }
    public int? HumidityPct { get; set; }
    public string? IconCode { get; set; }
    /// <summary>"OpenWeatherMap" o "Simulado" (fallback local).</summary>
    public string Source { get; set; } = string.Empty;
    public DateTime ObservedAt { get; set; }
}

/// <summary>Resumen compacto de un lote para tarjetas del dashboard, mapa y asistente.</summary>
public class LotSummaryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CropName { get; set; } = string.Empty;
    public decimal AreaHectares { get; set; }
    public decimal? SoilMoisturePct { get; set; }
    public decimal? TemperatureC { get; set; }
    public LotHealthStatus HealthStatus { get; set; }
    public decimal MoistureThresholdPct { get; set; }
    public string? CameraCode { get; set; }
    public string? SensorCode { get; set; }
    public string? RecommendedAction { get; set; }
    public decimal EstimatedMonthlyProfitUsd { get; set; }
    public string? BoundaryGeoJson { get; set; }
    public DateTime? LastReadingAt { get; set; }
    public int OpenAlerts { get; set; }
}

public class LotProfitDto
{
    public int LotId { get; set; }
    public string LotName { get; set; } = string.Empty;
    public string CropName { get; set; } = string.Empty;
    public decimal MonthlyProfitUsd { get; set; }
    /// <summary>Fracción de la utilidad expuesta a pérdida según el estado (0, 0.15, 0.35).</summary>
    public decimal RiskFactor { get; set; }
    public decimal AtRiskUsd { get; set; }
}

public class EconomicProjectionDto
{
    public decimal TotalMonthlyProfitUsd { get; set; }
    public decimal AtRiskMonthlyUsd { get; set; }
    public decimal ProtectedMonthlyUsd { get; set; }
    public decimal ProjectedAnnualProfitUsd { get; set; }
    public string Currency { get; set; } = "USD";
    public List<LotProfitDto> Lots { get; set; } = new();
}

public class PriorityBannerDto
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string ActionLabel { get; set; } = "Consultar al asistente →";
    public LotHealthStatus Level { get; set; }
}

public class DashboardSummaryDto
{
    public FarmDto Farm { get; set; } = new();
    public decimal AvgSoilMoisturePct { get; set; }
    public decimal AvgTemperatureC { get; set; }
    public WeatherDto Weather { get; set; } = new();
    public List<LotSummaryDto> Lots { get; set; } = new();
    public EconomicProjectionDto Economics { get; set; } = new();
    public AlertCountersDto Alerts { get; set; } = new();
    public PriorityBannerDto? PriorityBanner { get; set; }
    public DateTime LastUpdatedAt { get; set; }
}
