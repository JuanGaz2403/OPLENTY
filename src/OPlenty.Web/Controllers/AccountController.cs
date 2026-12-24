using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPlenty.Shared.Dtos;
using OPlenty.Web.Models;
using OPlenty.Web.Services;

namespace OPlenty.Web.Controllers;

[AllowAnonymous]
public class AccountController(IOPlentyApiClient api) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var res = await api.LoginAsync(new LoginRequestDto { Email = vm.Email, Password = vm.Password }, ct);
        if (!res.Success || res.Data is not { Success: true, User: not null })
        {
            vm.ErrorMessage = res.ErrorMessage ?? res.Data?.Message ?? "Credenciales inválidas.";
            vm.ApiOffline = res.IsOffline;
            return View(vm);
        }

        var user = res.Data.User;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("initials", string.IsNullOrWhiteSpace(user.Initials) ? "MR" : user.Initials)
        };
        if (!string.IsNullOrWhiteSpace(res.Data.Token))
            claims.Add(new Claim("api_token", res.Data.Token));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var props = new AuthenticationProperties
        {
            IsPersistent = vm.RememberMe,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
        };

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), props);

        if (!string.IsNullOrWhiteSpace(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
            return Redirect(vm.ReturnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Recover() => View(new RecoverViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Recover(RecoverViewModel vm, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var res = await api.RecoverAsync(new RecoverRequestDto { Email = vm.Email }, ct);
        if (res.Success && res.Data is not null)
        {
            vm.Submitted = true;
            vm.ResultMessage = res.Data.Message;
        }
        else
        {
            vm.ErrorMessage = res.ErrorMessage ?? "No se pudo procesar la solicitud.";
        }
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }
}
