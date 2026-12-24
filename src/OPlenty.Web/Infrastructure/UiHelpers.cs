using System.Globalization;
using OPlenty.Shared.Enums;

namespace OPlenty.Web.Infrastructure;

public static class UiHelpers
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-EC");

    /// <summary>Hora local de Ecuador (UTC-5) sin depender de TZ del SO.</summary>
    public static DateTime ToEcuadorTime(DateTime utc)
    {
        var value = utc.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(utc, DateTimeKind.Utc) : utc.ToUniversalTime();
        return value.AddHours(-5);
    }

    public static string FormatNumber(decimal value, string format = "0.#") => value.ToString(format, Es).Replace('.', ',');
    public static string FormatNumber(decimal? value, string format = "0.#") => value.HasValue ? FormatNumber(value.Value, format) : "s/d";
    public static string FormatUsd(decimal value) => $"$ {value.ToString("#,##0", Es).Replace(',', ' ')}";
    public static string FormatDateLong(DateTime utc) => ToEcuadorTime(utc).ToString("d MMMM yyyy", Es);
    public static string FormatTime(DateTime utc) => ToEcuadorTime(utc).ToString("HH:mm", Es);
    public static string FormatStamp(DateTime utc) => ToEcuadorTime(utc).ToString("dd/MM/yyyy · HH:mm", Es);

    /// <summary>Resuelve siempre a una imagen SVG local garantizada offline.</summary>
    public static string LotImage(string? cropName, string? lotName = null)
    {
        var text = $"{cropName} {lotName}".ToLowerInvariant();
        if (text.Contains("maíz") || text.Contains("maiz") || text.Contains("lote 1"))
            return "/images/lote-1-maiz.svg";
        if (text.Contains("trigo") || text.Contains("lote 2"))
            return "/images/lote-2-trigo.svg";
        if (text.Contains("tomate") || text.Contains("lote 3"))
            return "/images/lote-3-tomate.svg";
        return "/images/lote-1-maiz.svg";
    }

    public static string CaptureImage(string? cameraCode, string? cropName, string? lotName)
    {
        var code = (cameraCode ?? string.Empty).ToUpperInvariant();
        return code switch
        {
            "CAM-01" => "/images/lote-1-maiz.svg",
            "CAM-02" => "/images/lote-2-trigo.svg",
            "CAM-03" => "/images/lote-3-tomate.svg",
            _ => LotImage(cropName, lotName)
        };
    }

    public static string StatusBadgeClass(LotHealthStatus status) => status switch
    {
        LotHealthStatus.Optimo => "badge-optimo",
        LotHealthStatus.Alerta => "badge-alerta",
        _ => "badge-critico"
    };

    public static string SeverityBadgeClass(AlertSeverity? severity) => severity switch
    {
        AlertSeverity.Critica => "badge-critico",
        AlertSeverity.Alta => "badge-alerta",
        AlertSeverity.Alerta => "badge-alerta",
        _ => "badge-optimo"
    };

    public static string AlertStatusBadgeClass(AlertStatus status) => status switch
    {
        AlertStatus.Pendiente => "badge-neutral",
        AlertStatus.EnRevision => "badge-alerta",
        AlertStatus.Atendida => "badge-optimo",
        _ => "badge-neutral"
    };

    public static string ReviewBadgeClass(CaptureReviewStatus status) => status switch
    {
        CaptureReviewStatus.Revisada => "badge-optimo",
        CaptureReviewStatus.EnRevision => "badge-alerta",
        _ => "badge-neutral"
    };

    public static string ReviewLabel(CaptureReviewStatus status) => status switch
    {
        CaptureReviewStatus.Revisada => "Revisada",
        CaptureReviewStatus.EnRevision => "En revisión",
        _ => "Por revisar"
    };

    public static string NodeStatusBadgeClass(NodeStatus status) => status switch
    {
        NodeStatus.Activo => "badge-optimo",
        NodeStatus.Mantenimiento => "badge-alerta",
        _ => "badge-critico"
    };

    public static string NodeTypeLabel(NodeType type) => type == NodeType.CamaraCultivo ? "Cámara de cultivo" : "Sensor de suelo";
    public static string NodeStatusLabel(NodeStatus status) => status switch
    {
        NodeStatus.Activo => "Activo",
        NodeStatus.Mantenimiento => "Mantenimiento",
        _ => "Inactivo"
    };

    public static string LotColorHex(LotHealthStatus status) => status switch
    {
        LotHealthStatus.Optimo => "#22C55E",
        LotHealthStatus.Alerta => "#EAB308",
        _ => "#EF4444"
    };
}
