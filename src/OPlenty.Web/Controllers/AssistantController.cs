using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPlenty.Shared.Dtos;
using OPlenty.Web.Models;
using OPlenty.Web.Services;

namespace OPlenty.Web.Controllers;

[Authorize]
public class AssistantController(IOPlentyApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var summary = await api.GetDashboardSummaryAsync(ct);
        var vm = new AssistantViewModel
        {
            Lots = summary.Data?.Lots ?? new(),
            Weather = summary.Data?.Weather,
            ErrorMessage = summary.Success ? null : summary.ErrorMessage,
            IsOffline = summary.IsOffline
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> SendMessage([FromBody] ChatRequestDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Message))
            return BadRequest(new { success = false, error = "Escribe una pregunta para el asistente." });

        var res = await api.ChatAsync(dto, ct);
        if (!res.Success || res.Data is null)
            return Ok(new { success = false, error = res.ErrorMessage ?? "No se pudo consultar al asistente." });

        return Ok(new
        {
            success = true,
            reply = res.Data.Reply,
            metrics = res.Data.Metrics,
            quickReplies = res.Data.QuickReplies
        });
    }
}
