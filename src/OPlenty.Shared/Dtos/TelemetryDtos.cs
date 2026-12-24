using System.ComponentModel.DataAnnotations;
using OPlenty.Shared.Enums;

namespace OPlenty.Shared.Dtos;

/// <summary>
/// Lectura IoT entrante. Identifica el nodo por <see cref="NodeCode"/> (p. ej. "SEN-01") o <see cref="IoTNodeId"/>;
/// alternativamente sólo <see cref="LandLotId"/> (se usa el primer sensor de suelo del lote).
/// </summary>
public class TelemetryIngestDto
{
    public int? IoTNodeId { get; set; }

    [StringLength(20)]
    public string? NodeCode { get; set; }

    public int? LandLotId { get; set; }

    [Range(0, 100)]
    public decimal SoilMoisturePct { get; set; }

    [Range(-20, 70)]
    public decimal TemperatureC { get; set; }

    public DateTime? RecordedAt { get; set; }
}

public class TelemetryIngestResultDto
{
    public long ReadingId { get; set; }
    public int LandLotId { get; set; }
    public string LandLotName { get; set; } = string.Empty;
    public string NodeCode { get; set; } = string.Empty;
    public decimal SoilMoisturePct { get; set; }
    public decimal TemperatureC { get; set; }
    public decimal MoistureThresholdPct { get; set; }
    public LotHealthStatus PreviousStatus { get; set; }
    public LotHealthStatus NewStatus { get; set; }
    public bool StatusChanged { get; set; }
    /// <summary>True si se creó una alerta nueva.</summary>
    public bool AlertTriggered { get; set; }
    /// <summary>Alerta creada o alerta abierta existente actualizada.</summary>
    public FieldAlertDto? Alert { get; set; }
    public string Message { get; set; } = string.Empty;
}
