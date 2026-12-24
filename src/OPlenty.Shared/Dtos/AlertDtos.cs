using System.ComponentModel.DataAnnotations;
using OPlenty.Shared.Enums;

namespace OPlenty.Shared.Dtos;

// ---------- Módulo 3: Alertas ----------

public class FieldAlertDto
{
    public int Id { get; set; }
    public int LandLotId { get; set; }
    public string? LandLotName { get; set; }
    public string? CropName { get; set; }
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

public class FieldAlertUpsertDto
{
    [Required]
    public int LandLotId { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public AlertSeverity Severity { get; set; } = AlertSeverity.Alta;
    public AlertStatus Status { get; set; } = AlertStatus.Pendiente;

    [Range(0, 100)]
    public decimal? SoilMoisturePct { get; set; }

    [Range(-20, 70)]
    public decimal? TemperatureC { get; set; }

    [StringLength(1000)]
    public string? TechnicianNotes { get; set; }
}

/// <summary>Cambio de estado: Pendiente → EnRevision → Atendida | Descartada.</summary>
public class AlertStatusUpdateDto
{
    public AlertStatus Status { get; set; }

    [StringLength(1000)]
    public string? TechnicianNotes { get; set; }
}

public class AlertCountersDto
{
    public int Critical { get; set; }
    public int High { get; set; }
    public int Warning { get; set; }
    public int Active { get; set; }
    public int Resolved { get; set; }
    public int Dismissed { get; set; }
}

// ---------- Umbrales y notificaciones ----------

public class AlertSettingsDto
{
    public int Id { get; set; }
    public int LandLotId { get; set; }
    public string? LandLotName { get; set; }
    public string? CropName { get; set; }
    public decimal MoistureThresholdPct { get; set; }
    public AlertSeverity SeverityLevel { get; set; }
    public bool NotifyInApp { get; set; }
    public bool NotifyEmail { get; set; }
    public string? RecipientEmail { get; set; }
}

public class AlertSettingsUpdateDto
{
    [Range(0, 100)]
    public decimal MoistureThresholdPct { get; set; }

    public AlertSeverity SeverityLevel { get; set; } = AlertSeverity.Alta;
    public bool NotifyInApp { get; set; } = true;
    public bool NotifyEmail { get; set; }

    [EmailAddress]
    public string? RecipientEmail { get; set; }
}
