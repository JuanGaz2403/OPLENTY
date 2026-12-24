using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPlenty.Shared.Dtos;
using OPlenty.Web.Models;
using OPlenty.Web.Services;

namespace OPlenty.Web.Controllers;

[Authorize]
public class DiagnosticController(IOPlentyApiClient api) : Controller
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    [HttpGet]
    public async Task<IActionResult> Index(int? lotId = null, int? viewId = null, CancellationToken ct = default)
    {
        var vm = await BuildViewModelAsync(lotId, viewId, ct);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Analyze(DiagnosticPageViewModel input, CancellationToken ct)
    {
        HsvSummaryDto? hsv = null;
        if (!string.IsNullOrWhiteSpace(input.HsvJson))
        {
            try { hsv = JsonSerializer.Deserialize<HsvSummaryDto>(input.HsvJson, JsonOpts); }
            catch (JsonException) { hsv = null; }
        }

        var res = await api.DiagnoseAsync(new DiagnoseRequestDto
        {
            LandLotId = input.SelectedLotId,
            CropName = input.CropName,
            SymptomsText = input.SymptomsText,
            DurationText = input.DurationText,
            Hsv = hsv,
            ImageUrl = string.IsNullOrWhiteSpace(input.ImageUrl) ? "/images/hoja-ejemplo.svg" : input.ImageUrl
        }, ct);

        var vm = await BuildViewModelAsync(input.SelectedLotId, null, ct);
        vm.CropName = input.CropName;
        vm.SymptomsText = input.SymptomsText;
        vm.DurationText = input.DurationText;
        vm.HsvJson = input.HsvJson;
        vm.ImageUrl = input.ImageUrl;

        if (res.Success && res.Data is not null)
        {
            vm.CurrentResult = res.Data;
            TempData["Success"] = $"Análisis completado en {res.Data.Metrics.LatencyMs} ms (ahorro estimado de tokens: {res.Data.Metrics.EstimatedTokenSavingsPct:0.#}%).";
        }
        else
        {
            vm.ErrorMessage = res.ErrorMessage ?? "No se pudo ejecutar el diagnóstico.";
        }

        return View("Index", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var res = await api.DeleteDiagnosticAsync(id, ct);
        if (res.Success) TempData["Success"] = "Diagnóstico eliminado del historial.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudo eliminar el diagnóstico.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<DiagnosticPageViewModel> BuildViewModelAsync(int? lotId, int? viewId, CancellationToken ct)
    {
        var lotsTask = api.GetLotsAsync(ct);
        var histTask = api.GetDiagnosticsAsync(ct: ct);
        await Task.WhenAll(lotsTask, histTask);

        var lots = lotsTask.Result.Data ?? new();
        var history = histTask.Result.Data ?? new();
        var selectedLot = lots.FirstOrDefault(l => l.Id == lotId)
                          ?? lots.OrderByDescending(l => l.HealthStatus).FirstOrDefault();

        var current = viewId.HasValue
            ? history.FirstOrDefault(h => h.Id == viewId.Value)
            : history.FirstOrDefault();

        return new DiagnosticPageViewModel
        {
            Lots = lots,
            History = history,
            CurrentResult = current,
            SelectedLotId = selectedLot?.Id ?? 0,
            CropName = selectedLot?.Crops.FirstOrDefault()?.Name ?? string.Empty,
            ErrorMessage = !lotsTask.Result.Success ? lotsTask.Result.ErrorMessage : null,
            IsOffline = lotsTask.Result.IsOffline
        };
    }
}
