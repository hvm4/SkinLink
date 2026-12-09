using Microsoft.AspNetCore.Mvc;

namespace Skinlink.Web.Controllers;

public partial class VentaController
{
    /// <summary>
    /// Tras editar o cancelar una venta vuelve a la página desde la que se llegó (p. ej. "Mis activos en venta").
    /// Si no hay origen válido (solo se admiten rutas locales), vuelve a la pantalla de la operación.
    /// </summary>
    private IActionResult VolverAOrigen(string? returnUrl, string accion, object? routeValues)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction(accion, routeValues);
    }
}
