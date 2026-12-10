using ejemplo.Application.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Skinlink.Web.Utils.Security;
using Skinlink.Web.ViewModels;

namespace Skinlink.Web.ViewComponents;

/// <summary>
/// Saldo disponible del usuario autenticado para la barra superior.
/// No pinta nada para el administrador, para cuentas sin rol (suspendidas) ni si algo falla:
/// la barra nunca debe romper una página.
/// </summary>
public sealed class SaldoMonederoViewComponent : ViewComponent
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private readonly ILogger<SaldoMonederoViewComponent> _logger;

    public SaldoMonederoViewComponent(IUnitOfWorkFactory unitOfWorkFactory, ILogger<SaldoMonederoViewComponent> logger)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
        _logger = logger;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var user = HttpContext.User;
        if (!user.IsInRole(Roles.Usuario)) return Content(string.Empty);

        var usuarioId = user.GetUsuarioId();
        if (usuarioId is null) return Content(string.Empty);

        try
        {
            await using var unitOfWork = _unitOfWorkFactory.Create();
            var usuario = await unitOfWork.UsuarioRepository.ReadAsync(usuarioId.Value);   // carga también su monedero
            var monedero = usuario?.Monedero;
            if (monedero is null) return Content(string.Empty);

            return View(new SaldoMonederoViewModel
            {
                MonederoId = monedero.Id,
                SaldoDisponible = monedero.SaldoDisponible?.Valor ?? 0,
                Divisa = monedero.SaldoDisponible?.Divisa ?? "EUR"
            });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "No se pudo cargar el saldo del monedero para la barra superior.");
            return Content(string.Empty);
        }
    }
}
