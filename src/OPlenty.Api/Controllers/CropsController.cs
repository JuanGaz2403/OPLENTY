using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data;
using OPlenty.Api.Data.Entities;
using OPlenty.Api.Infrastructure;
using OPlenty.Shared.Dtos;

namespace OPlenty.Api.Controllers;

/// <summary>Módulo 1 CRUD — Cultivos.</summary>
[ApiController]
[Route("api/crops")]
[Produces("application/json")]
public class CropsController(OPlentyDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CropDto>>> GetAll([FromQuery] int? landLotId, CancellationToken ct)
    {
        var query = db.Crops.AsNoTracking().Include(c => c.LandLot).AsQueryable();
        if (landLotId is { } lotId) query = query.Where(c => c.LandLotId == lotId);
        var crops = await query.OrderBy(c => c.LandLotId).ThenBy(c => c.Name).ToListAsync(ct);
        return Ok(crops.Select(c => c.ToDto()).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CropDto>> Get(int id, CancellationToken ct)
    {
        var crop = await db.Crops.AsNoTracking().Include(c => c.LandLot).FirstOrDefaultAsync(c => c.Id == id, ct);
        return crop is null ? NotFound() : Ok(crop.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<CropDto>> Create(CropUpsertDto dto, CancellationToken ct)
    {
        if (!await db.LandLots.AnyAsync(l => l.Id == dto.LandLotId, ct)) return BadRequest("El lote indicado no existe.");

        var crop = new Crop();
        Apply(crop, dto);
        db.Crops.Add(crop);
        await db.SaveChangesAsync(ct);
        await db.Entry(crop).Reference(c => c.LandLot).LoadAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = crop.Id }, crop.ToDto());
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CropDto>> Update(int id, CropUpsertDto dto, CancellationToken ct)
    {
        var crop = await db.Crops.Include(c => c.LandLot).FirstOrDefaultAsync(c => c.Id == id, ct);
        if (crop is null) return NotFound();
        if (!await db.LandLots.AnyAsync(l => l.Id == dto.LandLotId, ct)) return BadRequest("El lote indicado no existe.");

        Apply(crop, dto);
        await db.SaveChangesAsync(ct);
        await db.Entry(crop).Reference(c => c.LandLot).LoadAsync(ct);
        return Ok(crop.ToDto());
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await db.Crops.Where(c => c.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFound() : NoContent();
    }

    private static void Apply(Crop crop, CropUpsertDto dto)
    {
        crop.LandLotId = dto.LandLotId;
        crop.Name = dto.Name.Trim();
        crop.Variety = dto.Variety;
        crop.AreaHectares = dto.AreaHectares;
        crop.PlantingDate = DateTime.SpecifyKind(dto.PlantingDate.Date, DateTimeKind.Utc);
        crop.PhenologicalStage = dto.PhenologicalStage;
        crop.RecommendedAction = dto.RecommendedAction;
    }
}
