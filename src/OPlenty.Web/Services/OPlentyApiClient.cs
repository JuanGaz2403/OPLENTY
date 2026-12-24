using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using OPlenty.Shared.Constants;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;

namespace OPlenty.Web.Services;

public class ApiResult<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public string? ErrorMessage { get; init; }
    public bool IsOffline { get; init; }
    public HttpStatusCode? StatusCode { get; init; }

    public static ApiResult<T> Ok(T data, HttpStatusCode status = HttpStatusCode.OK) =>
        new() { Success = true, Data = data, StatusCode = status };

    public static ApiResult<T> Fail(string message, HttpStatusCode? status = null, bool offline = false) =>
        new() { Success = false, ErrorMessage = message, StatusCode = status, IsOffline = offline };
}

public interface IOPlentyApiClient
{
    string BaseUrl { get; }

    // Auth
    Task<ApiResult<LoginResponseDto>> LoginAsync(LoginRequestDto dto, CancellationToken ct = default);
    Task<ApiResult<RecoverResponseDto>> RecoverAsync(RecoverRequestDto dto, CancellationToken ct = default);

    // Dashboard
    Task<ApiResult<DashboardSummaryDto>> GetDashboardSummaryAsync(CancellationToken ct = default);

    // Lots
    Task<ApiResult<List<LandLotDto>>> GetLotsAsync(CancellationToken ct = default);
    Task<ApiResult<LandLotDto>> GetLotAsync(int id, CancellationToken ct = default);
    Task<ApiResult<List<SensorReadingDto>>> GetLotReadingsAsync(int id, int hours = 24, CancellationToken ct = default);
    Task<ApiResult<LandLotDto>> CreateLotAsync(LandLotUpsertDto dto, CancellationToken ct = default);
    Task<ApiResult<LandLotDto>> UpdateLotAsync(int id, LandLotUpsertDto dto, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteLotAsync(int id, CancellationToken ct = default);

    // Crops
    Task<ApiResult<List<CropDto>>> GetCropsAsync(int? landLotId = null, CancellationToken ct = default);
    Task<ApiResult<CropDto>> CreateCropAsync(CropUpsertDto dto, CancellationToken ct = default);
    Task<ApiResult<CropDto>> UpdateCropAsync(int id, CropUpsertDto dto, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteCropAsync(int id, CancellationToken ct = default);

    // Nodes
    Task<ApiResult<List<IoTNodeDto>>> GetNodesAsync(int? landLotId = null, NodeType? type = null, NodeStatus? status = null, CancellationToken ct = default);
    Task<ApiResult<IoTNodeDto>> CreateNodeAsync(IoTNodeUpsertDto dto, CancellationToken ct = default);
    Task<ApiResult<IoTNodeDto>> UpdateNodeAsync(int id, IoTNodeUpsertDto dto, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteNodeAsync(int id, CancellationToken ct = default);

    // Cameras
    Task<ApiResult<List<CameraCaptureDto>>> GetCamerasAsync(string? tab = null, int? landLotId = null, CancellationToken ct = default);
    Task<ApiResult<CameraOverviewDto>> GetCameraOverviewAsync(CancellationToken ct = default);
    Task<ApiResult<CameraCaptureDto>> ReviewCaptureAsync(int id, CaptureReviewStatus status, CancellationToken ct = default);

    // Alerts
    Task<ApiResult<List<FieldAlertDto>>> GetAlertsAsync(AlertStatus? status = null, AlertSeverity? severity = null, int? landLotId = null, bool activeOnly = false, CancellationToken ct = default);
    Task<ApiResult<AlertCountersDto>> GetAlertCountersAsync(CancellationToken ct = default);
    Task<ApiResult<FieldAlertDto>> ChangeAlertStatusAsync(int id, AlertStatusUpdateDto dto, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteAlertAsync(int id, CancellationToken ct = default);
    Task<ApiResult<List<AlertSettingsDto>>> GetAlertSettingsAsync(CancellationToken ct = default);
    Task<ApiResult<AlertSettingsDto>> UpdateAlertSettingsAsync(int landLotId, AlertSettingsUpdateDto dto, CancellationToken ct = default);
    Task<ApiResult<List<AlertSettingsDto>>> UpdateAllAlertSettingsAsync(List<AlertSettingsDto> items, CancellationToken ct = default);

    // Telemetry
    Task<ApiResult<TelemetryIngestResultDto>> IngestTelemetryAsync(TelemetryIngestDto dto, CancellationToken ct = default);

    // AI
    Task<ApiResult<PhytosanitaryDiagnosticDto>> DiagnoseAsync(DiagnoseRequestDto dto, CancellationToken ct = default);
    Task<ApiResult<List<PhytosanitaryDiagnosticDto>>> GetDiagnosticsAsync(int? landLotId = null, CancellationToken ct = default);
    Task<ApiResult<bool>> DeleteDiagnosticAsync(int id, CancellationToken ct = default);
    Task<ApiResult<ChatResponseDto>> ChatAsync(ChatRequestDto dto, CancellationToken ct = default);
}

public class OPlentyApiClient(HttpClient http, ILogger<OPlentyApiClient> logger) : IOPlentyApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public string BaseUrl => http.BaseAddress?.ToString().TrimEnd('/') ?? "http://localhost:5147";

    // Auth
    public Task<ApiResult<LoginResponseDto>> LoginAsync(LoginRequestDto dto, CancellationToken ct = default) =>
        SendAsync<LoginResponseDto>(() => http.PostAsJsonAsync(OPlentyConstants.Routes.AuthLogin, dto, JsonOptions, ct), ct);

    public Task<ApiResult<RecoverResponseDto>> RecoverAsync(RecoverRequestDto dto, CancellationToken ct = default) =>
        SendAsync<RecoverResponseDto>(() => http.PostAsJsonAsync(OPlentyConstants.Routes.AuthRecover, dto, JsonOptions, ct), ct);

    // Dashboard
    public Task<ApiResult<DashboardSummaryDto>> GetDashboardSummaryAsync(CancellationToken ct = default) =>
        SendAsync<DashboardSummaryDto>(() => http.GetAsync(OPlentyConstants.Routes.DashboardSummary, ct), ct);

    // Lots
    public Task<ApiResult<List<LandLotDto>>> GetLotsAsync(CancellationToken ct = default) =>
        SendAsync<List<LandLotDto>>(() => http.GetAsync(OPlentyConstants.Routes.Lots, ct), ct);

    public Task<ApiResult<LandLotDto>> GetLotAsync(int id, CancellationToken ct = default) =>
        SendAsync<LandLotDto>(() => http.GetAsync($"{OPlentyConstants.Routes.Lots}/{id}", ct), ct);

    public Task<ApiResult<List<SensorReadingDto>>> GetLotReadingsAsync(int id, int hours = 24, CancellationToken ct = default) =>
        SendAsync<List<SensorReadingDto>>(() => http.GetAsync($"{OPlentyConstants.Routes.Lots}/{id}/readings?hours={hours}", ct), ct);

    public Task<ApiResult<LandLotDto>> CreateLotAsync(LandLotUpsertDto dto, CancellationToken ct = default) =>
        SendAsync<LandLotDto>(() => http.PostAsJsonAsync(OPlentyConstants.Routes.Lots, dto, JsonOptions, ct), ct);

    public Task<ApiResult<LandLotDto>> UpdateLotAsync(int id, LandLotUpsertDto dto, CancellationToken ct = default) =>
        SendAsync<LandLotDto>(() => http.PutAsJsonAsync($"{OPlentyConstants.Routes.Lots}/{id}", dto, JsonOptions, ct), ct);

    public Task<ApiResult<bool>> DeleteLotAsync(int id, CancellationToken ct = default) =>
        SendNoContentAsync(() => http.DeleteAsync($"{OPlentyConstants.Routes.Lots}/{id}", ct), ct);

    // Crops
    public Task<ApiResult<List<CropDto>>> GetCropsAsync(int? landLotId = null, CancellationToken ct = default)
    {
        var url = landLotId is { } id ? $"{OPlentyConstants.Routes.Crops}?landLotId={id}" : OPlentyConstants.Routes.Crops;
        return SendAsync<List<CropDto>>(() => http.GetAsync(url, ct), ct);
    }

    public Task<ApiResult<CropDto>> CreateCropAsync(CropUpsertDto dto, CancellationToken ct = default) =>
        SendAsync<CropDto>(() => http.PostAsJsonAsync(OPlentyConstants.Routes.Crops, dto, JsonOptions, ct), ct);

    public Task<ApiResult<CropDto>> UpdateCropAsync(int id, CropUpsertDto dto, CancellationToken ct = default) =>
        SendAsync<CropDto>(() => http.PutAsJsonAsync($"{OPlentyConstants.Routes.Crops}/{id}", dto, JsonOptions, ct), ct);

    public Task<ApiResult<bool>> DeleteCropAsync(int id, CancellationToken ct = default) =>
        SendNoContentAsync(() => http.DeleteAsync($"{OPlentyConstants.Routes.Crops}/{id}", ct), ct);

    // Nodes
    public Task<ApiResult<List<IoTNodeDto>>> GetNodesAsync(int? landLotId = null, NodeType? type = null, NodeStatus? status = null, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (landLotId is { } lotId) qs.Add($"landLotId={lotId}");
        if (type is { } t) qs.Add($"type={t}");
        if (status is { } s) qs.Add($"status={s}");
        var url = qs.Count == 0 ? OPlentyConstants.Routes.Nodes : $"{OPlentyConstants.Routes.Nodes}?{string.Join("&", qs)}";
        return SendAsync<List<IoTNodeDto>>(() => http.GetAsync(url, ct), ct);
    }

    public Task<ApiResult<IoTNodeDto>> CreateNodeAsync(IoTNodeUpsertDto dto, CancellationToken ct = default) =>
        SendAsync<IoTNodeDto>(() => http.PostAsJsonAsync(OPlentyConstants.Routes.Nodes, dto, JsonOptions, ct), ct);

    public Task<ApiResult<IoTNodeDto>> UpdateNodeAsync(int id, IoTNodeUpsertDto dto, CancellationToken ct = default) =>
        SendAsync<IoTNodeDto>(() => http.PutAsJsonAsync($"{OPlentyConstants.Routes.Nodes}/{id}", dto, JsonOptions, ct), ct);

    public Task<ApiResult<bool>> DeleteNodeAsync(int id, CancellationToken ct = default) =>
        SendNoContentAsync(() => http.DeleteAsync($"{OPlentyConstants.Routes.Nodes}/{id}", ct), ct);

    // Cameras
    public Task<ApiResult<List<CameraCaptureDto>>> GetCamerasAsync(string? tab = null, int? landLotId = null, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(tab)) qs.Add($"tab={Uri.EscapeDataString(tab)}");
        if (landLotId is { } lotId) qs.Add($"landLotId={lotId}");
        var url = qs.Count == 0 ? OPlentyConstants.Routes.Cameras : $"{OPlentyConstants.Routes.Cameras}?{string.Join("&", qs)}";
        return SendAsync<List<CameraCaptureDto>>(() => http.GetAsync(url, ct), ct);
    }

    public Task<ApiResult<CameraOverviewDto>> GetCameraOverviewAsync(CancellationToken ct = default) =>
        SendAsync<CameraOverviewDto>(() => http.GetAsync($"{OPlentyConstants.Routes.Cameras}/overview", ct), ct);

    public Task<ApiResult<CameraCaptureDto>> ReviewCaptureAsync(int id, CaptureReviewStatus status, CancellationToken ct = default) =>
        SendAsync<CameraCaptureDto>(() =>
            http.PatchAsJsonAsync($"{OPlentyConstants.Routes.Cameras}/{id}/review", new CaptureReviewUpdateDto { ReviewStatus = status }, JsonOptions, ct), ct);

    // Alerts
    public Task<ApiResult<List<FieldAlertDto>>> GetAlertsAsync(AlertStatus? status = null, AlertSeverity? severity = null, int? landLotId = null, bool activeOnly = false, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (status is { } st) qs.Add($"status={st}");
        if (severity is { } sv) qs.Add($"severity={sv}");
        if (landLotId is { } lotId) qs.Add($"landLotId={lotId}");
        if (activeOnly) qs.Add("activeOnly=true");
        var url = qs.Count == 0 ? OPlentyConstants.Routes.Alerts : $"{OPlentyConstants.Routes.Alerts}?{string.Join("&", qs)}";
        return SendAsync<List<FieldAlertDto>>(() => http.GetAsync(url, ct), ct);
    }

    public Task<ApiResult<AlertCountersDto>> GetAlertCountersAsync(CancellationToken ct = default) =>
        SendAsync<AlertCountersDto>(() => http.GetAsync($"{OPlentyConstants.Routes.Alerts}/counters", ct), ct);

    public Task<ApiResult<FieldAlertDto>> ChangeAlertStatusAsync(int id, AlertStatusUpdateDto dto, CancellationToken ct = default) =>
        SendAsync<FieldAlertDto>(() => http.PatchAsJsonAsync($"{OPlentyConstants.Routes.Alerts}/{id}/status", dto, JsonOptions, ct), ct);

    public Task<ApiResult<bool>> DeleteAlertAsync(int id, CancellationToken ct = default) =>
        SendNoContentAsync(() => http.DeleteAsync($"{OPlentyConstants.Routes.Alerts}/{id}", ct), ct);

    public Task<ApiResult<List<AlertSettingsDto>>> GetAlertSettingsAsync(CancellationToken ct = default) =>
        SendAsync<List<AlertSettingsDto>>(() => http.GetAsync(OPlentyConstants.Routes.AlertSettings, ct), ct);

    public Task<ApiResult<AlertSettingsDto>> UpdateAlertSettingsAsync(int landLotId, AlertSettingsUpdateDto dto, CancellationToken ct = default) =>
        SendAsync<AlertSettingsDto>(() => http.PutAsJsonAsync($"{OPlentyConstants.Routes.AlertSettings}/{landLotId}", dto, JsonOptions, ct), ct);

    public Task<ApiResult<List<AlertSettingsDto>>> UpdateAllAlertSettingsAsync(List<AlertSettingsDto> items, CancellationToken ct = default) =>
        SendAsync<List<AlertSettingsDto>>(() => http.PutAsJsonAsync(OPlentyConstants.Routes.AlertSettings, items, JsonOptions, ct), ct);

    // Telemetry
    public Task<ApiResult<TelemetryIngestResultDto>> IngestTelemetryAsync(TelemetryIngestDto dto, CancellationToken ct = default) =>
        SendAsync<TelemetryIngestResultDto>(() => http.PostAsJsonAsync(OPlentyConstants.Routes.TelemetryIngest, dto, JsonOptions, ct), ct);

    // AI
    public Task<ApiResult<PhytosanitaryDiagnosticDto>> DiagnoseAsync(DiagnoseRequestDto dto, CancellationToken ct = default) =>
        SendAsync<PhytosanitaryDiagnosticDto>(() => http.PostAsJsonAsync(OPlentyConstants.Routes.AiDiagnose, dto, JsonOptions, ct), ct);

    public Task<ApiResult<List<PhytosanitaryDiagnosticDto>>> GetDiagnosticsAsync(int? landLotId = null, CancellationToken ct = default)
    {
        var url = landLotId is { } lotId ? $"{OPlentyConstants.Routes.AiDiagnostics}?landLotId={lotId}" : OPlentyConstants.Routes.AiDiagnostics;
        return SendAsync<List<PhytosanitaryDiagnosticDto>>(() => http.GetAsync(url, ct), ct);
    }

    public Task<ApiResult<bool>> DeleteDiagnosticAsync(int id, CancellationToken ct = default) =>
        SendNoContentAsync(() => http.DeleteAsync($"{OPlentyConstants.Routes.AiDiagnostics}/{id}", ct), ct);

    public Task<ApiResult<ChatResponseDto>> ChatAsync(ChatRequestDto dto, CancellationToken ct = default) =>
        SendAsync<ChatResponseDto>(() => http.PostAsJsonAsync(OPlentyConstants.Routes.AiChat, dto, JsonOptions, ct), ct);

    // ------------------------------------------------------------------

    private async Task<ApiResult<T>> SendAsync<T>(Func<Task<HttpResponseMessage>> action, CancellationToken ct)
    {
        try
        {
            using var response = await action();
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
                return data is null
                    ? ApiResult<T>.Fail("La API devolvió una respuesta vacía.", response.StatusCode)
                    : ApiResult<T>.Ok(data, response.StatusCode);
            }

            var message = await ReadErrorMessageAsync(response, ct);
            return ApiResult<T>.Fail(message, response.StatusCode);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "OPlenty.Api no accesible en {BaseUrl}", BaseUrl);
            return ApiResult<T>.Fail($"No se pudo conectar con la API en {BaseUrl}. Verifica que OPlenty.Api esté ejecutándose.", offline: true);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Tiempo de espera agotado al llamar a OPlenty.Api");
            return ApiResult<T>.Fail("La API tardó demasiado en responder. Intenta nuevamente.", offline: true);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Error al deserializar respuesta de OPlenty.Api");
            return ApiResult<T>.Fail("La respuesta de la API no tiene el formato esperado.");
        }
    }

    private async Task<ApiResult<bool>> SendNoContentAsync(Func<Task<HttpResponseMessage>> action, CancellationToken ct)
    {
        try
        {
            using var response = await action();
            if (response.IsSuccessStatusCode)
                return ApiResult<bool>.Ok(true, response.StatusCode);

            var message = await ReadErrorMessageAsync(response, ct);
            return ApiResult<bool>.Fail(message, response.StatusCode);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "OPlenty.Api no accesible en {BaseUrl}", BaseUrl);
            return ApiResult<bool>.Fail($"No se pudo conectar con la API en {BaseUrl}.", offline: true);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Tiempo de espera agotado al llamar a OPlenty.Api");
            return ApiResult<bool>.Fail("La API tardó demasiado en responder.", offline: true);
        }
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var raw = await response.Content.ReadAsStringAsync(ct);
        if (string.IsNullOrWhiteSpace(raw))
            return $"Error {(int)response.StatusCode} ({response.ReasonPhrase}).";

        try
        {
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.String)
                    return msg.GetString()!;
                if (root.TryGetProperty("detail", out var det) && det.ValueKind == JsonValueKind.String)
                    return det.GetString()!;
                if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                    return title.GetString()!;
            }
            if (root.ValueKind == JsonValueKind.String)
                return root.GetString()!;
        }
        catch (JsonException)
        {
            // texto plano
        }

        return raw.Length > 220 ? raw[..220] + "…" : raw.Trim('"');
    }
}
