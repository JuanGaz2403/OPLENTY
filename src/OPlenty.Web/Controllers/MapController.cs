using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPlenty.Web.Models;
using OPlenty.Web.Services;

namespace OPlenty.Web.Controllers;

[Authorize]
public class MapController(IOPlentyApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? lotId = null, CancellationToken ct = default)
    {
        var lotsTask = api.GetLotsAsync(ct);
        var nodesTask = api.GetNodesAsync(ct: ct);
        await Task.WhenAll(lotsTask, nodesTask);

        var vm = new MapViewModel
        {
            Lots = lotsTask.Result.Data ?? new(),
            Nodes = nodesTask.Result.Data ?? new(),
            SelectedLotId = lotId,
            ErrorMessage = !lotsTask.Result.Success ? lotsTask.Result.ErrorMessage : null,
            IsOffline = lotsTask.Result.IsOffline
        };
        return View(vm);
    }
}
