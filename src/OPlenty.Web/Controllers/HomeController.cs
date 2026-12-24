using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;
using OPlenty.Web.Models;
using OPlenty.Web.Services;

namespace OPlenty.Web.Controllers;

[Authorize]
public class HomeController(IOPlentyApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var res = await api.GetDashboardSummaryAsync(ct);
        var vm = new DashboardViewModel
        {
            Summary = res.Data,
            ErrorMessage = res.Success ? null : res.ErrorMessage,
            IsOffline = res.IsOffline
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SimulateLot1Alert(CancellationToken ct)
    {
        var res = await api.IngestTelemetryAsync(new TelemetryIngestDto
        {
            NodeCode = "SEN-01",
            SoilMoisturePct = 24m,
            TemperatureC = 32m
        }, ct);

        if (res.Success && res.Data is not null)
            TempData["Success"] = $"Simulación aplicada: {res.Data.Message}";
        else
            TempData["Error"] = res.ErrorMessage ?? "No se pudo simular la lectura.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestoreLot1(CancellationToken ct)
    {
        var res = await api.IngestTelemetryAsync(new TelemetryIngestDto
        {
            NodeCode = "SEN-01",
            SoilMoisturePct = 68m,
            TemperatureC = 24m
        }, ct);

        if (res.Success)
        {
            // Cerrar alertas abiertas de Lote 1 si se originaron por la demo.
            var open = await api.GetAlertsAsync(landLotId: res.Data?.LandLotId ?? 1, activeOnly: true, ct: ct);
            if (open.Success && open.Data is not null)
            {
                foreach (var a in open.Data)
                {
                    await api.ChangeAlertStatusAsync(a.Id, new AlertStatusUpdateDto
                    {
                        Status = AlertStatus.Atendida,
                        TechnicianNotes = "Lectura restaurada a condiciones óptimas (68 % / 24 °C)."
                    }, ct);
                }
            }
            TempData["Success"] = "Lote 1 restaurado a 68 % de humedad y 24 °C (estado Óptimo).";
        }
        else
        {
            TempData["Error"] = res.ErrorMessage ?? "No se pudo restaurar el lote.";
        }

        return RedirectToAction(nameof(Index));
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
