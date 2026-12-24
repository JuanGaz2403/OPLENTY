using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data;
using OPlenty.Api.Data.Entities;
using OPlenty.Api.Infrastructure;
using OPlenty.Api.Services;
using OPlenty.Shared.Dtos;

namespace OPlenty.Api.Controllers;

/// <summary>Diagnóstico fitosanitario IA (Módulo 3 CRUD) y O'Plenty Assistant.</summary>
[ApiController]
[Route("api/ai")]
[Produces("application/json")]
public class AiController(
    OPlentyDbContext db,
    IGroqAiService ai,
    IFieldInsightsService insights,
    IWeatherService weather) : ControllerBase
{
    /// <summary>
    /// Analiza una planta con telemetría del lote + resumen HSV local usando Groq (<c>openai/gpt-oss-20b</c>).
    /// Si no hay API key o red, responde con el motor agronómico local. El resultado se guarda.
    /// </summary>
    [HttpPost("diagnose")]
    public async Task<ActionResult<PhytosanitaryDiagnosticDto>> Diagnose(DiagnoseRequestDto dto, CancellationToken ct)
    {
        var lot = await db.LandLots.Include(l => l.Crops).FirstOrDefaultAsync(l => l.Id == dto.LandLotId, ct);
        if (lot is null) return NotFound(new ProblemDetails { Title = "Lote no encontrado", Status = 404 });

        var latest = await insights.GetLatestReadingAsync(lot.Id, ct);
        var cropName = string.IsNullOrWhiteSpace(dto.CropName)
            ? lot.Crops.OrderByDescending(c => c.PlantingDate).FirstOrDefault()?.Name ?? "Cultivo"
            : dto.CropName.Trim();

        var outcome = await ai.DiagnoseAsync(new DiagnosisContext(
            lot.Name, cropName, dto.SymptomsText, dto.DurationText, dto.Hsv,
            latest?.SoilMoisturePct, latest?.TemperatureC, lot.MoistureThresholdPct, lot.HealthStatus,
            dto.ImageBase64?.Length), ct);

        var entity = new PhytosanitaryDiagnostic
        {
            LandLotId = lot.Id,
            CropName = cropName,
            ImageUrl = dto.ImageUrl,
            SymptomsText = dto.SymptomsText,
            DurationText = dto.DurationText,
            HsvJsonSummary = dto.Hsv is null ? null : Mappings.Serialize(dto.Hsv),
            SoilMoistureSnapshot = latest?.SoilMoisturePct,
            TemperatureSnapshot = latest?.TemperatureC,
            AiResultTitle = Truncate(outcome.Title, 150),
            AiResultDetail = Truncate(outcome.Detail, 2000),
            OtherPossibleCauses = Mappings.Serialize(outcome.OtherPossibleCauses),
            RecommendedStepsJson = Mappings.Serialize(outcome.RecommendedSteps),
            Severity = outcome.Severity,
            ConfidencePct = outcome.ConfidencePct,
            ModelUsed = outcome.Metrics.Model,
            UsedFallback = outcome.Metrics.UsedFallback,
            LatencyMs = outcome.Metrics.LatencyMs,
            EstimatedTokenSavingsPct = outcome.Metrics.EstimatedTokenSavingsPct,
            CreatedAt = DateTime.UtcNow
        };
        db.PhytosanitaryDiagnostics.Add(entity);
        await db.SaveChangesAsync(ct);

        entity.LandLot = lot;
        var result = entity.ToDto();
        result.Metrics = outcome.Metrics; // métricas completas (tokens, motivo de fallback)
        return CreatedAtAction(nameof(GetDiagnostic), new { id = entity.Id }, result);
    }

    /// <summary>O'Plenty Assistant: inyecta la telemetría real de todos los lotes en el system prompt.</summary>
    [HttpPost("chat")]
    public async Task<ActionResult<ChatResponseDto>> Chat(ChatRequestDto dto, CancellationToken ct)
    {
        var lots = await insights.GetLotSummariesAsync(ct);
        var currentWeather = await weather.GetCurrentAsync(ct);

        var (reply, metrics) = await ai.ChatAsync(new ChatContext(dto.Message, dto.History, lots, currentWeather, dto.LandLotId, dto.Hsv), ct);

        return Ok(new ChatResponseDto
        {
            Reply = reply,
            Metrics = metrics,
            LotsContext = lots,
            QuickReplies = ["Estado Lote 1", "Riego hoy", "¿Qué lote está en riesgo?", "Resumen del campo"],
            CreatedAt = DateTime.UtcNow
        });
    }

    // ---------------- CRUD de diagnósticos guardados ----------------

    [HttpGet("diagnostics")]
    public async Task<ActionResult<List<PhytosanitaryDiagnosticDto>>> GetDiagnostics([FromQuery] int? landLotId, CancellationToken ct)
    {
        var query = db.PhytosanitaryDiagnostics.AsNoTracking().Include(d => d.LandLot).AsQueryable();
        if (landLotId is { } lotId) query = query.Where(d => d.LandLotId == lotId);
        var items = await query.OrderByDescending(d => d.CreatedAt).ToListAsync(ct);
        return Ok(items.Select(d => d.ToDto()).ToList());
    }

    [HttpGet("diagnostics/{id:int}")]
    public async Task<ActionResult<PhytosanitaryDiagnosticDto>> GetDiagnostic(int id, CancellationToken ct)
    {
        var d = await db.PhytosanitaryDiagnostics.AsNoTracking().Include(x => x.LandLot).FirstOrDefaultAsync(x => x.Id == id, ct);
        return d is null ? NotFound() : Ok(d.ToDto());
    }

    [HttpPut("diagnostics/{id:int}")]
    public async Task<ActionResult<PhytosanitaryDiagnosticDto>> UpdateDiagnostic(int id, DiagnosticUpdateDto dto, CancellationToken ct)
    {
        var d = await db.PhytosanitaryDiagnostics.Include(x => x.LandLot).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (d is null) return NotFound();
        d.AiResultTitle = dto.AiResultTitle;
        d.AiResultDetail = dto.AiResultDetail;
        d.SymptomsText = dto.SymptomsText;
        d.DurationText = dto.DurationText;
        d.OtherPossibleCauses = Mappings.Serialize(dto.OtherPossibleCauses);
        d.RecommendedStepsJson = Mappings.Serialize(dto.RecommendedSteps);
        await db.SaveChangesAsync(ct);
        return Ok(d.ToDto());
    }

    [HttpDelete("diagnostics/{id:int}")]
    public async Task<IActionResult> DeleteDiagnostic(int id, CancellationToken ct)
    {
        var deleted = await db.PhytosanitaryDiagnostics.Where(d => d.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFound() : NoContent();
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];
}
