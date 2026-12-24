using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPlenty.Shared.Enums;
using OPlenty.Web.Models;
using OPlenty.Web.Services;

namespace OPlenty.Web.Controllers;

[Authorize]
public class CamerasController(IOPlentyApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string tab = "todas", int? lotId = null, string? camera = null,
        AlertSeverity? severity = null, CancellationToken ct = default)
    {
        var overviewTask = api.GetCameraOverviewAsync(ct);
        var allTask = api.GetCamerasAsync(ct: ct);
        var lotsTask = api.GetLotsAsync(ct);
        await Task.WhenAll(overviewTask, allTask, lotsTask);

        var all = allTask.Result.Data ?? new();
        var filtered = all.AsEnumerable();
        if (lotId is { } lid) filtered = filtered.Where(c => c.LandLotId == lid);
        if (!string.IsNullOrWhiteSpace(camera)) filtered = filtered.Where(c => string.Equals(c.CameraCode, camera, StringComparison.OrdinalIgnoreCase));
        if (severity is { } sv) filtered = filtered.Where(c => c.Severity == sv);
        filtered = tab.ToLowerInvariant() switch
        {
            "porrevisar" => filtered.Where(c => c.ReviewStatus != CaptureReviewStatus.Revisada),
            "revisadas" => filtered.Where(c => c.ReviewStatus == CaptureReviewStatus.Revisada),
            _ => filtered
        };

        var vm = new CamerasPageViewModel
        {
            Overview = overviewTask.Result.Data ?? new(),
            AllCaptures = all,
            Captures = filtered.ToList(),
            Lots = lotsTask.Result.Data ?? new(),
            ActiveTab = tab.ToLowerInvariant(),
            FilterLotId = lotId,
            FilterCamera = camera,
            FilterSeverity = severity,
            ErrorMessage = !allTask.Result.Success ? allTask.Result.ErrorMessage : null,
            IsOffline = allTask.Result.IsOffline
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, CaptureReviewStatus status = CaptureReviewStatus.Revisada, string tab = "todas", CancellationToken ct = default)
    {
        var res = await api.ReviewCaptureAsync(id, status, ct);
        if (res.Success) TempData["Success"] = $"Captura marcada como {status}.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudo actualizar la captura.";
        return RedirectToAction(nameof(Index), new { tab });
    }
}
