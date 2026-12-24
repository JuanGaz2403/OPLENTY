using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OPlenty.Api.Data;
using OPlenty.Api.Infrastructure;
using OPlenty.Api.Services;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;

namespace OPlenty.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Produces("application/json")]
public class DashboardController(OPlentyDbContext db, IFieldInsightsService insights, IWeatherService weather) : ControllerBase
{
    /// <summary>KPIs del inicio: humedad/temperatura medias, clima, lotes, alertas y proyección económica.</summary>
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> Summary(CancellationToken ct)
    {
        var farm = await db.Farms.AsNoTracking().OrderBy(f => f.Id).FirstOrDefaultAsync(ct);
        if (farm is null) return NotFound("No hay finca registrada.");

        var lots = await insights.GetLotSummariesAsync(ct);
        var withReadings = lots.Where(l => l.SoilMoisturePct.HasValue).ToList();

        var summary = new DashboardSummaryDto
        {
            Farm = farm.ToDto(lots.Count),
            AvgSoilMoisturePct = withReadings.Count == 0 ? 0 : Math.Round(withReadings.Average(l => l.SoilMoisturePct!.Value), 1),
            AvgTemperatureC = withReadings.Count == 0 ? 0 : Math.Round(withReadings.Average(l => l.TemperatureC!.Value), 1),
            Weather = await weather.GetCurrentAsync(ct),
            Lots = lots,
            Economics = insights.BuildEconomics(lots),
            Alerts = await insights.GetAlertCountersAsync(ct),
            LastUpdatedAt = lots.Max(l => l.LastReadingAt) ?? DateTime.UtcNow
        };

        var worst = lots.Where(l => l.HealthStatus != LotHealthStatus.Optimo)
            .OrderByDescending(l => l.HealthStatus).ThenBy(l => l.SoilMoisturePct).FirstOrDefault();
        if (worst is not null)
        {
            summary.PriorityBanner = new PriorityBannerDto
            {
                Title = "Hoy, prioriza el agua",
                Message = $"{worst.Name} ({worst.CropName}) tiene {worst.SoilMoisturePct:0.#} % de humedad, por debajo de su umbral de {worst.MoistureThresholdPct:0.#} %. {worst.RecommendedAction}",
                Level = worst.HealthStatus
            };
        }

        return Ok(summary);
    }
}
