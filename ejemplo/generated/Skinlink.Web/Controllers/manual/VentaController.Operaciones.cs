using ejemplo.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Skinlink.Web.Utils;
using Skinlink.Web.Utils.Security;
using Skinlink.Web.ViewModels;

namespace Skinlink.Web.Controllers;

public partial class VentaController
{
    [HttpGet]
    public async Task<IActionResult> PublicarVenta(int? p_oid)
    {
        var model = await CompraventaWebHelper.CargarVentasAsync(
            _formUnitOfWorkFactory, User, ModoVentas.Gestionar,
            v => v.EstadoVenta is not (EstadoVenta.Completada or EstadoVenta.Cancelada)
                 && v.ActivoDigital is not null && !v.ActivoDigital.EnVenta,
            p_oid);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> EditarPrecio(int? p_oid, string? returnUrl = null)
    {
        var model = await CompraventaWebHelper.CargarVentasAsync(
            _formUnitOfWorkFactory, User, ModoVentas.Gestionar,
            v => v.EstadoVenta == EstadoVenta.Disponible, p_oid);
        model.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> CancelarVenta(int? p_oid, string? returnUrl = null)
    {
        var model = await CompraventaWebHelper.CargarVentasAsync(
            _formUnitOfWorkFactory, User, ModoVentas.Gestionar,
            v => v.EstadoVenta is EstadoVenta.Disponible or EstadoVenta.EnProceso, p_oid);
        model.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ProcesarCompraSkin(int? p_oid)
    {
        var model = await CompraventaWebHelper.CargarVentasAsync(
            _formUnitOfWorkFactory, User, ModoVentas.Comprar,
            v => v.EstadoVenta == EstadoVenta.Disponible && v.ActivoDigital is not null && v.ActivoDigital.EnVenta,
            p_oid);

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var usuarios = await unitOfWork.UsuarioRepository.ReadAllAsync();
        await unitOfWork.InventarioPrivadoRepository.ReadAllAsync();
        await unitOfWork.ActivoDigitalRepository.ReadAllAsync();
        var todasVentas = await unitOfWork.VentaRepository.ReadAllAsync();

        var ventaObjetivoId = p_oid ?? model.VentaId ?? model.Ventas.FirstOrDefault()?.VentaId;
        var venta = ventaObjetivoId is int vid
            ? todasVentas.FirstOrDefault(v => v.Id == vid
                && v.EstadoVenta == EstadoVenta.Disponible
                && v.ActivoDigital is not null)
            : null;

        var yoId = User.GetUsuarioId();
        var comprador = yoId is int uid ? usuarios.FirstOrDefault(u => u.Id == uid) : null;
        if (comprador is not null)
        {
            model.CompradorId = comprador.Id;
            model.CompradorNombre = comprador.NombreUsuario;
            ViewBag.SaldoDisponible = comprador.Monedero?.SaldoDisponible?.Valor;
            ViewBag.DivisaSaldo = comprador.Monedero?.SaldoDisponible?.Divisa ?? "EUR";
        }

        if (venta?.ActivoDigital is not null)
        {
            var activo = venta.ActivoDigital;
            model.VentaId = venta.Id;

            ViewBag.ActivoId = activo.Id;
            ViewBag.ActivoNombre = activo.Nombre;
            ViewBag.ActivoColeccion = activo.Coleccion;
            ViewBag.ActivoImagen = ImagenesDominio.Skin(activo.Imagen, activo.Atributos?.Rareza ?? Rareza.Comun);
            ViewBag.ActivoRareza = activo.Atributos is not null ? TextosDominio.Rareza(activo.Atributos.Rareza) : null;
            ViewBag.ActivoCondicion = activo.Atributos is not null ? TextosDominio.Condicion(activo.Atributos.Condicion) : null;
            ViewBag.ActivoFloat = activo.Atributos?.FloatVal;
            ViewBag.ActivoPatron = activo.Atributos?.Patron;
            ViewBag.VendedorNombre = venta.Vendedor?.NombreUsuario ?? "SkinLink Market";
            ViewBag.EsVentaPropia = yoId is not null && venta.Vendedor?.Id == yoId;
            ViewBag.PrecioVenta = venta.PrecioVenta?.Valor ?? 0;
            ViewBag.DivisaVenta = string.IsNullOrWhiteSpace(venta.PrecioVenta?.Divisa) ? "EUR" : venta.PrecioVenta.Divisa;
        }
        else
        {
            model.VentaId = null;
        }

        return View(model);
    }
}