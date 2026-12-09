using ejemplo.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Skinlink.Web.Assemblers;
using Skinlink.Web.Utils.Security;
using Skinlink.Web.ViewModels;

namespace Skinlink.Web.Controllers;

public partial class VentaController
{
    /// <summary>Pantalla de confirmación a la que redirige ProcesarCompraSkin (POST) cuando la compra se completa.</summary>
    [HttpGet]
    public async Task<IActionResult> CompraRealizada(int id)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        await unitOfWork.UsuarioRepository.ReadAllAsync();      // incluye el monedero de cada usuario
        await unitOfWork.InventarioPrivadoRepository.ReadAllAsync();
        await unitOfWork.ActivoDigitalRepository.ReadAllAsync();
        var ventas = await unitOfWork.VentaRepository.ReadAllAsync();

        var venta = ventas.FirstOrDefault(v => v.Id == id);
        if (venta is null) return NotFound();

        var yo = User.GetUsuarioId();
        var esComprador = venta.Comprador is not null && venta.Comprador.Id == yo;
        if (!User.EsAdministrador() && !esComprador) return Forbid();

        // Solo se confirma una compra ya completada; si no, se vuelve a la pantalla de compra.
        if (venta.EstadoVenta != EstadoVenta.Completada || venta.ActivoDigital is null)
            return RedirectToAction(nameof(ProcesarCompraSkin));

        var saldo = venta.Comprador?.Monedero?.SaldoDisponible;
        return View(new CompraRealizadaViewModel
        {
            VentaId = venta.Id,
            Activo = ActivoDigitalAssembler.ToViewModel(venta.ActivoDigital),
            Precio = venta.PrecioVenta?.Valor ?? 0,
            Divisa = venta.PrecioVenta?.Divisa ?? "EUR",
            VendedorId = venta.Vendedor?.Id,
            Vendedor = venta.Vendedor?.NombreUsuario ?? "—",
            Comprador = venta.Comprador?.NombreUsuario ?? "—",
            SaldoRestante = saldo?.Valor,
            DivisaSaldo = saldo?.Divisa,
            EsComprador = esComprador
        });
    }
}
