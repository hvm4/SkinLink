using ejemplo.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Skinlink.Web.Assemblers;
using Skinlink.Web.Utils.Security;
using Skinlink.Web.ViewModels;

namespace Skinlink.Web.Controllers;

/// <summary>Pantallas del monedero: confirmaciones de depósito y retirada, y datos extra de Monedero y Retirar saldo.</summary>
public partial class MonederoController
{
    /// <summary>Pantalla de confirmación a la que redirige DepositarFondos (POST) cuando el depósito se completa.</summary>
    [HttpGet]
    public Task<IActionResult> DepositoRealizado(int id) =>
        MostrarMovimientoAsync(id, TipoTransaccion.Deposito, nameof(DepositarFondos));

    /// <summary>Pantalla de confirmación a la que redirige RetirarSaldoWallet (POST) cuando la retirada se registra.</summary>
    [HttpGet]
    public Task<IActionResult> RetiradaSolicitada(int id) =>
        MostrarMovimientoAsync(id, TipoTransaccion.Retiro, nameof(RetirarSaldoWallet));

    private async Task<IActionResult> MostrarMovimientoAsync(int id, TipoTransaccion tipo, string accionOrigen)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        await unitOfWork.UsuarioRepository.ReadAllAsync();      // enlaza Monedero.Usuario
        await unitOfWork.MonederoRepository.ReadAllAsync();     // enlaza Transaccion.Monedero
        var transacciones = await unitOfWork.TransaccionRepository.ReadAllAsync();

        var transaccion = transacciones.FirstOrDefault(t => t.Id == id);
        if (transaccion is null || transaccion.Monedero is null) return NotFound();

        // Solo se confirma el tipo de movimiento de cada pantalla; si no, se vuelve al formulario.
        if (transaccion.Tipo != tipo)
            return RedirectToAction(accionOrigen);

        var monedero = transaccion.Monedero;
        var esTitular = monedero.Usuario is not null && monedero.Usuario.Id == User.GetUsuarioId();
        if (!User.EsAdministrador() && !esTitular) return Forbid();

        return View(new MovimientoMonederoViewModel
        {
            TransaccionId = transaccion.Id,
            Tipo = transaccion.Tipo,
            Importe = transaccion.Monto?.Valor ?? 0,
            Divisa = transaccion.Monto?.Divisa ?? "EUR",
            Fecha = transaccion.Fecha,
            Concepto = transaccion.Concepto,
            MonederoId = monedero.Id,
            Titular = monedero.Usuario?.NombreUsuario ?? "—",
            SaldoDisponible = monedero.SaldoDisponible?.Valor,
            DivisaSaldo = monedero.SaldoDisponible?.Divisa,
            EsTitular = esTitular
        });
    }

    /// <summary>Últimos movimientos del monedero seleccionado, para la pantalla Monedero.</summary>
    private async Task CargarUltimosMovimientosAsync(OperacionMonederoViewModel model, int cuantos = 5)
    {
        if (model.MonederoId is not int monederoId) return;

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        await unitOfWork.MonederoRepository.ReadAllAsync();
        var transacciones = await unitOfWork.TransaccionRepository.ReadAllAsync();

        model.UltimosMovimientos = transacciones
            .Where(t => t.Monedero?.Id == monederoId)
            .OrderByDescending(t => t.Fecha)
            .Take(cuantos)
            .Select(TransaccionAssembler.ToViewModel)
            .ToList();
    }

    /// <summary>
    /// Límites de retirada (mismos valores por defecto que MonederoUseCase.RetirarSaldoWalletAsync)
    /// y lo ya retirado hoy por el monedero seleccionado. Solo informan: la regla la aplica el caso de uso.
    /// </summary>
    private async Task CargarLimitesRetiradaAsync(OperacionMonederoViewModel model)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var configuracion = (await unitOfWork.ConfiguracionSistemaRepository.ReadAllAsync()).FirstOrDefault();
        model.RetiroMinimo = configuracion?.RetiroMinimo ?? 1d;
        model.RetiroMaximoDiario = configuracion?.RetiroMaximoDiario ?? 1000d;

        if (model.MonederoId is not int monederoId) return;

        await unitOfWork.MonederoRepository.ReadAllAsync();
        var transacciones = await unitOfWork.TransaccionRepository.ReadAllAsync();
        var hoy = DateTime.UtcNow.Date;
        model.RetiradoHoy = transacciones
            .Where(t => t.Tipo == TipoTransaccion.Retiro && t.Monedero?.Id == monederoId && t.Fecha.Date == hoy)
            .Sum(t => t.Monto?.Valor ?? 0);
    }
}
