using System.ComponentModel.DataAnnotations;
using OPlenty.Shared.Enums;

namespace OPlenty.Shared.Dtos;

// ---------- Módulo 1: Terrenos / Lotes ----------

public class LandLotDto
{
    public int Id { get; set; }
    public int FarmId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal AreaHectares { get; set; }
    public string? Location { get; set; }
    public string? BoundaryGeoJson { get; set; }
    public LotHealthStatus HealthStatus { get; set; }
    public decimal MoistureThresholdPct { get; set; }
    public decimal EstimatedMonthlyProfitUsd { get; set; }
    public SensorReadingDto? LatestReading { get; set; }
    public List<CropDto> Crops { get; set; } = new();
    public List<IoTNodeDto> Nodes { get; set; } = new();
    public int OpenAlerts { get; set; }
}

public class LandLotUpsertDto
{
    /// <summary>Si se omite, se asigna la finca por defecto.</summary>
    public int? FarmId { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Range(0.01, 100000)]
    public decimal AreaHectares { get; set; }

    [StringLength(200)]
    public string? Location { get; set; }

    public string? BoundaryGeoJson { get; set; }

    public LotHealthStatus? HealthStatus { get; set; }

    [Range(0, 100)]
    public decimal MoistureThresholdPct { get; set; } = 45m;

    [Range(0, 100000000)]
    public decimal EstimatedMonthlyProfitUsd { get; set; }
}

public class SensorReadingDto
{
    public long Id { get; set; }
    public int IoTNodeId { get; set; }
    public string? NodeCode { get; set; }
    public int LandLotId { get; set; }
    public decimal SoilMoisturePct { get; set; }
    public decimal TemperatureC { get; set; }
    public DateTime RecordedAt { get; set; }
}

// ---------- Módulo 1: Cultivos ----------

public class CropDto
{
    public int Id { get; set; }
    public int LandLotId { get; set; }
    public string? LandLotName { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Variety { get; set; }
    public decimal AreaHectares { get; set; }
    public DateTime PlantingDate { get; set; }
    public string? PhenologicalStage { get; set; }
    public string? RecommendedAction { get; set; }
}

public class CropUpsertDto
{
    [Required]
    public int LandLotId { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Variety { get; set; }

    [Range(0.01, 100000)]
    public decimal AreaHectares { get; set; }

    public DateTime PlantingDate { get; set; } = DateTime.UtcNow.Date;

    [StringLength(80)]
    public string? PhenologicalStage { get; set; }

    [StringLength(300)]
    public string? RecommendedAction { get; set; }
}
