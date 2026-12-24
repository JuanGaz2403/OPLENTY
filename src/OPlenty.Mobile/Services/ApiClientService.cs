using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using OPlenty.Shared.Constants;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;

namespace OPlenty.Mobile.Services;

public class ApiCallResult<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public string? ErrorMessage { get; init; }
    public bool IsOffline { get; init; }

    public static ApiCallResult<T> Ok(T data) => new() { Success = true, Data = data };
    public static ApiCallResult<T> Fail(string message, bool offline = false) =>
        new() { Success = false, ErrorMessage = message, IsOffline = offline };
}

public interface IApiClientService
{
    Task<ApiCallResult<LoginResponseDto>> LoginAsync(LoginRequestDto dto, CancellationToken ct = default);
    Task<ApiCallResult<RecoverResponseDto>> RecoverAsync(RecoverRequestDto dto, CancellationToken ct = default);
    Task<ApiCallResult<DashboardSummaryDto>> GetDashboardSummaryAsync(CancellationToken ct = default);
    Task<ApiCallResult<List<LandLotDto>>> GetLotsAsync(CancellationToken ct = default);
    Task<ApiCallResult<List<IoTNodeDto>>> GetNodesAsync(CancellationToken ct = default);
    Task<ApiCallResult<List<FieldAlertDto>>> GetAlertsAsync(CancellationToken ct = default);
    Task<ApiCallResult<FieldAlertDto>> ChangeAlertStatusAsync(int id, AlertStatus status, string? notes = null, CancellationToken ct = default);
    Task<ApiCallResult<PhytosanitaryDiagnosticDto>> DiagnoseAsync(DiagnoseRequestDto dto, CancellationToken ct = default);
    Task<ApiCallResult<ChatResponseDto>> ChatAsync(ChatRequestDto dto, CancellationToken ct = default);
}

public class ApiClientService : IApiClientService
{
    private readonly SessionService _session;
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ApiClientService(SessionService session)
    {
        _session = session;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    }

    private string Url(string relative) => $"{_session.ApiBaseUrl.TrimEnd('/')}/{relative.TrimStart('/')}";

    public Task<ApiCallResult<LoginResponseDto>> LoginAsync(LoginRequestDto dto, CancellationToken ct = default) =>
        SendAsync<LoginResponseDto>(() => _http.PostAsJsonAsync(Url(OPlentyConstants.Routes.AuthLogin), dto, JsonOptions, ct), ct);

    public Task<ApiCallResult<RecoverResponseDto>> RecoverAsync(RecoverRequestDto dto, CancellationToken ct = default) =>
        SendAsync<RecoverResponseDto>(() => _http.PostAsJsonAsync(Url(OPlentyConstants.Routes.AuthRecover), dto, JsonOptions, ct), ct);

    public Task<ApiCallResult<DashboardSummaryDto>> GetDashboardSummaryAsync(CancellationToken ct = default) =>
        SendAsync<DashboardSummaryDto>(() => _http.GetAsync(Url(OPlentyConstants.Routes.DashboardSummary), ct), ct);

    public Task<ApiCallResult<List<LandLotDto>>> GetLotsAsync(CancellationToken ct = default) =>
        SendAsync<List<LandLotDto>>(() => _http.GetAsync(Url(OPlentyConstants.Routes.Lots), ct), ct);

    public Task<ApiCallResult<List<IoTNodeDto>>> GetNodesAsync(CancellationToken ct = default) =>
        SendAsync<List<IoTNodeDto>>(() => _http.GetAsync(Url(OPlentyConstants.Routes.Nodes), ct), ct);

    public Task<ApiCallResult<List<FieldAlertDto>>> GetAlertsAsync(CancellationToken ct = default) =>
        SendAsync<List<FieldAlertDto>>(() => _http.GetAsync(Url(OPlentyConstants.Routes.Alerts), ct), ct);

    public Task<ApiCallResult<FieldAlertDto>> ChangeAlertStatusAsync(int id, AlertStatus status, string? notes = null, CancellationToken ct = default) =>
        SendAsync<FieldAlertDto>(() => _http.PatchAsJsonAsync(
            Url($"{OPlentyConstants.Routes.Alerts}/{id}/status"),
            new AlertStatusUpdateDto { Status = status, TechnicianNotes = notes },
            JsonOptions, ct), ct);

    public Task<ApiCallResult<PhytosanitaryDiagnosticDto>> DiagnoseAsync(DiagnoseRequestDto dto, CancellationToken ct = default) =>
        SendAsync<PhytosanitaryDiagnosticDto>(() => _http.PostAsJsonAsync(Url(OPlentyConstants.Routes.AiDiagnose), dto, JsonOptions, ct), ct);

    public Task<ApiCallResult<ChatResponseDto>> ChatAsync(ChatRequestDto dto, CancellationToken ct = default) =>
        SendAsync<ChatResponseDto>(() => _http.PostAsJsonAsync(Url(OPlentyConstants.Routes.AiChat), dto, JsonOptions, ct), ct);

    private async Task<ApiCallResult<T>> SendAsync<T>(Func<Task<HttpResponseMessage>> action, CancellationToken ct)
    {
        try
        {
            using var resp = await action();
            _session.IsOnline = true;
            if (resp.IsSuccessStatusCode)
            {
                var data = await resp.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
                return data is null
                    ? ApiCallResult<T>.Fail("La API devolvió una respuesta vacía.")
                    : ApiCallResult<T>.Ok(data);
            }

            var err = await resp.Content.ReadAsStringAsync(ct);
            return ApiCallResult<T>.Fail(ExtractMessage(err, (int)resp.StatusCode));
        }
        catch (HttpRequestException)
        {
            _session.IsOnline = false;
            return ApiCallResult<T>.Fail($"Sin conexión con OPlenty.Api ({_session.ApiBaseUrl}). Se usa caché local SQLite.", offline: true);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            _session.IsOnline = false;
            return ApiCallResult<T>.Fail("Tiempo de espera agotado. Trabajando en modo offline SQLite.", offline: true);
        }
        catch (Exception ex)
        {
            return ApiCallResult<T>.Fail(ex.Message);
        }
    }

    private static string ExtractMessage(string raw, int statusCode)
    {
        if (string.IsNullOrWhiteSpace(raw)) return $"Error HTTP {statusCode}.";
        try
        {
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String) return m.GetString()!;
                if (root.TryGetProperty("detail", out var d) && d.ValueKind == JsonValueKind.String) return d.GetString()!;
            }
        }
        catch (JsonException) { }
        return raw.Length > 180 ? raw[..180] : raw;
    }
}
