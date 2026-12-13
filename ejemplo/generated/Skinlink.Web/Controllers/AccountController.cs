using System.Security.Claims;
using ejemplo.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Skinlink.Web.Assemblers;
using Skinlink.Web.Utils.Security;
using Skinlink.Web.ViewModels;

namespace Skinlink.Web.Controllers;

public sealed class AccountController : Controller
{
    private readonly ejemplo.Application.Services.UsuarioService _UsuarioService;
    private readonly ejemplo.Application.Abstractions.IUnitOfWorkFactory _factory;
    public AccountController(ejemplo.Application.Services.UsuarioService UsuarioService, ejemplo.Application.Abstractions.IUnitOfWorkFactory factory)
    {
        _UsuarioService = UsuarioService;
        _factory = factory;
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        ModelState.Remove(nameof(model.Id));
        if (!ModelState.IsValid) return View(model);
        var rawIdentifier = model.Identifier ?? Convert.ToString(model.Id, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(rawIdentifier))
        {
            ModelState.AddModelError(nameof(model.Identifier), "Debes indicar el identificador de acceso.");
            return View(model);
        }
        switch (model.UserClass)
        {
            case "Usuario":
            {
                var token = await _UsuarioService.LoginAsync(rawIdentifier, model.Password);
                if (string.IsNullOrWhiteSpace(token)) break;
                await using var unit = _factory.Create();
                var matches = (await unit.UsuarioRepository.ReadAllAsync()).Where(item => item.Correo == rawIdentifier).Take(2).ToList();
                var entity = matches.Count == 1 ? matches[0] : null;
                if (entity is null) break;
                await HariaWebAuthentication.SignInAsync(HttpContext, "Usuario", entity.Id, entity);
                HttpContext.Session.SetUser(UsuarioAssembler.ToViewModel(entity));
                return Url.IsLocalUrl(model.ReturnUrl) ? LocalRedirect(model.ReturnUrl!) : RedirectToAction("Index", "Home");
            }
        }
        ModelState.AddModelError(string.Empty, "Credenciales incorrectas.");
        return View(model);
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public IActionResult GoogleLogin(string? returnUrl = null)
    {
        var redirectUrl = Url.Action(nameof(GoogleResponse), "Account", new { returnUrl });
        var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
        return Challenge(properties, GoogleDefaults.AuthenticationScheme);
    }

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> GoogleResponse(string? returnUrl = null)
    {
        var authResult = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (!authResult.Succeeded || authResult.Principal is null)
        {
            TempData["Error"] = "No se pudo completar el inicio de sesión con Google.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var correo = authResult.Principal.FindFirstValue(ClaimTypes.Email)?.Trim();
        if (string.IsNullOrWhiteSpace(correo))
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Error"] = "Google no ha proporcionado una dirección de correo electrónico.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var nombreGoogle = authResult.Principal.FindFirstValue(ClaimTypes.Name)?.Trim();
        if (string.IsNullOrWhiteSpace(nombreGoogle))
        {
            nombreGoogle = correo.Split('@')[0];
        }

        await using var unit = _factory.Create();
        var usuarios = await unit.UsuarioRepository.ReadAllAsync();
        var entity = usuarios.FirstOrDefault(u =>
            string.Equals(u.Correo?.Trim(), correo, StringComparison.OrdinalIgnoreCase));

        if (entity is null)
        {
            // Primera vez que accede con Google: se crea su cuenta con monedero e inventario vacíos.
            var contrasenaAleatoria = Guid.NewGuid().ToString("N") + "Aa1!";
            entity = await _UsuarioService.NewAsync(
                nombreGoogle,
                correo,
                contrasenaAleatoria,
                DateTime.Today.AddYears(-18),
                EstadoCuenta.Activo,
                1,
                0,
                DateTime.UtcNow,
                true,
                "es",
                true,
                CuentaNueva.Monedero(),
                CuentaNueva.Inventario());

            TempData["Exito"] = $"¡Bienvenido a SkinLink, {entity.NombreUsuario}! Tu cuenta se ha creado con Google.";
        }

        await HariaWebAuthentication.SignInAsync(HttpContext, "Usuario", entity.Id, entity);
        HttpContext.Session.SetUser(UsuarioAssembler.ToViewModel(entity));

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home");
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.ClearClasses();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult AccessDenied() => View();
}