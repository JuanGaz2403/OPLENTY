using System.Globalization;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;
using OPlenty.Shared.Rules;
using SQLite;

namespace OPlenty.Mobile.Models;

[Table("CachedLandLots")]
public class CachedLandLot
{
    [PrimaryKey]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CropName { get; set; } = string.Empty;
    public double AreaHectares { get; set; }
    public double? SoilMoisturePct { get; set; }
    public double? TemperatureC { get; set; }
    public string HealthStatus { get; set; } = nameof(LotHealthStatus.Optimo);
    public double MoistureThresholdPct { get; set; }
    public string? CameraCode { get; set; }
    public string? SensorCode { get; set; }
    public string? RecommendedAction { get; set; }
    public string? BoundaryGeoJson { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

[Table("CachedFieldAlerts")]
public class CachedFieldAlert
{
    [PrimaryKey]
    public int Id { get; set; }
    public int LandLotId { get; set; }
    public string LandLotName { get; set; } = string.Empty;
    public string CropName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Severity { get; set; } = nameof(AlertSeverity.Alta);
    public string Status { get; set; } = nameof(AlertStatus.Pendiente);
    public double? SoilMoisturePct { get; set; }
    public double? TemperatureC { get; set; }
    public string? TechnicianNotes { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

[Table("PendingInspections")]
public class PendingInspection
{
    [PrimaryKey, AutoIncrement]
    public int LocalId { get; set; }
    public int LandLotId { get; set; }
    public string LandLotName { get; set; } = string.Empty;
    public string CropName { get; set; } = string.Empty;
    public string SymptomsText { get; set; } = string.Empty;
    public string DurationText { get; set; } = string.Empty;
    public string? HsvJson { get; set; }
    public string? ImagePath { get; set; }
    /// <summary>"Pendiente" o "Sincronizada".</summary>
    public string SyncStatus { get; set; } = "Pendiente";
    public string? ResultTitle { get; set; }
    public string? ResultDetail { get; set; }
    public long LatencyMs { get; set; }
    public double EstimatedTokenSavingsPct { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SyncedAtUtc { get; set; }

    [Ignore]
    public bool IsPending => SyncStatus == "Pendiente";
    [Ignore]
    public string BadgeBgHex => IsPending ? "#FEF3C7" : "#E6F4EA";
    [Ignore]
    public string BadgeTextHex => IsPending ? "#B45309" : "#1B6E43";
    [Ignore]
    public string CreatedDisplay => CreatedAtUtc.AddHours(-5).ToString("dd/MM HH:mm", CultureInfo.InvariantCulture);
}

public class ChatBubbleItem
{
    public string Role { get; set; } = "assistant";
    public string Content { get; set; } = string.Empty;
    public string Meta { get; set; } = string.Empty;
    public bool IsUser => Role == "user";
    public bool IsAssistant => !IsUser;
    public string BubbleBgHex => IsUser ? "#1F6E43" : "#FFFFFF";
    public string BubbleTextHex => IsUser ? "#FFFFFF" : "#18221D";
    public string MetaTextHex => IsUser ? "#D4EBE0" : "#5B6660";
    public LayoutOptions Alignment => IsUser ? LayoutOptions.End : LayoutOptions.Start;
}

public class LotCardItem
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-EC");

    public LotSummaryDto Dto { get; init; } = new();
    public int Id => Dto.Id;
    public string Name => Dto.Name;
    public string CropName => Dto.CropName;
    public string Subtitle => $"{Dto.CropName} · {Dto.AreaHectares.ToString("0.#", Es).Replace('.', ',')} ha";
    public string CameraBadge => $"{Dto.CameraCode ?? "CAM"} · EN VIVO";
    public string MoistureText => Dto.SoilMoisturePct.HasValue ? $"{Dto.SoilMoisturePct.Value.ToString("0.#", Es)} %" : "s/d";
    public string TempText => Dto.TemperatureC.HasValue ? $"{Dto.TemperatureC.Value.ToString("0.#", Es)} °C" : "s/d";
    public string RecommendedAction => Dto.RecommendedAction ?? "Monitoreo activo.";
    public string StatusLabel => Dto.HealthStatus.ToDisplay();

    public string StatusBgHex => Dto.HealthStatus switch
    {
        LotHealthStatus.Optimo => "#E6F4EA",
        LotHealthStatus.Alerta => "#FEF3C7",
        _ => "#FEE2E2"
    };

    public string StatusTextHex => Dto.HealthStatus switch
    {
        LotHealthStatus.Optimo => "#1B6E43",
        LotHealthStatus.Alerta => "#B45309",
        _ => "#B91C1C"
    };

    public string ImageSourceName
    {
        get
        {
            var text = $"{Dto.CropName} {Dto.Name}".ToLowerInvariant();
            if (text.Contains("trigo") || text.Contains("lote 2")) return "lote_trigo.svg";
            if (text.Contains("tomate") || text.Contains("lote 3")) return "lote_tomate.svg";
            return "lote_maiz.svg";
        }
    }

    public override string ToString() => $"{Dto.Name} · {Dto.CropName}";
}

public class AlertCardItem
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-EC");

    public FieldAlertDto Dto { get; init; } = new();
    public int Id => Dto.Id;
    public string Header => $"{Dto.LandLotName} · {Dto.CropName ?? "Cultivo"}";
    public string Title => Dto.Title;
    public string Description => Dto.Description ?? string.Empty;
    public string EvidenceText => Dto.SoilMoisturePct.HasValue || Dto.TemperatureC.HasValue
        ? $"{Dto.SoilMoisturePct?.ToString("0.#", Es) ?? "s/d"} % humedad · {Dto.TemperatureC?.ToString("0.#", Es) ?? "s/d"} °C"
        : "Sin telemetría";
    public string SeverityLabel => Dto.Severity.ToDisplay();
    public string StatusLabel => Dto.Status.ToDisplay();
    public bool IsOpen => Dto.Status.IsOpen();

    public string SeverityBgHex => Dto.Severity switch
    {
        AlertSeverity.Critica => "#FEE2E2",
        _ => "#FEF3C7"
    };
    public string SeverityTextHex => Dto.Severity switch
    {
        AlertSeverity.Critica => "#B91C1C",
        _ => "#B45309"
    };
}
