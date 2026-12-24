using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using OPlenty.Shared.Constants;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;
using OPlenty.Shared.Rules;

namespace OPlenty.Api.Services;

public interface IGroqAiService
{
    Task<DiagnosisOutcome> DiagnoseAsync(DiagnosisContext context, CancellationToken ct = default);
    Task<(string Reply, AiMetricsDto Metrics)> ChatAsync(ChatContext context, CancellationToken ct = default);
}

/// <summary>
/// Cliente de Groq Cloud (API compatible con OpenAI) usando el modelo <c>openai/gpt-oss-20b</c>.
/// Lee <c>GROQ_API_KEY</c> desde User Secrets / variables de entorno. Ante ausencia de clave, error HTTP,
/// timeout o JSON inválido, recurre a <see cref="AgronomicFallbackEngine"/> para que la demo siga funcionando.
/// </summary>
public class GroqAiService(HttpClient http, IConfiguration config, ILogger<GroqAiService> logger) : IGroqAiService
{
    private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;
    private string Model => config["Groq:Model"] ?? OPlentyConstants.GroqModel;
    private string Endpoint => config["Groq:Endpoint"] ?? OPlentyConstants.GroqEndpoint;

    public async Task<DiagnosisOutcome> DiagnoseAsync(DiagnosisContext c, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();

        var hsvBlock = c.Hsv is not null ? TokenEstimator.FormatHsvBlock(c.Hsv) : null;
        var imageTokens = TokenEstimator.EstimateImageTokens(c.ImageBase64Length);
        var hsvTokens = TokenEstimator.EstimateTextTokens(hsvBlock);
        var metrics = NewMetrics(imageTokens, hsvTokens, hsvBlock is not null);

        var system = """
            Eres O'Plenty IA, agrónomo experto en fitosanidad para pequeños agricultores de Ecuador.
            Recibirás telemetría de suelo y un RESUMEN CROMÁTICO HSV de la hoja (no la imagen).
            Responde SOLO con un objeto JSON válido, en español, con esta forma exacta:
            {"title": string (máx. 8 palabras, empieza con "Posible ..." o "Sin anomalías visibles relevantes"),
             "detail": string (2-4 frases que citen la evidencia de sensores y HSV),
             "severity": "Alerta" | "Alta" | "Critica" | null,
             "confidence": entero 0-100,
             "other_causes": [3 strings breves],
             "steps": [3-5 acciones concretas y seguras para hoy]}
            Es un resultado orientativo: no recomiendes dosis de agroquímicos.
            """;

        var user = new StringBuilder()
            .AppendLine(Ci, $"Lote: {c.LotName}. Cultivo: {c.CropName}. Estado del lote: {c.HealthStatus}.")
            .AppendLine(Ci, $"Humedad del suelo: {c.SoilMoisturePct?.ToString("0.#", Ci) ?? "s/d"} % (umbral {c.MoistureThresholdPct:0.#} %). Temperatura: {c.TemperatureC?.ToString("0.#", Ci) ?? "s/d"} °C.")
            .AppendLine($"Síntomas reportados: {(string.IsNullOrWhiteSpace(c.SymptomsText) ? "no especificados" : c.SymptomsText)}.")
            .AppendLine($"Duración: {(string.IsNullOrWhiteSpace(c.DurationText) ? "no especificada" : c.DurationText)}.")
            .AppendLine(hsvBlock ?? "Sin foto: diagnostica sólo con sensores y síntomas.")
            .ToString();

        var (content, usage, failure) = await CompleteAsync(system, [new ChatMessageDto { Role = "user", Content = user }], jsonMode: true, ct);

        if (content is not null && TryParseDiagnosis(content, out var parsed))
        {
            sw.Stop();
            metrics.LatencyMs = sw.ElapsedMilliseconds;
            metrics.PromptTokens = usage.prompt;
            metrics.CompletionTokens = usage.completion;
            return parsed with { Metrics = metrics };
        }

        var fb = AgronomicFallbackEngine.Diagnose(c);
        sw.Stop();
        metrics.LatencyMs = sw.ElapsedMilliseconds;
        metrics.UsedFallback = true;
        metrics.FallbackReason = failure ?? "Respuesta de Groq no interpretable";
        metrics.Model = "oplenty-local-agronomic-engine";
        return new DiagnosisOutcome(fb.Title, fb.Detail, fb.Severity, fb.Confidence, fb.Causes, fb.Steps, metrics);
    }

    public async Task<(string Reply, AiMetricsDto Metrics)> ChatAsync(ChatContext c, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var hsvBlock = c.Hsv is not null ? TokenEstimator.FormatHsvBlock(c.Hsv) : null;
        var metrics = NewMetrics(TokenEstimator.EstimateImageTokens(null), TokenEstimator.EstimateTextTokens(hsvBlock), hsvBlock is not null);

        var system = new StringBuilder()
            .AppendLine("Eres O'Plenty Assistant, asistente agronómico de la Finca La Esperanza (Santo Domingo de Los Tsáchilas, Ecuador).")
            .AppendLine("Responde en español, claro y breve (máx. 120 palabras), con acciones concretas. Usa SIEMPRE la telemetría real siguiente; no inventes datos.")
            .AppendLine(Ci, $"Clima actual: {c.Weather.Condition}, {c.Weather.TemperatureC:0.#} °C, viento {c.Weather.WindSpeedKmh:0} km/h {c.Weather.WindDirection}, lluvia {c.Weather.RainProbabilityPct} %.")
            .AppendLine("Telemetría actual de los lotes:");
        foreach (var l in c.Lots)
            system.AppendLine(Ci, $"- {l.Name} · {l.CropName} · {l.AreaHectares:0.#} ha · humedad {l.SoilMoisturePct?.ToString("0.#", Ci) ?? "s/d"} % (umbral {l.MoistureThresholdPct:0.#} %) · {l.TemperatureC?.ToString("0.#", Ci) ?? "s/d"} °C · estado {l.HealthStatus} · alertas abiertas {l.OpenAlerts} · acción: {l.RecommendedAction}");
        if (c.FocusLotId is { } focus && c.Lots.FirstOrDefault(l => l.Id == focus) is { } fl)
            system.AppendLine($"El usuario está consultando sobre {fl.Name}.");

        var messages = c.History.TakeLast(8)
            .Where(m => !string.IsNullOrWhiteSpace(m.Content))
            .Select(m => new ChatMessageDto { Role = m.Role == "assistant" ? "assistant" : "user", Content = m.Content })
            .ToList();
        messages.Add(new ChatMessageDto { Role = "user", Content = hsvBlock is null ? c.Message : $"{c.Message}\n\n{hsvBlock}" });

        var (content, usage, failure) = await CompleteAsync(system.ToString(), messages, jsonMode: false, ct);

        string reply;
        if (!string.IsNullOrWhiteSpace(content))
        {
            reply = content.Trim();
            metrics.PromptTokens = usage.prompt;
            metrics.CompletionTokens = usage.completion;
        }
        else
        {
            reply = AgronomicFallbackEngine.Chat(c);
            metrics.UsedFallback = true;
            metrics.FallbackReason = failure ?? "Respuesta vacía de Groq";
            metrics.Model = "oplenty-local-agronomic-engine";
        }

        sw.Stop();
        metrics.LatencyMs = sw.ElapsedMilliseconds;
        return (reply, metrics);
    }

    // ------------------------------------------------------------------

    private AiMetricsDto NewMetrics(int imageTokens, int hsvTokens, bool hasHsv) => new()
    {
        Provider = "Groq Cloud",
        Model = Model,
        EngineLabel = OPlentyConstants.AiEngineLabel,
        EstimatedImageTokens = hasHsv ? imageTokens : 0,
        EstimatedHsvTokens = hsvTokens,
        EstimatedTokenSavingsPct = hasHsv ? TokenEstimator.SavingsPct(imageTokens, hsvTokens) : 0
    };

    private async Task<(string? Content, (int? prompt, int? completion) Usage, string? Failure)> CompleteAsync(
        string system, List<ChatMessageDto> messages, bool jsonMode, CancellationToken ct)
    {
        var apiKey = config["GROQ_API_KEY"];
        if (string.IsNullOrWhiteSpace(apiKey))
            return (null, default, "Sin GROQ_API_KEY configurada");

        var payloadMessages = new JsonArray { new JsonObject { ["role"] = "system", ["content"] = system } };
        foreach (var m in messages)
            payloadMessages.Add(new JsonObject { ["role"] = m.Role, ["content"] = m.Content });

        var body = new JsonObject
        {
            ["model"] = Model,
            ["messages"] = payloadMessages,
            ["temperature"] = 0.3,
            ["max_completion_tokens"] = 1200,
            ["reasoning_effort"] = "low"
        };
        if (jsonMode) body["response_format"] = new JsonObject { ["type"] = "json_object" };

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
            {
                Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                logger.LogWarning("Groq respondió {Status}: {Body}", (int)response.StatusCode, err.Length > 300 ? err[..300] : err);
                return (null, default, $"Groq HTTP {(int)response.StatusCode}");
            }

            var json = await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken: ct);
            var content = json?["choices"]?[0]?["message"]?["content"]?.GetValue<string>();
            var usage = json?["usage"];
            return (content,
                (usage?["prompt_tokens"]?.GetValue<int>(), usage?["completion_tokens"]?.GetValue<int>()),
                content is null ? "Groq sin contenido" : null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            logger.LogWarning(ex, "Groq no disponible; se usa motor agronómico local.");
            return (null, default, ex is TaskCanceledException ? "Timeout al contactar Groq" : "Sin conexión con Groq");
        }
    }

    private bool TryParseDiagnosis(string content, out DiagnosisOutcome outcome)
    {
        outcome = default!;
        try
        {
            var start = content.IndexOf('{');
            var end = content.LastIndexOf('}');
            if (start < 0 || end <= start) return false;

            var node = JsonNode.Parse(content[start..(end + 1)])?.AsObject();
            if (node is null) return false;

            var title = node["title"]?.GetValue<string>();
            var detail = node["detail"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(detail)) return false;

            AlertSeverity? severity = null;
            var sevText = node["severity"]?.ToString()?.Replace("í", "i").Replace("Crítica", "Critica");
            if (Enum.TryParse<AlertSeverity>(sevText, ignoreCase: true, out var s)) severity = s;

            int? confidence = node["confidence"] is JsonValue cv && cv.TryGetValue<double>(out var conf) ? (int)Math.Clamp(conf, 0, 100) : null;

            static List<string> List(JsonNode? n) =>
                n is JsonArray arr ? arr.Select(x => x?.ToString() ?? string.Empty).Where(x => x.Length > 0).ToList() : new();

            outcome = new DiagnosisOutcome(title.Trim(), detail.Trim(), severity, confidence,
                List(node["other_causes"]), List(node["steps"]), new AiMetricsDto());
            return true;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "JSON de diagnóstico inválido devuelto por Groq.");
            return false;
        }
    }
}
