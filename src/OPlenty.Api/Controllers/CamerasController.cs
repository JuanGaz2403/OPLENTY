using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data;
using OPlenty.Api.Data.Entities;
using OPlenty.Api.Infrastructure;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;

namespace OPlenty.Api.Controllers;

/// <summary>Módulo 2 CRUD — Centro de monitoreo de cámaras (capturas con dictamen IA).</summary>
[ApiController]
[Route("api/cameras")]
[Produces("application/json")]
public class CamerasController(OPlentyDbContext db) : ControllerBase
{
    /// <summary>Lista capturas. Filtro <c>tab</c>: todas | porrevisar | revisadas.</summary>
    [HttpGet]
    public async Task<ActionResult<List<CameraCaptureDto>>> GetAll([FromQuery] string? tab, [FromQuery] CaptureReviewStatus? status,
        [FromQuery] int? landLotId, CancellationToken ct)
    {
        var query = Query();
        if (landLotId is { } lotId) query = query.Where(c => c.LandLotId == lotId);
        if (status is { } s) query = query.Where(c => c.ReviewStatus == s);
        query = tab?.ToLowerInvariant() switch
        {
            "porrevisar" or "por-revisar" => query.Where(c => c.ReviewStatus != CaptureReviewStatus.Revisada),
            "revisadas" => query.Where(c => c.ReviewStatus == CaptureReviewStatus.Revisada),
            _ => query
        };
        var captures = await query.OrderByDescending(c => c.CapturedAt).ToListAsync(ct);
        return Ok(captures.Select(c => c.ToDto()).ToList());
    }

    /// <summary>Métricas superiores del centro de monitoreo.</summary>
    [HttpGet("overview")]
    public async Task<ActionResult<CameraOverviewDto>> Overview(CancellationToken ct)
    {
        var cameras = await db.IoTNodes.Where(n => n.Type == NodeType.CamaraCultivo).Select(n => n.Status).ToListAsync(ct);
        var reviews = await db.CameraCaptures.Select(c => c.ReviewStatus).ToListAsync(ct);
        return Ok(new CameraOverviewDto
        {
            TotalCameras = cameras.Count,
            ActiveCameras = cameras.Count(s => s == NodeStatus.Activo),
            TotalCaptures = reviews.Count,
            PendingReview = reviews.Count(r => r != CaptureReviewStatus.Revisada),
            Reviewed = reviews.Count(r => r == CaptureReviewStatus.Revisada)
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CameraCaptureDto>> Get(int id, CancellationToken ct)
    {
        var capture = await Query().FirstOrDefaultAsync(c => c.Id == id, ct);
        return capture is null ? NotFound() : Ok(capture.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<CameraCaptureDto>> Create(CameraCaptureUpsertDto dto, CancellationToken ct)
    {
        var node = await db.IoTNodes.FirstOrDefaultAsync(n => n.Id == dto.IoTNodeId, ct);
        if (node is null) return BadRequest("La cámara indicada no existe.");
        if (node.Type != NodeType.CamaraCultivo) return BadRequest("El nodo indicado no es una cámara.");

        var capture = new CameraCapture();
        Apply(capture, dto, node);
        db.CameraCaptures.Add(capture);
        node.LastSeenAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = capture.Id }, (await Query().FirstAsync(c => c.Id == capture.Id, ct)).ToDto());
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CameraCaptureDto>> Update(int id, CameraCaptureUpsertDto dto, CancellationToken ct)
    {
        var capture = await db.CameraCaptures.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (capture is null) return NotFound();
        var node = await db.IoTNodes.FirstOrDefaultAsync(n => n.Id == dto.IoTNodeId, ct);
        if (node is null) return BadRequest("La cámara indicada no existe.");

        Apply(capture, dto, node);
        await db.SaveChangesAsync(ct);
        return Ok((await Query().FirstAsync(c => c.Id == id, ct)).ToDto());
    }

    /// <summary>Botón "Marcar revisada" (o cambiar el estado de revisión).</summary>
    [HttpPatch("{id:int}/review")]
    public async Task<ActionResult<CameraCaptureDto>> Review(int id, CaptureReviewUpdateDto dto, CancellationToken ct)
    {
        var capture = await db.CameraCaptures.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (capture is null) return NotFound();
        capture.ReviewStatus = dto.ReviewStatus;
        await db.SaveChangesAsync(ct);
        return Ok((await Query().FirstAsync(c => c.Id == id, ct)).ToDto());
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await db.CameraCaptures.Where(c => c.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFound() : NoContent();
    }

    private IQueryable<CameraCapture> Query() => db.CameraCaptures.AsNoTracking()
        .Include(c => c.IoTNode)
        .Include(c => c.LandLot).ThenInclude(l => l!.Crops);

    private static void Apply(CameraCapture capture, CameraCaptureUpsertDto dto, IoTNode node)
    {
        capture.IoTNodeId = node.Id;
        capture.LandLotId = dto.LandLotId ?? node.LandLotId;
        capture.ImageUrl = dto.ImageUrl;
        capture.AiSummaryTitle = dto.AiSummaryTitle;
        capture.AiSummaryDetail = dto.AiSummaryDetail;
        capture.Severity = dto.Severity;
        capture.ReviewStatus = dto.ReviewStatus;
        capture.CapturedAt = dto.CapturedAt?.ToUniversalTime() ?? (capture.CapturedAt == default ? DateTime.UtcNow : capture.CapturedAt);
    }
}
