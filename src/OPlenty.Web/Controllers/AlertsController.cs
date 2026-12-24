using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPlenty.Shared.Dtos;
using OPlenty.Shared.Enums;
using OPlenty.Web.Models;
using OPlenty.Web.Services;

namespace OPlenty.Web.Controllers;

[Authorize]
public class AlertsController(IOPlentyApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? lotId = null, string? crop = null, AlertStatus? status = null,
        AlertSeverity? severity = null, CancellationToken ct = default)
    {
        var countersTask = api.GetAlertCountersAsync(ct);
        var alertsTask = api.GetAlertsAsync(status: status, severity: severity, landLotId: lotId, ct: ct);
        var settingsTask = api.GetAlertSettingsAsync(ct);
        var lotsTask = api.GetLotsAsync(ct);
        await Task.WhenAll(countersTask, alertsTask, settingsTask, lotsTask);

        var alerts = alertsTask.Result.Data ?? new();
        if (!string.IsNullOrWhiteSpace(crop))
            alerts = alerts.Where(a => string.Equals(a.CropName, crop, StringComparison.OrdinalIgnoreCase)).ToList();

        var lots = lotsTask.Result.Data ?? new();
        var cropNames = lots.SelectMany(l => l.Crops).Select(c => c.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n).ToList();

        var vm = new AlertsPageViewModel
        {
            Counters = countersTask.Result.Data ?? new(),
            Alerts = alerts,
            Settings = settingsTask.Result.Data ?? new(),
            Lots = lots,
            CropNames = cropNames,
            FilterLotId = lotId,
            FilterCrop = crop,
            FilterStatus = status,
            FilterSeverity = severity,
            ErrorMessage = !alertsTask.Result.Success ? alertsTask.Result.ErrorMessage : null,
            IsOffline = alertsTask.Result.IsOffline
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, AlertStatus status, string? technicianNotes, CancellationToken ct)
    {
        var res = await api.ChangeAlertStatusAsync(id, new AlertStatusUpdateDto
        {
            Status = status,
            TechnicianNotes = technicianNotes
        }, ct);

        if (res.Success) TempData["Success"] = $"Alerta #{id} actualizada a {status}.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudo actualizar la alerta.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSettings(List<AlertSettingsDto> settings, bool notifyInAppAll, bool notifyEmailAll,
        string? recipientEmailAll, CancellationToken ct)
    {
        foreach (var s in settings)
        {
            s.NotifyInApp = notifyInAppAll;
            s.NotifyEmail = notifyEmailAll;
            if (!string.IsNullOrWhiteSpace(recipientEmailAll))
                s.RecipientEmail = recipientEmailAll.Trim();
        }

        var res = await api.UpdateAllAlertSettingsAsync(settings, ct);
        if (res.Success) TempData["Success"] = "Umbrales y notificaciones guardados. Estados de lotes recalculados.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudieron guardar los umbrales.";

        return RedirectToAction(nameof(Index));
    }
}
