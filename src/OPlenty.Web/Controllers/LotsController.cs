using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPlenty.Shared.Dtos;
using OPlenty.Web.Models;
using OPlenty.Web.Services;

namespace OPlenty.Web.Controllers;

[Authorize]
public class LotsController(IOPlentyApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var lotsTask = api.GetLotsAsync(ct);
        var cropsTask = api.GetCropsAsync(ct: ct);
        await Task.WhenAll(lotsTask, cropsTask);

        var vm = new LotsCropsPageViewModel
        {
            Lots = lotsTask.Result.Data ?? new(),
            Crops = cropsTask.Result.Data ?? new(),
            ErrorMessage = !lotsTask.Result.Success ? lotsTask.Result.ErrorMessage : null,
            IsOffline = lotsTask.Result.IsOffline
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLot(LandLotUpsertDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.AreaHectares <= 0)
        {
            TempData["Error"] = "Ingresa un nombre válido y superficie mayor a 0 ha.";
            return RedirectToAction(nameof(Index));
        }
        var res = await api.CreateLotAsync(dto, ct);
        if (res.Success) TempData["Success"] = $"Terreno '{dto.Name}' creado correctamente.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudo crear el terreno.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateLot(int id, LandLotUpsertDto dto, CancellationToken ct)
    {
        var res = await api.UpdateLotAsync(id, dto, ct);
        if (res.Success) TempData["Success"] = $"Terreno '{dto.Name}' actualizado.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudo actualizar el terreno.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLot(int id, CancellationToken ct)
    {
        var res = await api.DeleteLotAsync(id, ct);
        if (res.Success) TempData["Success"] = "Terreno archivado/eliminado.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudo eliminar el terreno.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCrop(CropUpsertDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.AreaHectares <= 0 || dto.LandLotId <= 0)
        {
            TempData["Error"] = "Completa terreno, nombre del cultivo y superficie válida.";
            return RedirectToAction(nameof(Index));
        }
        var res = await api.CreateCropAsync(dto, ct);
        if (res.Success) TempData["Success"] = $"Cultivo '{dto.Name}' asociado correctamente.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudo crear el cultivo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCrop(int id, CropUpsertDto dto, CancellationToken ct)
    {
        var res = await api.UpdateCropAsync(id, dto, ct);
        if (res.Success) TempData["Success"] = $"Cultivo '{dto.Name}' actualizado.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudo actualizar el cultivo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCrop(int id, CancellationToken ct)
    {
        var res = await api.DeleteCropAsync(id, ct);
        if (res.Success) TempData["Success"] = "Cultivo eliminado.";
        else TempData["Error"] = res.ErrorMessage ?? "No se pudo eliminar el cultivo.";
        return RedirectToAction(nameof(Index));
    }
}
