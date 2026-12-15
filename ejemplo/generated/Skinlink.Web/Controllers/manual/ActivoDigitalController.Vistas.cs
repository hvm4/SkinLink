using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ejemplo.Application.Services;
using ejemplo.Domain.Entities;
using ejemplo.Domain.Enums;
using Skinlink.Web.Assemblers;
using Skinlink.Web.Utils.Security;
using Skinlink.Web.ViewModels;

namespace Skinlink.Web.Controllers;

public partial class ActivoDigitalController
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Buscar(string? p_nombre = null, bool p_soloEnVenta = false)
    {
        var model = NuevaBusqueda();
        var todos = await _activoDigitalService.ReadAllAsync();
        IEnumerable<ActivoDigital> filtrados = todos;

        var partesFiltro = new List<string>();

        if (!string.IsNullOrWhiteSpace(p_nombre))
        {
            var termino = p_nombre.Trim();
            model.Nombre = termino;
            filtrados = filtrados.Where(a =>
                !string.IsNullOrWhiteSpace(a.Nombre) &&
                a.Nombre.Contains(termino, StringComparison.OrdinalIgnoreCase));
            partesFiltro.Add($"Nombre: «{termino}»");
        }

        if (p_soloEnVenta)
        {
            filtrados = filtrados.Where(a => a.EnVenta);
            partesFiltro.Add("En venta en el mercado");
        }

        ViewBag.SoloEnVenta = p_soloEnVenta;

        var etiquetaFiltro = partesFiltro.Count > 0
            ? string.Join(" · ", partesFiltro)
            : "Todos los activos";

        return await MostrarBusquedaAsync(model, etiquetaFiltro, filtrados);
    }

    [HttpGet]
    public async Task<IActionResult> Operaciones(int id) =>
        await MostrarOperacionesAsync(id, autentico: null, reporte: null);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AlternarFavorito(int id)
    {
        if (User.GetUsuarioId() is not int uid) return Challenge();

        try
        {
            await using var unitOfWork = _formUnitOfWorkFactory.Create();
            var favoritos = await unitOfWork.FavoritoRepository.ReadAllAsync();
            var existente = favoritos.FirstOrDefault(f => f.Usuario?.Id == uid && f.ActivoDigital?.Id == id);
            var favoritoService = new FavoritoService(unitOfWork);

            await unitOfWork.BeginTransactionAsync("MVC.ActivoDigital.AlternarFavorito");
            if (existente is not null)
            {
                await favoritoService.DestroyAsync(existente.Id);
                TempData["Exito"] = "Activo eliminado de tus favoritos.";
            }
            else
            {
                var nuevo = await favoritoService.NewAsync(DateTime.UtcNow, uid, id);
                await favoritoService.ApplyFavoritoRelationsAsync(nuevo, p_usuario_id: uid, p_activoDigital_id: id);
                await favoritoService.ModifierFavoritoDefaultAsync(nuevo);
                TempData["Exito"] = "Activo guardado en tus favoritos.";
            }
            await unitOfWork.CommitAsync();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            TempData["Error"] = this.MensajeDeError(ex);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private bool EsAdministrador() => User.EsAdministrador();
    private int? UsuarioActualId() => User.GetUsuarioId();

    private ActivoBusquedaViewModel NuevaBusqueda() => new()
    {
        EsAdministrador = User.EsAdministrador(),
        Autenticado = User.Identity?.IsAuthenticated == true,
        UsuarioId = User.GetUsuarioId()
    };

    private async Task<IActionResult> MostrarBusquedaAsync(ActivoBusquedaViewModel model, string filtro, IEnumerable<ActivoDigital> resultados)
    {
        var todosActivos = await _activoDigitalService.ReadAllAsync();
        model.ColeccionesDisponibles = todosActivos
            .Select(a => a.Coleccion?.Trim())
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
            .ToList()!;

        model.FiltroAplicado = filtro;
        model.Resultados = resultados
            .OrderBy(a => a.Nombre)
            .Select(ActivoDigitalAssembler.ToViewModel)
            .ToList();

        if (UsuarioActualId() is int yo)
        {
            await using var unitOfWork = _formUnitOfWorkFactory.Create();
            await unitOfWork.UsuarioRepository.ReadAllAsync();
            await unitOfWork.InventarioPrivadoRepository.ReadAllAsync();
            var activos = await unitOfWork.ActivoDigitalRepository.ReadAllAsync();
            var favoritos = await unitOfWork.FavoritoRepository.ReadAllAsync();
            model.Propios = activos.Where(a => a.Inventario?.Usuario?.Id == yo).Select(a => a.Id).ToHashSet();
            model.VentasPropias = activos
                .Where(a => a.Inventario?.Usuario?.Id == yo && a.EnVenta && a.Venta is not null)
                .ToDictionary(a => a.Id, a => a.Venta!.Id);
            model.Favoritos = favoritos.Where(f => f.Usuario?.Id == yo && f.ActivoDigital is not null).Select(f => f.ActivoDigital!.Id).ToHashSet();
        }
        return View("Buscar", model);
    }

    private async Task<(ActivoDigital? activo, int? propietarioId, string? propietario)> CargarActivoConDuenoAsync(int id)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        await unitOfWork.InventarioPrivadoRepository.ReadAllAsync();
        var activo = await unitOfWork.ActivoDigitalRepository.ReadAsync(id);
        var usuario = activo?.Inventario?.Usuario;
        return (activo, usuario?.Id, usuario?.NombreUsuario);
    }

    private async Task<bool> PuedeGestionarActivoAsync(int id)
    {
        if (User.EsAdministrador()) return true;
        var (_, propietarioId, _) = await CargarActivoConDuenoAsync(id);
        return propietarioId is not null && propietarioId == User.GetUsuarioId();
    }

    private async Task<IActionResult> MostrarOperacionesAsync(int id, bool? autentico, string? reporte)
    {
        var (activo, propietarioId, propietario) = await CargarActivoConDuenoAsync(id);
        if (activo is null) return NotFound();

        var esAdmin = User.EsAdministrador();
        var esPropietario = propietarioId is not null && propietarioId == User.GetUsuarioId();
        if (!esAdmin && !esPropietario) return Forbid();

        return View("Operaciones", new ActivoOperacionesViewModel
        {
            Activo = ActivoDigitalAssembler.ToViewModel(activo),
            Propietario = propietario,
            EsPropietario = esPropietario,
            EsAdministrador = esAdmin,
            NuevoPrecioValor = activo.PrecioEstimado?.Valor ?? 0,
            NuevoPrecioDivisa = activo.PrecioEstimado?.Divisa ?? "EUR",
            Autentico = autentico,
            Reporte = reporte
        });
    }

    private async Task<IActionResult> EjecutarYVolverAsync(int id, Func<Task> operacion, string mensajeExito)
    {
        try
        {
            await operacion();
            TempData["Exito"] = mensajeExito;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            TempData["Error"] = this.MensajeDeError(ex);
        }
        return RedirectToAction(nameof(Operaciones), new { id });
    }

    private async Task<IActionResult> MostrarDetalleActivoAsync(int id)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        await unitOfWork.UsuarioRepository.ReadAllAsync();
        await unitOfWork.InventarioPrivadoRepository.ReadAllAsync();
        var todosActivos = await unitOfWork.ActivoDigitalRepository.ReadAllAsync();
        var todasVentas = await unitOfWork.VentaRepository.ReadAllAsync();
        var todasResenas = await unitOfWork.ResenaVendedorRepository.ReadAllAsync();

        var activo = todosActivos.FirstOrDefault(a => a.Id == id);
        if (activo is null) return NotFound();

        var modelo = ActivoDigitalAssembler.ToViewModel(activo);
        var propietario = activo.Inventario?.Usuario;
        var ventaActiva = activo.EnVenta
            ? todasVentas.FirstOrDefault(v => v.ActivoDigital?.Id == id && v.EstadoVenta == EstadoVenta.Disponible)
            : null;

        // Datos del vendedor / propietario
        ViewBag.VendedorId = propietario?.Id;
        ViewBag.VendedorNombre = propietario?.NombreUsuario ?? "SkinLink Market";
        ViewBag.VendedorVerificado = propietario?.Verificado ?? false;

        var resenasVendedor = propietario is null
            ? new List<ResenaVendedor>()
            : todasResenas.Where(r => r.Vendedor?.Id == propietario.Id && !r.Oculta).ToList();

        ViewBag.VendedorTotalResenas = resenasVendedor.Count;
        ViewBag.VendedorValoracion = resenasVendedor.Count > 0
            ? resenasVendedor.Average(r => r.Puntuacion)
            : 0.0;
        ViewBag.VendedorTotalVentas = propietario is null
            ? 0
            : todasVentas.Count(v => v.Vendedor?.Id == propietario.Id && v.EstadoVenta == EstadoVenta.Completada);

        // Precio activo y comparativa con mercado
        double precioVenta = ventaActiva?.PrecioVenta?.Valor ?? modelo.PrecioEstimadoValor;
        string divisa = ventaActiva?.PrecioVenta?.Divisa ?? (string.IsNullOrWhiteSpace(modelo.PrecioEstimadoDivisa) ? "EUR" : modelo.PrecioEstimadoDivisa);
        ViewBag.PrecioMostrar = precioVenta;
        ViewBag.DivisaMostrar = divisa;
        ViewBag.VentaActivaId = ventaActiva?.Id;

        double diffPorcentaje = 0.0;
        if (modelo.PrecioEstimadoValor > 0 && Math.Abs(precioVenta - modelo.PrecioEstimadoValor) > 0.001)
        {
            diffPorcentaje = Math.Round(((precioVenta - modelo.PrecioEstimadoValor) / modelo.PrecioEstimadoValor) * 100.0, 1);
        }
        ViewBag.DiferenciaMercado = diffPorcentaje;

        // Historial de precios (ventas reales de esta skin o referencia de catálogo)
        var ventasMismaSkin = todasVentas
            .Where(v => v.ActivoDigital?.Nombre == activo.Nombre && v.PrecioVenta is not null && v.PrecioVenta.Valor > 0)
            .OrderByDescending(v => v.FechaPublicacion)
            .ToList();

        if (ventasMismaSkin.Count > 0)
        {
            ViewBag.HistorialMin = ventasMismaSkin.Min(v => v.PrecioVenta.Valor);
            ViewBag.HistorialMedio = Math.Round(ventasMismaSkin.Average(v => v.PrecioVenta.Valor), 2);
            ViewBag.HistorialUltima = ventasMismaSkin.First().PrecioVenta.Valor;
            ViewBag.HistorialVolumen = ventasMismaSkin.Count;
        }
        else
        {
            double baseRef = modelo.PrecioEstimadoValor > 0 ? modelo.PrecioEstimadoValor : precioVenta;
            ViewBag.HistorialMin = Math.Round(baseRef * 0.91, 2);
            ViewBag.HistorialMedio = Math.Round(baseRef * 1.05, 2);
            ViewBag.HistorialUltima = Math.Round(baseRef * 0.95, 2);
            ViewBag.HistorialVolumen = todosActivos.Count(a => a.Nombre == activo.Nombre);
        }

        // Estado respecto al usuario actual
        var yo = User.GetUsuarioId();
        ViewBag.EsPropio = yo is not null && propietario?.Id == yo;
        if (yo is int uid)
        {
            var favoritos = await unitOfWork.FavoritoRepository.ReadAllAsync();
            ViewBag.EsFavorito = favoritos.Any(f => f.Usuario?.Id == uid && f.ActivoDigital?.Id == id);
        }
        else
        {
            ViewBag.EsFavorito = false;
        }

        return View("Details", modelo);
    }
}