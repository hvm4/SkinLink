using System.Security.Claims;
using ejemplo.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Skinlink.Web.Assemblers;
using Skinlink.Web.Utils.Security;

namespace Skinlink.Web.Controllers;

// Inicio de sesión con Google, separado de AccountController (lo genera HARIA Web).
public sealed class AccesoGoogleController : Controller
{
    public const string EsquemaGoogle = "Google";

    private readonly ejemplo.Application.Services.UsuarioService _usuarioService;
    private readonly ejemplo.Application.Abstractions.IUnitOfWorkFactory _factory;
    private readonly IAuthenticationSchemeProvider _esquemas;

    public AccesoGoogleController(
        ejemplo.Application.Services.UsuarioService usuarioService,
        ejemplo.Application.Abstractions.IUnitOfWorkFactory factory,
        IAuthenticationSchemeProvider esquemas)
    {
        _usuarioService = usuarioService;
        _factory = factory;
        _esquemas = esquemas;
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Entrar(string? returnUrl = null)
    {
        if (await _esquemas.GetSchemeAsync(EsquemaGoogle) is null)
        {
            TempData["Error"] = "El inicio de sesión con Google no está configurado en este equipo.";
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        var redirectUrl = Url.Action(nameof(Respuesta), new { returnUrl });
        var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
        return Challenge(properties, EsquemaGoogle);
    }

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Respuesta(string? returnUrl = null)
    {
        var authResult = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (!authResult.Succeeded || authResult.Principal is null)
        {
            TempData["Error"] = "No se pudo completar el inicio de sesión con Google.";
            return RedirectToAction("Login", "Account", new { returnUrl });
        }

        var correo = authResult.Principal.FindFirstValue(ClaimTypes.Email)?.Trim();
        if (string.IsNullOrWhiteSpace(correo))
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Error"] = "Google no ha proporcionado una dirección de correo electrónico.";
            return RedirectToAction("Login", "Account", new { returnUrl });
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
            entity = await _usuarioService.NewAsync(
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
}
