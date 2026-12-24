using System.Globalization;
using System.Text;
using OPlenty.Shared.Dtos;

namespace OPlenty.Api.Services;

/// <summary>
/// Estimación de tokens para demostrar el ahorro de enviar un resumen HSV en lugar de la imagen.
/// <para>
/// Referencia: una foto de hoja de ~1024×1024 px enviada a un modelo de visión cuesta ≈ 1 450 tokens
/// (codificación por mosaicos), mientras que el bloque de texto HSV que enviamos ronda los 110–130 tokens
/// (≈ 4 caracteres por token) → ahorro ≈ 92 %.
/// </para>
/// </summary>
public static class TokenEstimator
{
    public const int ReferenceImageTokens = 1450;
    private const double CharsPerToken = 4.0;

    public static int EstimateTextTokens(string? text) =>
        string.IsNullOrEmpty(text) ? 0 : (int)Math.Ceiling(text.Length / CharsPerToken);

    /// <summary>Tokens equivalentes de la imagen: referencia fija, o mayor si el base64 recibido sugiere una foto más grande.</summary>
    public static int EstimateImageTokens(int? base64Length)
    {
        if (base64Length is null or <= 0) return ReferenceImageTokens;
        // ~170 tokens por cada 512×512 (≈ 60 KB JPEG ≈ 80 000 caracteres base64) + 85 base, acotado.
        var tiles = Math.Clamp((int)Math.Ceiling(base64Length.Value / 80_000.0), 4, 16);
        return Math.Max(ReferenceImageTokens, tiles * 170 + 85 + 685);
    }

    public static decimal SavingsPct(int imageTokens, int hsvTokens)
    {
        if (imageTokens <= 0) return 0;
        var pct = (1 - (double)hsvTokens / imageTokens) * 100;
        return (decimal)Math.Round(Math.Clamp(pct, 0, 99.9), 1);
    }

    /// <summary>Bloque de texto compacto que se envía al LLM en lugar de la imagen.</summary>
    public static string FormatHsvBlock(HsvSummaryDto hsv)
    {
        var ci = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append("Resumen cromático HSV de la hoja (extraído localmente): ");
        sb.Append(ci, $"matiz medio {hsv.MeanHue:0.#}°, saturación media {hsv.MeanSaturation:0.#}%, brillo medio {hsv.MeanValue:0.#}%; ");
        sb.Append(ci, $"follaje verde {hsv.GreenPct:0.#}%, amarillento/clorótico {hsv.YellowPct:0.#}%, marrón/necrótico {hsv.BrownPct:0.#}%, manchas oscuras {hsv.DarkSpotsPct:0.#}%");
        if (hsv.SampledPixels > 0) sb.Append(ci, $"; píxeles muestreados {hsv.SampledPixels}");
        if (hsv.HueHistogram is { Count: > 0 }) sb.Append("; histograma de matiz (bins de 30°): [").Append(string.Join(",", hsv.HueHistogram)).Append(']');
        sb.Append('.');
        return sb.ToString();
    }
}
