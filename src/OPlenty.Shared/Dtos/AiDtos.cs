using System.ComponentModel.DataAnnotations;
using OPlenty.Shared.Enums;

namespace OPlenty.Shared.Dtos;

/// <summary>
/// Resumen cromático HSV extraído localmente (SkiaSharp en MAUI o JS en Web).
/// Se envía a la IA en lugar de la imagen base64 para ahorrar ~92 % de tokens.
/// H en grados [0-360), S y V en porcentaje [0-100].
/// </summary>
public class HsvSummaryDto
{
    public double MeanHue { get; set; }
    public double MeanSaturation { get; set; }
    public double MeanValue { get; set; }
    /// <summary>% de píxeles de follaje sano (H 70–170).</summary>
    public double GreenPct { get; set; }
    /// <summary>% de píxeles amarillentos / cloróticos (H 40–70).</summary>
    public double YellowPct { get; set; }
    /// <summary>% de píxeles marrones / necróticos (H 10–40, V bajo).</summary>
    public double BrownPct { get; set; }
    /// <summary>% de píxeles oscuros o con manchas (V &lt; 25).</summary>
    public double DarkSpotsPct { get; set; }
    /// <summary>Histograma de matiz opcional (p. ej. 12 bins de 30°).</summary>
    public List<int>? HueHistogram { get; set; }
    public int SampledPixels { get; set; }
}

public class AiMetricsDto
{
    public string Provider { get; set; } = "Groq Cloud";
    public string Model { get; set; } = string.Empty;
    public string EngineLabel { get; set; } = string.Empty;
    public long LatencyMs { get; set; }
    public decimal EstimatedTokenSavingsPct { get; set; }
    public int EstimatedImageTokens { get; set; }
    public int EstimatedHsvTokens { get; set; }
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    /// <summary>True si se usó el motor determinístico local (sin API key o sin red).</summary>
    public bool UsedFallback { get; set; }
    public string? FallbackReason { get; set; }
}

// ---------- Módulo 3: Diagnóstico Fitosanitario IA ----------

public class DiagnoseRequestDto
{
    [Required]
    public int LandLotId { get; set; }

    [StringLength(80)]
    public string? CropName { get; set; }

    [StringLength(1000)]
    public string? SymptomsText { get; set; }

    [StringLength(100)]
    public string? DurationText { get; set; }

    /// <summary>Resumen HSV local (preferido).</summary>
    public HsvSummaryDto? Hsv { get; set; }

    /// <summary>Opcional: imagen base64 (no se reenvía a la IA; sólo se usa para estimar ahorro).</summary>
    public string? ImageBase64 { get; set; }

    [StringLength(500)]
    public string? ImageUrl { get; set; }
}

public class DiagnosticEvidenceDto
{
    public decimal? SoilMoisturePct { get; set; }
    public decimal? TemperatureC { get; set; }
    public decimal MoistureThresholdPct { get; set; }
    public LotHealthStatus LotHealthStatus { get; set; }
    public HsvSummaryDto? Hsv { get; set; }
}

public class PhytosanitaryDiagnosticDto
{
    public int Id { get; set; }
    public int LandLotId { get; set; }
    public string? LandLotName { get; set; }
    public string CropName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? SymptomsText { get; set; }
    public string? DurationText { get; set; }
    public DiagnosticEvidenceDto Evidence { get; set; } = new();
    public string AiResultTitle { get; set; } = string.Empty;
    public string AiResultDetail { get; set; } = string.Empty;
    public AlertSeverity? Severity { get; set; }
    public int? ConfidencePct { get; set; }
    public List<string> OtherPossibleCauses { get; set; } = new();
    public List<string> RecommendedSteps { get; set; } = new();
    public AiMetricsDto Metrics { get; set; } = new();
    public string Disclaimer { get; set; } = "Resultado orientativo. Confirma con un técnico agrónomo antes de aplicar tratamientos.";
    public DateTime CreatedAt { get; set; }
}

/// <summary>Edición manual de un diagnóstico guardado (CRUD Módulo 3).</summary>
public class DiagnosticUpdateDto
{
    [Required, StringLength(150)]
    public string AiResultTitle { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string AiResultDetail { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? SymptomsText { get; set; }

    [StringLength(100)]
    public string? DurationText { get; set; }

    public List<string> OtherPossibleCauses { get; set; } = new();
    public List<string> RecommendedSteps { get; set; } = new();
}

// ---------- Asistente conversacional ----------

public class ChatMessageDto
{
    /// <summary>"user" | "assistant".</summary>
    public string Role { get; set; } = "user";
    public string Content { get; set; } = string.Empty;
}

public class ChatRequestDto
{
    [Required, StringLength(2000)]
    public string Message { get; set; } = string.Empty;

    public List<ChatMessageDto> History { get; set; } = new();

    /// <summary>Lote en foco (opcional).</summary>
    public int? LandLotId { get; set; }

    /// <summary>Resumen HSV de una foto adjunta (opcional).</summary>
    public HsvSummaryDto? Hsv { get; set; }
}

public class ChatResponseDto
{
    public string Reply { get; set; } = string.Empty;
    public AiMetricsDto Metrics { get; set; } = new();
    public List<LotSummaryDto> LotsContext { get; set; } = new();
    public List<string> QuickReplies { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}
