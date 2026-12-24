using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPlenty.Shared.Dtos;
using OPlenty.Web.Models;
using OPlenty.Web.Services;

namespace OPlenty.Web.Controllers;

[Authorize]
public class NodesController(IOPlentyApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? lotId = null, CancellationToken ct = default)
    {
        var nodesTask = api.GetNodesAsync(ct: ct);
        var lotsTask = api.GetLotsAsync(ct);
        await Task.WhenAll(nodesTask, lotsTask);

        var lots = lotsTask.Result.Data ?? new();
        var selectedLot = lots.FirstOrDefault(l => l.Id == lotId) ?? lots.FirstOrDefault();

        List<SensorReadingDto> readings = new();
        if (selectedLot is not null)
        {
            var r = await api.GetLotReadingsAsync(selectedLot.Id, 24, ct);
            if (r.Success && r.Data is not null) readings = r.Data;
        }

        var vm = new NodesPageViewModel
        {
            Nodes = nodesTask.Result.Data ?? new(),
            Lots = lots,
            SelectedLotId = selectedLot?.Id,
            InitialReadings = readings,
            SelectedLotThreshold = selectedLot?.MoistureThresholdPct ?? 45m,
            ErrorMessage = !nodesTask.Result.Success ? nodesTask.Result.ErrorMessage : null,
            IsOffline = nodesTask.Result.IsOffline
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Readings(int lotId, int hours = 24, CancellationToken ct = default)
    {
        var res = await api.GetLotReadingsAsync(lotId, hours, ct);
        return Ok(new { success = res.Success, readings = res.Data ?? new List<SensorReadingDto>() });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(IoTNodeUpsertDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Code))
        {
            TempData["Error"] = "Ingresa un código para el nodo (ej. SEN-04).";
            return RedirectToAction(nameof(Index));
        }
        var res = await api.CreateNodeAsync(dto, ct);
        if (res.Success) TempData["Success"] = $"Nodo {dto.Code.ToUpperInvariant()} registrado.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudo registrar el nodo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, IoTNodeUpsertDto dto, CancellationToken ct)
    {
        var res = await api.UpdateNodeAsync(id, dto, ct);
        if (res.Success) TempData["Success"] = $"Nodo {dto.Code} actualizado.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudo actualizar el nodo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var res = await api.DeleteNodeAsync(id, ct);
        if (res.Success) TempData["Success"] = "Nodo eliminado.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudo eliminar el nodo.";
        return RedirectToAction(nameof(Index));
    }
}
