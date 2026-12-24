using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data;
using OPlenty.Api.Data.Entities;
using OPlenty.Api.Infrastructure;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;

namespace OPlenty.Api.Controllers;

/// <summary>Módulo 2 CRUD — Nodos IoT (sensores de suelo y cámaras).</summary>
[ApiController]
[Route("api/nodes")]
[Produces("application/json")]
public class NodesController(OPlentyDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<IoTNodeDto>>> GetAll([FromQuery] int? landLotId, [FromQuery] NodeType? type,
        [FromQuery] NodeStatus? status, CancellationToken ct)
    {
        var query = db.IoTNodes.AsNoTracking().Include(n => n.LandLot).AsQueryable();
        if (landLotId is { } lotId) query = query.Where(n => n.LandLotId == lotId);
        if (type is { } t) query = query.Where(n => n.Type == t);
        if (status is { } s) query = query.Where(n => n.Status == s);
        var nodes = await query.OrderBy(n => n.Code).ToListAsync(ct);
        return Ok(nodes.Select(n => n.ToDto()).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<IoTNodeDto>> Get(int id, CancellationToken ct)
    {
        var node = await db.IoTNodes.AsNoTracking().Include(n => n.LandLot).FirstOrDefaultAsync(n => n.Id == id, ct);
        return node is null ? NotFound() : Ok(node.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<IoTNodeDto>> Create(IoTNodeUpsertDto dto, CancellationToken ct)
    {
        var error = await ValidateAsync(dto, null, ct);
        if (error is not null) return BadRequest(error);

        var node = new IoTNode { LastSeenAt = null };
        Apply(node, dto);
        db.IoTNodes.Add(node);
        await db.SaveChangesAsync(ct);
        await db.Entry(node).Reference(n => n.LandLot).LoadAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = node.Id }, node.ToDto());
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<IoTNodeDto>> Update(int id, IoTNodeUpsertDto dto, CancellationToken ct)
    {
        var node = await db.IoTNodes.FirstOrDefaultAsync(n => n.Id == id, ct);
        if (node is null) return NotFound();
        var error = await ValidateAsync(dto, id, ct);
        if (error is not null) return BadRequest(error);

        Apply(node, dto);
        await db.SaveChangesAsync(ct);
        await db.Entry(node).Reference(n => n.LandLot).LoadAsync(ct);
        return Ok(node.ToDto());
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        if (!await db.IoTNodes.AnyAsync(n => n.Id == id, ct)) return NotFound();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.SensorReadings.Where(r => r.IoTNodeId == id).ExecuteDeleteAsync(ct);
        await db.CameraCaptures.Where(c => c.IoTNodeId == id).ExecuteDeleteAsync(ct);
        await db.IoTNodes.Where(n => n.Id == id).ExecuteDeleteAsync(ct);
        await tx.CommitAsync(ct);
        return NoContent();
    }

    private async Task<string?> ValidateAsync(IoTNodeUpsertDto dto, int? id, CancellationToken ct)
    {
        if (!await db.LandLots.AnyAsync(l => l.Id == dto.LandLotId, ct)) return "El lote indicado no existe.";
        var code = dto.Code.Trim().ToUpperInvariant();
        if (await db.IoTNodes.AnyAsync(n => n.Code == code && n.Id != id, ct)) return $"Ya existe un nodo con el código {code}.";
        return null;
    }

    private static void Apply(IoTNode node, IoTNodeUpsertDto dto)
    {
        node.LandLotId = dto.LandLotId;
        node.Code = dto.Code.Trim().ToUpperInvariant();
        node.Type = dto.Type;
        node.Status = dto.Status;
        node.Latitude = dto.Latitude;
        node.Longitude = dto.Longitude;
        node.SamplingIntervalMinutes = dto.SamplingIntervalMinutes;
    }
}
