using System.Text.Json;
using OPlenty.Api.Data.Entities;
using OPlenty.Shared.Dtos;

namespace OPlenty.Api.Infrastructure;

/// <summary>Mapeos manuales Entidad → DTO (sin dependencias extra).</summary>
public static class Mappings
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static FarmDto ToDto(this Farm f, int lotCount) => new()
    {
        Id = f.Id, Name = f.Name, Location = f.Location, TotalHectares = f.TotalHectares, LotCount = lotCount
    };

    public static UserDto ToDto(this User u) => new()
    {
        Id = u.Id, FullName = u.FullName, Email = u.Email, Role = u.Role,
        Initials = string.Concat(u.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])))
    };

    public static CropDto ToDto(this Crop c) => new()
    {
        Id = c.Id, LandLotId = c.LandLotId, LandLotName = c.LandLot?.Name, Name = c.Name, Variety = c.Variety,
        AreaHectares = c.AreaHectares, PlantingDate = c.PlantingDate, PhenologicalStage = c.PhenologicalStage,
        RecommendedAction = c.RecommendedAction
    };

    public static IoTNodeDto ToDto(this IoTNode n) => new()
    {
        Id = n.Id, LandLotId = n.LandLotId, LandLotName = n.LandLot?.Name, Code = n.Code, Type = n.Type, Status = n.Status,
        Latitude = n.Latitude, Longitude = n.Longitude, SamplingIntervalMinutes = n.SamplingIntervalMinutes,
        LastSeenAt = n.LastSeenAt,
        IsOnline = n.Status == Shared.Enums.NodeStatus.Activo && n.LastSeenAt.HasValue &&
                   n.LastSeenAt.Value > DateTime.UtcNow.AddMinutes(-3 * Math.Max(n.SamplingIntervalMinutes, 5))
    };

    public static SensorReadingDto ToDto(this SensorReading r) => new()
    {
        Id = r.Id, IoTNodeId = r.IoTNodeId, NodeCode = r.IoTNode?.Code, LandLotId = r.LandLotId,
        SoilMoisturePct = r.SoilMoisturePct, TemperatureC = r.TemperatureC, RecordedAt = r.RecordedAt
    };

    public static CameraCaptureDto ToDto(this CameraCapture c) => new()
    {
        Id = c.Id, IoTNodeId = c.IoTNodeId, CameraCode = c.IoTNode?.Code, LandLotId = c.LandLotId,
        LandLotName = c.LandLot?.Name, CropName = c.LandLot?.Crops.FirstOrDefault()?.Name,
        ImageUrl = c.ImageUrl, AiSummaryTitle = c.AiSummaryTitle, AiSummaryDetail = c.AiSummaryDetail,
        Severity = c.Severity, ReviewStatus = c.ReviewStatus, CapturedAt = c.CapturedAt
    };

    public static FieldAlertDto ToDto(this FieldAlert a) => new()
    {
        Id = a.Id, LandLotId = a.LandLotId, LandLotName = a.LandLot?.Name, CropName = a.LandLot?.Crops.FirstOrDefault()?.Name,
        Title = a.Title, Description = a.Description, Severity = a.Severity, Status = a.Status,
        SoilMoisturePct = a.SoilMoisturePct, TemperatureC = a.TemperatureC, TechnicianNotes = a.TechnicianNotes,
        CreatedAt = a.CreatedAt, ResolvedAt = a.ResolvedAt
    };

    public static AlertSettingsDto ToDto(this AlertSettings s) => new()
    {
        Id = s.Id, LandLotId = s.LandLotId, LandLotName = s.LandLot?.Name, CropName = s.LandLot?.Crops.FirstOrDefault()?.Name,
        MoistureThresholdPct = s.MoistureThresholdPct, SeverityLevel = s.SeverityLevel, NotifyInApp = s.NotifyInApp,
        NotifyEmail = s.NotifyEmail, RecipientEmail = s.RecipientEmail
    };

    public static PhytosanitaryDiagnosticDto ToDto(this PhytosanitaryDiagnostic d) => new()
    {
        Id = d.Id, LandLotId = d.LandLotId, LandLotName = d.LandLot?.Name, CropName = d.CropName, ImageUrl = d.ImageUrl,
        SymptomsText = d.SymptomsText, DurationText = d.DurationText,
        Evidence = new DiagnosticEvidenceDto
        {
            SoilMoisturePct = d.SoilMoistureSnapshot, TemperatureC = d.TemperatureSnapshot,
            MoistureThresholdPct = d.LandLot?.MoistureThresholdPct ?? 0,
            LotHealthStatus = d.LandLot?.HealthStatus ?? default,
            Hsv = Deserialize<HsvSummaryDto>(d.HsvJsonSummary)
        },
        AiResultTitle = d.AiResultTitle, AiResultDetail = d.AiResultDetail, Severity = d.Severity, ConfidencePct = d.ConfidencePct,
        OtherPossibleCauses = Deserialize<List<string>>(d.OtherPossibleCauses) ?? new(),
        RecommendedSteps = Deserialize<List<string>>(d.RecommendedStepsJson) ?? new(),
        Metrics = new AiMetricsDto
        {
            Model = d.ModelUsed ?? Shared.Constants.OPlentyConstants.GroqModel,
            EngineLabel = Shared.Constants.OPlentyConstants.AiEngineLabel,
            LatencyMs = d.LatencyMs, EstimatedTokenSavingsPct = d.EstimatedTokenSavingsPct, UsedFallback = d.UsedFallback
        },
        CreatedAt = d.CreatedAt
    };

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Json);

    public static T? Deserialize<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return default;
        try { return JsonSerializer.Deserialize<T>(json, Json); }
        catch (JsonException) { return default; }
    }
}
