using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data;
using OPlenty.Api.Infrastructure;
using OPlenty.Api.Services;
using OPlenty.Shared.Dtos;

namespace OPlenty.Api.Controllers;

/// <summary>Ingesta de telemetría IoT (sensores reales o simulador).</summary>
[ApiController]
[Route("api/telemetry")]
[Produces("application/json")]
public class TelemetryController(ITelemetryService telemetry, OPlentyDbContext db) : ControllerBase
{
    /// <summary>
    /// Guarda la lectura, recalcula el <c>HealthStatus</c> del lote según su umbral y crea una alerta
    /// automática si la humedad cae por debajo del límite.
    /// </summary>
    /// <remarks>Ejemplo: { "nodeCode": "SEN-01", "soilMoisturePct": 24, "temperatureC": 32 }</remarks>
    [HttpPost("ingest")]
    [ProducesResponseType<TelemetryIngestResultDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<TelemetryIngestResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TelemetryIngestResultDto>> Ingest(TelemetryIngestDto dto, CancellationToken ct)
    {
        var (result, error) = await telemetry.IngestAsync(dto, ct);
        if (result is null) return NotFound(new ProblemDetails { Title = "Nodo no encontrado", Detail = error, Status = 404 });
        return result.AlertTriggered ? StatusCode(StatusCodes.Status201Created, result) : Ok(result);
    }

    /// <summary>Últimas lecturas registradas (todas las fincas/lotes).</summary>
    [HttpGet("latest")]
    public async Task<ActionResult<List<SensorReadingDto>>> Latest([FromQuery] int take = 20, CancellationToken ct = default)
    {
        var readings = await db.SensorReadings.AsNoTracking().Include(r => r.IoTNode)
            .OrderByDescending(r => r.RecordedAt).Take(Math.Clamp(take, 1, 200)).ToListAsync(ct);
        return Ok(readings.Select(r => r.ToDto()).ToList());
    }
}
