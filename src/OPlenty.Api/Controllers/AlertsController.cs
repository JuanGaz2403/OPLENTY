using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data;
using OPlenty.Api.Data.Entities;
using OPlenty.Api.Infrastructure;
using OPlenty.Api.Services;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;
using OPlenty.Shared.Rules;

namespace OPlenty.Api.Controllers;

/// <summary>Módulo 3 CRUD — Alertas de campo, cambio de estado y umbrales/notificaciones.</summary>
[ApiController]
[Route("api/alerts")]
[Produces("application/json")]
public class AlertsController(OPlentyDbContext db, IFieldInsightsService insights, ITelemetryService telemetry) : ControllerBase
{
    /// <summary>Lista alertas con filtros opcionales. <c>activeOnly=true</c> → Pendiente + EnRevision.</summary>
    [HttpGet]
    public async Task<ActionResult<List<FieldAlertDto>>> GetAll([FromQuery] AlertStatus? status, [FromQuery] AlertSeverity? severity,
        [FromQuery] int? landLotId, [FromQuery] bool activeOnly = false, CancellationToken ct = default)
    {
        var query = Query();
        if (status is { } st) query = query.Where(a => a.Status == st);
        if (severity is { } sv) query = query.Where(a => a.Severity == sv);
        if (landLotId is { } lotId) query = query.Where(a => a.LandLotId == lotId);
        if (activeOnly) query = query.Where(a => a.Status == AlertStatus.Pendiente || a.Status == AlertStatus.EnRevision);

        var alerts = await query.ToListAsync(ct);
        return Ok(alerts
            .OrderByDescending(a => a.Status.IsOpen())
            .ThenByDescending(a => a.Severity)
            .ThenByDescending(a => a.CreatedAt)
            .Select(a => a.ToDto()).ToList());
    }

    /// <summary>Contadores superiores (Crítica, Alta, Activas).</summary>
    [HttpGet("counters")]
    public Task<AlertCountersDto> Counters(CancellationToken ct) => insights.GetAlertCountersAsync(ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FieldAlertDto>> Get(int id, CancellationToken ct)
    {
        var alert = await Query().FirstOrDefaultAsync(a => a.Id == id, ct);
        return alert is null ? NotFound() : Ok(alert.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<FieldAlertDto>> Create(FieldAlertUpsertDto dto, CancellationToken ct)
    {
        if (!await db.LandLots.AnyAsync(l => l.Id == dto.LandLotId, ct)) return BadRequest("El lote indicado no existe.");
        var alert = new FieldAlert { CreatedAt = DateTime.UtcNow };
        Apply(alert, dto);
        db.FieldAlerts.Add(alert);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = alert.Id }, (await Query().FirstAsync(a => a.Id == alert.Id, ct)).ToDto());
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<FieldAlertDto>> Update(int id, FieldAlertUpsertDto dto, CancellationToken ct)
    {
        var alert = await db.FieldAlerts.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (alert is null) return NotFound();
        if (!await db.LandLots.AnyAsync(l => l.Id == dto.LandLotId, ct)) return BadRequest("El lote indicado no existe.");
        Apply(alert, dto);
        await db.SaveChangesAsync(ct);
        return Ok((await Query().FirstAsync(a => a.Id == id, ct)).ToDto());
    }

    /// <summary>Cambio de estado: Pendiente | EnRevision ("Revisar") | Atendida ("Marcar atendida") | Descartada ("Descartar").</summary>
    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<FieldAlertDto>> ChangeStatus(int id, AlertStatusUpdateDto dto, CancellationToken ct)
    {
        var alert = await db.FieldAlerts.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (alert is null) return NotFound();

        alert.Status = dto.Status;
        if (!string.IsNullOrWhiteSpace(dto.TechnicianNotes)) alert.TechnicianNotes = dto.TechnicianNotes;
        alert.ResolvedAt = dto.Status is AlertStatus.Atendida or AlertStatus.Descartada ? DateTime.UtcNow : null;

        await db.SaveChangesAsync(ct);
        return Ok((await Query().FirstAsync(a => a.Id == id, ct)).ToDto());
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await db.FieldAlerts.Where(a => a.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFound() : NoContent();
    }

    // ---------------- Umbrales y notificaciones ----------------

    [HttpGet("settings")]
    public async Task<ActionResult<List<AlertSettingsDto>>> GetSettings(CancellationToken ct)
    {
        await EnsureSettingsForAllLotsAsync(ct);
        var settings = await SettingsQuery().OrderBy(s => s.LandLot!.Name).ToListAsync(ct);
        return Ok(settings.Select(s => s.ToDto()).ToList());
    }

    [HttpGet("settings/{landLotId:int}")]
    public async Task<ActionResult<AlertSettingsDto>> GetSettingsForLot(int landLotId, CancellationToken ct)
    {
        await EnsureSettingsForAllLotsAsync(ct);
        var s = await SettingsQuery().FirstOrDefaultAsync(x => x.LandLotId == landLotId, ct);
        return s is null ? NotFound() : Ok(s.ToDto());
    }

    /// <summary>Actualiza umbral y notificaciones de un lote; sincroniza el umbral del lote y recalcula su estado.</summary>
    [HttpPut("settings/{landLotId:int}")]
    public async Task<ActionResult<AlertSettingsDto>> UpdateSettings(int landLotId, AlertSettingsUpdateDto dto, CancellationToken ct)
    {
        var lot = await db.LandLots.Include(l => l.AlertSettings).FirstOrDefaultAsync(l => l.Id == landLotId, ct);
        if (lot is null) return NotFound();

        lot.AlertSettings ??= new AlertSettings { LandLotId = landLotId };
        lot.AlertSettings.MoistureThresholdPct = dto.MoistureThresholdPct;
        lot.AlertSettings.SeverityLevel = dto.SeverityLevel;
        lot.AlertSettings.NotifyInApp = dto.NotifyInApp;
        lot.AlertSettings.NotifyEmail = dto.NotifyEmail;
        lot.AlertSettings.RecipientEmail = dto.RecipientEmail;
        lot.MoistureThresholdPct = dto.MoistureThresholdPct;
        await db.SaveChangesAsync(ct);

        await telemetry.RecalculateLotStatusAsync(landLotId, ct);
        var updated = await SettingsQuery().FirstAsync(s => s.LandLotId == landLotId, ct);
        return Ok(updated.ToDto());
    }

    /// <summary>Actualización masiva desde el panel "Umbrales y notificaciones".</summary>
    [HttpPut("settings")]
    public async Task<ActionResult<List<AlertSettingsDto>>> UpdateAllSettings(List<AlertSettingsDto> items, CancellationToken ct)
    {
        foreach (var item in items)
        {
            var result = await UpdateSettings(item.LandLotId, new AlertSettingsUpdateDto
            {
                MoistureThresholdPct = item.MoistureThresholdPct,
                SeverityLevel = item.SeverityLevel,
                NotifyInApp = item.NotifyInApp,
                NotifyEmail = item.NotifyEmail,
                RecipientEmail = item.RecipientEmail
            }, ct);
            if (result.Result is NotFoundResult) return NotFound($"Lote {item.LandLotId} no existe.");
        }
        return await GetSettings(ct);
    }

    private IQueryable<FieldAlert> Query() => db.FieldAlerts.AsNoTracking()
        .Include(a => a.LandLot).ThenInclude(l => l!.Crops);

    private IQueryable<AlertSettings> SettingsQuery() => db.AlertSettings.AsNoTracking()
        .Include(s => s.LandLot).ThenInclude(l => l!.Crops);

    private async Task EnsureSettingsForAllLotsAsync(CancellationToken ct)
    {
        var missing = await db.LandLots.Where(l => l.AlertSettings == null).ToListAsync(ct);
        if (missing.Count == 0) return;
        foreach (var lot in missing)
            db.AlertSettings.Add(new AlertSettings
            {
                LandLotId = lot.Id, MoistureThresholdPct = lot.MoistureThresholdPct,
                SeverityLevel = AlertSeverity.Alta, NotifyInApp = true
            });
        await db.SaveChangesAsync(ct);
    }

    private static void Apply(FieldAlert alert, FieldAlertUpsertDto dto)
    {
        alert.LandLotId = dto.LandLotId;
        alert.Title = dto.Title.Trim();
        alert.Description = dto.Description;
        alert.Severity = dto.Severity;
        alert.SoilMoisturePct = dto.SoilMoisturePct;
        alert.TemperatureC = dto.TemperatureC;
        alert.TechnicianNotes = dto.TechnicianNotes;
        if (alert.Status != dto.Status)
            alert.ResolvedAt = dto.Status is AlertStatus.Atendida or AlertStatus.Descartada ? DateTime.UtcNow : null;
        alert.Status = dto.Status;
    }
}
