using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OPlenty.Shared.Constants;
using OPlenty.Shared.Dtos;
using OPlenty.Web.Models;
using OPlenty.Web.Services;

namespace OPlenty.Web.Infrastructure;

/// <summary>Puebla ViewData["Shell"] con datos de la finca y alertas para el sidebar y topbar.</summary>
public class ShellContextFilter(IOPlentyApiClient api) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.Controller is Controller controller)
        {
            var controllerName = context.RouteData.Values["controller"]?.ToString() ?? string.Empty;
            var isAccount = controllerName.Equals("Account", StringComparison.OrdinalIgnoreCase);

            if (!isAccount && controller.User.Identity?.IsAuthenticated == true)
            {
                var shell = new ShellViewModel
                {
                    UserName = controller.User.FindFirstValue(ClaimTypes.Name) ?? "María Rodríguez",
                    UserRole = controller.User.FindFirstValue(ClaimTypes.Role) ?? "Administrador",
                    UserInitials = controller.User.FindFirstValue("initials") ?? "MR",
                    ActiveController = controllerName
                };

                var summary = await api.GetDashboardSummaryAsync(context.HttpContext.RequestAborted);
                if (summary.Success && summary.Data is not null)
                {
                    shell.FarmName = summary.Data.Farm.Name;
                    shell.FarmLocation = summary.Data.Farm.Location;
                    shell.TotalHectares = summary.Data.Farm.TotalHectares;
                    shell.LotCount = summary.Data.Farm.LotCount;
                    shell.ActiveAlertsCount = summary.Data.Alerts.Active;
                    shell.LastUpdatedAt = summary.Data.LastUpdatedAt;
                    shell.Lots = summary.Data.Lots;
                    shell.ApiOnline = true;
                }
                else
                {
                    shell.FarmName = OPlentyConstants.DefaultFarmName;
                    shell.FarmLocation = OPlentyConstants.DefaultFarmLocation;
                    shell.ApiOnline = !summary.IsOffline;
                    shell.ApiError = summary.ErrorMessage;
                }

                controller.ViewData["Shell"] = shell;
            }
        }

        await next();
    }
}
