using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data;
using OPlenty.Api.Data.Entities;
using OPlenty.Api.Infrastructure;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;
using OPlenty.Shared.Rules;

namespace OPlenty.Api.Controllers;

/// <summary>Módulo 1 CRUD — Terrenos / Lotes.</summary>
[ApiController]
[Route("api/lots")]
[Produces("application/json")]
public class LotsController(OPlentyDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<LandLotDto>>> GetAll(CancellationToken ct)
    {
        var lots = await Query().OrderBy(l => l.Name).ToListAsync(ct);
        var result = new List<LandLotDto>();
        foreach (var lot in lots) result.Add(await ToDtoAsync(lot, ct));
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LandLotDto>> Get(int id, CancellationToken ct)
    {
        var lot = await Query().FirstOrDefaultAsync(l => l.Id == id, ct);
        return lot is null ? NotFound() : Ok(await ToDtoAsync(lot, ct));
    }

    /// <summary>Historial de lecturas del lote (por defecto últimas 24 h).</summary>
    [HttpGet("{id:int}/readings")]
    public async Task<ActionResult<List<SensorReadingDto>>> Readings(int id, [FromQuery] int hours = 24, CancellationToken ct = default)
    {
        if (!await db.LandLots.AnyAsync(l => l.Id == id, ct)) return NotFound();
        var since = DateTime.UtcNow.AddHours(-Math.Clamp(hours, 1, 24 * 90));
        var readings = await db.SensorReadings.AsNoTracking().Include(r => r.IoTNode)
            .Where(r => r.LandLotId == id && r.RecordedAt >= since)
            .OrderBy(r => r.RecordedAt).ToListAsync(ct);
        return Ok(readings.Select(r => r.ToDto()).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<LandLotDto>> Create(LandLotUpsertDto dto, CancellationToken ct)
    {
        var farmId = dto.FarmId ?? await db.Farms.OrderBy(f => f.Id).Select(f => f.Id).FirstOrDefaultAsync(ct);
        if (!await db.Farms.AnyAsync(f => f.Id == farmId, ct)) return BadRequest("La finca indicada no existe.");

        var lot = new LandLot
        {
            FarmId = farmId,
            Name = dto.Name.Trim(),
            AreaHectares = dto.AreaHectares,
            Location = dto.Location,
            BoundaryGeoJson = dto.BoundaryGeoJson,
            HealthStatus = dto.HealthStatus ?? LotHealthStatus.Optimo,
            MoistureThresholdPct = dto.MoistureThresholdPct,
            EstimatedMonthlyProfitUsd = dto.EstimatedMonthlyProfitUsd,
            AlertSettings = new AlertSettings
            {
                MoistureThresholdPct = dto.MoistureThresholdPct,
                SeverityLevel = AlertSeverity.Alta,
                NotifyInApp = true
            }
        };
        db.LandLots.Add(lot);
        await db.SaveChangesAsync(ct);

        var created = await Query().FirstAsync(l => l.Id == lot.Id, ct);
        return CreatedAtAction(nameof(Get), new { id = lot.Id }, await ToDtoAsync(created, ct));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<LandLotDto>> Update(int id, LandLotUpsertDto dto, CancellationToken ct)
    {
        var lot = await db.LandLots.Include(l => l.AlertSettings).FirstOrDefaultAsync(l => l.Id == id, ct);
        if (lot is null) return NotFound();

        lot.Name = dto.Name.Trim();
        lot.AreaHectares = dto.AreaHectares;
        lot.Location = dto.Location;
        lot.BoundaryGeoJson = dto.BoundaryGeoJson ?? lot.BoundaryGeoJson;
        lot.MoistureThresholdPct = dto.MoistureThresholdPct;
        lot.EstimatedMonthlyProfitUsd = dto.EstimatedMonthlyProfitUsd;
        if (dto.FarmId is { } farmId) lot.FarmId = farmId;
        if (lot.AlertSettings is not null) lot.AlertSettings.MoistureThresholdPct = dto.MoistureThresholdPct;

        // Recalcular el estado con la última lectura salvo que se fuerce manualmente.
        var latest = await db.SensorReadings.Where(r => r.LandLotId == id).OrderByDescending(r => r.RecordedAt).FirstOrDefaultAsync(ct);
        lot.HealthStatus = dto.HealthStatus
                           ?? (latest is null ? lot.HealthStatus : HealthRules.Evaluate(latest.SoilMoisturePct, latest.TemperatureC, lot.MoistureThresholdPct));

        await db.SaveChangesAsync(ct);
        return Ok(await ToDtoAsync(await Query().FirstAsync(l => l.Id == id, ct), ct));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        if (!await db.LandLots.AnyAsync(l => l.Id == id, ct)) return NotFound();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Las FK nodo→lecturas/capturas son NoAction: se eliminan explícitamente antes del lote.
        await db.SensorReadings.Where(r => r.LandLotId == id).ExecuteDeleteAsync(ct);
        await db.CameraCaptures.Where(c => c.LandLotId == id).ExecuteDeleteAsync(ct);
        await db.LandLots.Where(l => l.Id == id).ExecuteDeleteAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    private IQueryable<LandLot> Query() => db.LandLots.AsNoTracking()
        .Include(l => l.Crops)
        .Include(l => l.Nodes);

    private async Task<LandLotDto> ToDtoAsync(LandLot lot, CancellationToken ct)
    {
        var latest = await db.SensorReadings.AsNoTracking().Include(r => r.IoTNode)
            .Where(r => r.LandLotId == lot.Id).OrderByDescending(r => r.RecordedAt).FirstOrDefaultAsync(ct);
        var openAlerts = await db.FieldAlerts.CountAsync(a => a.LandLotId == lot.Id &&
            (a.Status == AlertStatus.Pendiente || a.Status == AlertStatus.EnRevision), ct);

        return new LandLotDto
        {
            Id = lot.Id,
            FarmId = lot.FarmId,
            Name = lot.Name,
            AreaHectares = lot.AreaHectares,
            Location = lot.Location,
            BoundaryGeoJson = lot.BoundaryGeoJson,
            HealthStatus = lot.HealthStatus,
            MoistureThresholdPct = lot.MoistureThresholdPct,
            EstimatedMonthlyProfitUsd = lot.EstimatedMonthlyProfitUsd,
            LatestReading = latest?.ToDto(),
            Crops = lot.Crops.Select(c => { c.LandLot = lot; return c.ToDto(); }).ToList(),
            Nodes = lot.Nodes.Select(n => { n.LandLot = lot; return n.ToDto(); }).ToList(),
            OpenAlerts = openAlerts
        };
    }
}
