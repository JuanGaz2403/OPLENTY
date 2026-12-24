using System.Globalization;
using System.Text;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;
using OPlenty.Shared.Rules;

namespace OPlenty.Api.Services;

/// <summary>Contexto agronómico que se entrega al motor de IA para un diagnóstico.</summary>
public record DiagnosisContext(
    string LotName,
    string CropName,
    string? SymptomsText,
    string? DurationText,
    HsvSummaryDto? Hsv,
    decimal? SoilMoisturePct,
    decimal? TemperatureC,
    decimal MoistureThresholdPct,
    LotHealthStatus HealthStatus,
    int? ImageBase64Length);

public record DiagnosisOutcome(
    string Title,
    string Detail,
    AlertSeverity? Severity,
    int? ConfidencePct,
    List<string> OtherPossibleCauses,
    List<string> RecommendedSteps,
    AiMetricsDto Metrics);

public record ChatContext(
    string Message,
    IReadOnlyList<ChatMessageDto> History,
    IReadOnlyList<LotSummaryDto> Lots,
    WeatherDto Weather,
    int? FocusLotId,
    HsvSummaryDto? Hsv);

/// <summary>
/// Motor determinístico local: produce diagnósticos y respuestas agronómicas realistas a partir de
/// humedad, temperatura y métricas HSV cuando Groq no está disponible (sin API key o sin red).
/// </summary>
public static class AgronomicFallbackEngine
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-EC");

    public static (string Title, string Detail, AlertSeverity? Severity, int Confidence, List<string> Causes, List<string> Steps)
        Diagnose(DiagnosisContext c)
    {
        var hsv = c.Hsv;
        var moisture = c.SoilMoisturePct;
        var temp = c.TemperatureC;
        var symptoms = (c.SymptomsText ?? string.Empty).ToLowerInvariant();
        var dry = moisture.HasValue && moisture < c.MoistureThresholdPct;
        var hot = temp >= 30m;
        var wet = moisture >= 80m;
        var yellow = hsv?.YellowPct ?? 0;
        var brown = hsv?.BrownPct ?? 0;
        var dark = hsv?.DarkSpotsPct ?? 0;
        var green = hsv?.GreenPct ?? 0;
        var crop = c.CropName;
        var evidence = Evidence(c);

        bool Mentions(params string[] words) => words.Any(symptoms.Contains);

        // 1) Estrés hídrico: humedad bajo umbral (+ calor o síntomas de marchitez / clorosis leve).
        if (dry && (hot || Mentions("marchit", "enroll", "seca", "lacia", "caída") || yellow >= 10 || c.HealthStatus == LotHealthStatus.Critico))
        {
            var severity = c.HealthStatus == LotHealthStatus.Critico || hot ? AlertSeverity.Critica : AlertSeverity.Alta;
            return (
                "Posible estrés hídrico",
                $"Los sensores de {c.LotName} muestran {evidence}. La humedad está por debajo del umbral ({c.MoistureThresholdPct:0.#} %)" +
                (hot ? " y la temperatura supera 30 °C, lo que acelera la transpiración" : string.Empty) +
                (hsv is not null ? $". El análisis HSV detecta {yellow:0.#} % de follaje amarillento y {green:0.#} % verde, compatible con pérdida de turgencia" : string.Empty) +
                $". En {crop.ToLower(Es)} esto suele provocar enrollamiento de hojas y caída de flores.",
                severity,
                hsv is not null ? 86 : 78,
                ["Daño radicular que limita la absorción de agua", "Salinidad del suelo o fertilización excesiva", "Obstrucción de goteros o falla en el sistema de riego"],
                [
                    "Aplicar un riego de recuperación hoy, preferiblemente antes de las 10:00 o después de las 16:00.",
                    $"Verificar goteros y presión de la línea en {c.LotName}.",
                    "Colocar mulch o cobertura para reducir la evaporación.",
                    "Volver a medir la humedad en 6 horas y fotografiar las mismas hojas para comparar."
                ]);
        }

        // 2) Enfermedad fúngica: manchas oscuras/marrones con humedad alta.
        if ((brown >= 12 || dark >= 8 || Mentions("mancha", "hongo", "moho", "polvo blanco", "anillo")) && (wet || !dry))
        {
            var fungus = crop.ToLower(Es) switch
            {
                "tomate" => "tizón temprano (Alternaria solani)",
                "trigo" => "roya de la hoja (Puccinia triticina)",
                "maíz" or "maiz" => "mancha de asfalto / tizón foliar",
                _ => "mancha foliar fúngica"
            };
            return (
                $"Posible {fungus}",
                $"Se observan {brown:0.#} % de píxeles marrones y {dark:0.#} % de manchas oscuras en la hoja. Con {evidence}, el ambiente favorece hongos foliares.",
                brown >= 20 ? AlertSeverity.Critica : AlertSeverity.Alta,
                hsv is not null ? 74 : 62,
                ["Quemadura por sol o por aplicación foliar", "Deficiencia de potasio (necrosis en bordes)", "Bacteriosis foliar"],
                [
                    "Retirar y destruir las hojas más afectadas; no dejarlas en el lote.",
                    "Evitar el riego por aspersión y mejorar la ventilación entre plantas.",
                    "Consultar con un agrónomo la aplicación de un fungicida autorizado para el cultivo.",
                    "Monitorear plantas vecinas durante los próximos 3 días."
                ]);
        }

        // 3) Deficiencia nutricional: clorosis sin déficit hídrico.
        if (yellow >= 20 || Mentions("amarill", "clorosis", "pálid"))
        {
            return (
                "Posible deficiencia de nitrógeno",
                $"El follaje presenta {yellow:0.#} % de tonos amarillentos (matiz medio {hsv?.MeanHue ?? 0:0.#}°) mientras la humedad ({moisture?.ToString("0.#", Es) ?? "s/d"} %) está en rango. " +
                "La clorosis generalizada en hojas inferiores es típica de falta de nitrógeno.",
                AlertSeverity.Alerta,
                hsv is not null ? 71 : 60,
                ["Exceso de agua que lava nutrientes", "Deficiencia de magnesio (clorosis intervenal)", "Ataque inicial de plagas chupadoras"],
                [
                    "Revisar si el amarillamiento empieza en hojas viejas (nitrógeno) o jóvenes (hierro/azufre).",
                    "Programar un análisis de suelo o foliar.",
                    "Aplicar fertilización nitrogenada fraccionada según la recomendación técnica.",
                    "Repetir la foto en 5 días para medir la evolución del porcentaje verde."
                ]);
        }

        // 4) Sin anomalías relevantes.
        return (
            "Sin anomalías visibles relevantes",
            $"Con {evidence}" + (hsv is not null ? $" y {green:0.#} % de follaje verde sano" : string.Empty) +
            $", el cultivo de {crop.ToLower(Es)} se ve en buen estado para su etapa.",
            null,
            hsv is not null ? 82 : 70,
            ["Síntomas incipientes aún no visibles en la foto", "Variación normal de color por iluminación"],
            [
                "Mantener el plan de riego actual.",
                "Seguir monitoreando con la cámara del lote.",
                "Tomar fotos con luz difusa para mejorar la precisión del análisis HSV."
            ]);
    }

    public static string Chat(ChatContext c)
    {
        var msg = c.Message.ToLowerInvariant();
        var lots = c.Lots;
        var focus = c.FocusLotId is { } id ? lots.FirstOrDefault(l => l.Id == id) : null;
        focus ??= lots.FirstOrDefault(l => msg.Contains(l.Name.ToLowerInvariant()) || msg.Contains(l.CropName.ToLowerInvariant()));

        var sb = new StringBuilder();

        if (focus is not null && !msg.Contains("riego hoy"))
        {
            sb.AppendLine($"**{focus.Name} · {focus.CropName}** — estado {focus.HealthStatus.ToDisplay()}.");
            sb.AppendLine($"Humedad {Fmt(focus.SoilMoisturePct)} % (umbral {focus.MoistureThresholdPct:0.#} %) · temperatura {Fmt(focus.TemperatureC)} °C.");
            sb.AppendLine(focus.HealthStatus switch
            {
                LotHealthStatus.Optimo => "El lote está dentro de rango. Mantén el riego actual y revisa la cámara " + (focus.CameraCode ?? "del lote") + " una vez al día.",
                LotHealthStatus.Alerta => "La humedad está ligeramente bajo el umbral. Programa un riego hoy y verifica que los goteros no estén obstruidos.",
                _ => "Hay estrés hídrico. Riega cuanto antes (idealmente fuera de las horas de mayor calor) y revisa si las hojas presentan enrollamiento o quemaduras."
            });
        }
        else if (msg.Contains("riego") || msg.Contains("agua") || msg.Contains("regar"))
        {
            var priority = lots.Where(l => l.HealthStatus != LotHealthStatus.Optimo)
                .OrderByDescending(l => l.HealthStatus).ThenBy(l => l.SoilMoisturePct).ToList();
            if (priority.Count == 0)
            {
                sb.AppendLine("Hoy todos los lotes están sobre su umbral de humedad. No es necesario un riego adicional.");
            }
            else
            {
                sb.AppendLine("**Hoy, prioriza el agua** en este orden:");
                var i = 1;
                foreach (var l in priority)
                    sb.AppendLine($"{i++}. {l.Name} ({l.CropName}): {Fmt(l.SoilMoisturePct)} % vs umbral {l.MoistureThresholdPct:0.#} % — {l.HealthStatus.ToDisplay()}.");
            }
            sb.AppendLine($"Clima: {c.Weather.Condition}, {c.Weather.TemperatureC:0.#} °C, lluvia {c.Weather.RainProbabilityPct} %. " +
                          (c.Weather.RainProbabilityPct < 30 ? "No se espera lluvia, así que conviene regar temprano o al final de la tarde." : "Hay probabilidad de lluvia; ajusta el volumen de riego."));
        }
        else
        {
            sb.AppendLine("Resumen de tu campo ahora mismo:");
            foreach (var l in lots)
                sb.AppendLine($"• {l.Name} · {l.CropName}: {Fmt(l.SoilMoisturePct)} % humedad, {Fmt(l.TemperatureC)} °C — {l.HealthStatus.ToDisplay()}.");
            var worst = lots.OrderByDescending(l => l.HealthStatus).FirstOrDefault();
            if (worst is { HealthStatus: not LotHealthStatus.Optimo })
                sb.AppendLine($"Te recomiendo empezar por {worst.Name}: {worst.RecommendedAction}");
        }

        if (c.Hsv is not null)
        {
            sb.AppendLine();
            sb.AppendLine($"Sobre la foto: {c.Hsv.GreenPct:0.#} % de follaje verde, {c.Hsv.YellowPct:0.#} % amarillento y {c.Hsv.BrownPct:0.#} % marrón. " +
                          (c.Hsv.YellowPct + c.Hsv.BrownPct > 25 ? "Hay decoloración significativa; usa “Diagnóstico IA” para un análisis completo." : "No se aprecia decoloración importante."));
        }

        return sb.ToString().TrimEnd();
    }

    private static string Evidence(DiagnosisContext c) =>
        $"{Fmt(c.SoilMoisturePct)} % de humedad y {Fmt(c.TemperatureC)} °C";

    private static string Fmt(decimal? v) => v?.ToString("0.#", Es) ?? "s/d";
}
