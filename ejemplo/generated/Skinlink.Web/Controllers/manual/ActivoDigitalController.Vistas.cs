using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ejemplo.Domain.Entities;
using Skinlink.Web.Assemblers;
using Skinlink.Web.Utils.Security;
using Skinlink.Web.ViewModels;

namespace Skinlink.Web.Controllers;

public partial class ActivoDigitalController
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Buscar(string? p_nombre = null)
    {
        var model = NuevaBusqueda();
        var todos = await _activoDigitalService.ReadAllAsync();

        if (!string.IsNullOrWhiteSpace(p_nombre))
        {
            var termino = p_nombre.Trim();
            model.Nombre = termino;
            var filtrados = todos.Where(a =>
                !string.IsNullOrWhiteSpace(a.Nombre) &&
                a.Nombre.Contains(termino, StringComparison.OrdinalIgnoreCase));
            return await MostrarBusquedaAsync(model, $"Nombre: «{termino}»", filtrados);
        }

        return await MostrarBusquedaAsync(model, "Todos los activos", todos);
    }

    [HttpGet]
    public async Task<IActionResult> Operaciones(int id) =>
        await MostrarOperacionesAsync(id, autentico: null, reporte: null);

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

        // Para cada resultado: si es mío (operaciones y vender) y si ya está en mis favoritos.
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
            model.Favoritos = favoritos.Where(f => f.Usuario?.Id == yo && f.ActivoDigital is not null).Select(f => f.ActivoDigital.Id).ToHashSet();
        }
        return View("Buscar", model);
    }

    private async Task<(ActivoDigital? activo, int? propietarioId, string? propietario)> CargarActivoConDuenoAsync(int id)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        await unitOfWork.InventarioPrivadoRepository.ReadAllAsync(); // incluye Usuario de cada inventario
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
}