using System.Globalization;
using ejemplo.Application.Services;
using ejemplo.Domain.Entities;
using ejemplo.Domain.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Skinlink.Web.Assemblers;
using Skinlink.Web.Utils.Security;
using Skinlink.Web.ViewModels;

namespace Skinlink.Web.Controllers;

public partial class UsuarioController
{
    [HttpGet]
    public IActionResult Perfil()
    {
        var id = User.GetUsuarioId();
        if (id is null) return Challenge();
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> EditarPerfil()
    {
        var id = User.GetUsuarioId();
        if (id is null) return Challenge();

        var entity = await _usuarioService.ReadOIDAsync(id.Value);
        if (entity is null) return NotFound();

        var model = UsuarioAssembler.ToViewModel(entity);
        model.Contrasena = null;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarPerfil(UsuarioViewModel model)
    {
        var id = User.GetUsuarioId();
        if (id is null) return Challenge();

        QuitarCamposDelRegistro();
        if (model.FechaNacimiento.Date > DateTime.Today)
            ModelState.AddModelError(nameof(model.FechaNacimiento), "La fecha de nacimiento no puede ser futura.");

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var service = new UsuarioService(unitOfWork);
        var entity = await service.ReadOIDUsuarioDefaultAsync(id.Value);
        if (entity is null) return NotFound();

        if (!string.Equals(entity.Correo?.Trim(), model.Correo?.Trim(), StringComparison.OrdinalIgnoreCase)
            && await CorreoEnUsoAsync(model.Correo))
        {
            ModelState.AddModelError(nameof(model.Correo), "Ya existe una cuenta con ese correo.");
        }

        if (!ModelState.IsValid)
        {
            model.Id = entity.Id;
            return View(model);
        }

        await unitOfWork.BeginTransactionAsync("MVC.Usuario.EditarPerfil");
        try
        {
            var nuevaContrasena = string.IsNullOrWhiteSpace(model.Contrasena)
                ? entity.Contrasena
                : model.Contrasena;

            await service.ModifyAsync(
                entity.Id,
                model.NombreUsuario.Trim(),
                model.Correo.Trim(),
                nuevaContrasena,
                model.FechaNacimiento,
                entity.Estado,
                entity.Nivel,
                entity.Experiencia,
                entity.FechaUltimoLogin,
                model.TemaModoOscuro,
                model.Idioma,
                entity.Verificado,
                null!,
                null!);

            entity = await service.ReadOIDUsuarioDefaultAsync(entity.Id)
                ?? throw new InvalidOperationException("No se encontró el usuario actualizado.");
            await service.ModifierUsuarioDefaultAsync(entity);
            await unitOfWork.CommitAsync();

            var rolSesion = entity is Administrador ? "Administrador" : "Usuario";
            await HariaWebAuthentication.SignInAsync(HttpContext, rolSesion, entity.Id, entity);
            HttpContext.Session.SetUser(UsuarioAssembler.ToViewModel(entity));

            TempData["Exito"] = "Los datos de tu perfil se han actualizado correctamente.";
            return RedirectToAction(nameof(Details), new { id = entity.Id });
        }
        catch (Exception error)
        {
            await unitOfWork.RollbackAsync();
            if (error is OperationCanceledException) throw;
            _logger.LogError(error, "No se han podido guardar los datos del perfil.");
            ModelState.AddModelError(string.Empty, "No se han podido guardar los cambios.");
            return View(model);
        }
    }

    [HttpGet]
    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> SumarExperiencia(int id)
    {
        var entity = await _usuarioService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        return View(new SumarExperienciaViewModel
        {
            UsuarioId = entity.Id,
            NombreUsuario = entity.NombreUsuario,
            NivelActual = entity.Nivel,
            ExperienciaActual = entity.Experiencia
        });
    }

    [HttpGet]
    public async Task<IActionResult> ReclamarRecompensaDiaria()
    {
        var id = User.GetUsuarioId();
        if (id is null) return Challenge();

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var usuario = await unitOfWork.UsuarioRepository.ReadAsync(id.Value);
        if (usuario is null) return NotFound();

        // Solo se ofrecen las cajas activas y gratuitas, que son las que admite la recompensa diaria.
        var cajas = (await unitOfWork.CajaMisteriosaRepository.ReadAllAsync())
            .Where(caja => caja.Activa && (caja.PrecioApertura is null || caja.PrecioApertura.Valor <= 0))
            .OrderBy(caja => caja.Nombre)
            .Select(caja => new SelectListItem(caja.Nombre, caja.Id.ToString(CultureInfo.InvariantCulture)))
            .ToList();

        return View(new ReclamarRecompensaViewModel
        {
            UsuarioId = usuario.Id,
            NombreUsuario = usuario.NombreUsuario,
            YaReclamadoHoy = YaReclamoHoy(usuario),
            Cajas = cajas,
            CajaId = cajas.Count == 1 ? int.Parse(cajas[0].Value, CultureInfo.InvariantCulture) : null
        });
    }

    private async Task<UsuarioPerfilViewModel> ConstruirPerfilAsync(Usuario entity)
    {
        var perfil = ConstruirPerfil(entity);
        if (entity.Inventario is null) return perfil;

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var activos = (await unitOfWork.ActivoDigitalRepository.ReadAllAsync())
            .Where(activo => activo.Inventario?.Id == entity.Inventario.Id)
            .OrderByDescending(activo => activo.PrecioEstimado?.Valor ?? 0)
            .ToList();
        perfil.Activos = activos.Select(ActivoDigitalAssembler.ToViewModel).ToList();
        perfil.ValorInventario = activos.Sum(activo => activo.PrecioEstimado?.Valor ?? 0);
        return perfil;
    }

    private UsuarioPerfilViewModel ConstruirPerfil(Usuario entity) => new()
    {
        Usuario = UsuarioAssembler.ToViewModel(entity),
        // Herencia: un Administrador también es un Usuario y se muestra con sus datos propios.
        EsAdministrador = entity is Administrador,
        CodigoAuditor = (entity as Administrador)?.CodigoAuditor,
        SaldoDisponible = entity.Monedero?.SaldoDisponible?.Valor ?? 0,
        SaldoPendiente = entity.Monedero?.SaldoPendiente?.Valor ?? 0,
        Divisa = entity.Monedero?.SaldoDisponible?.Divisa ?? string.Empty,
        InventarioPublico = entity.Inventario?.EsPublico ?? false,
        EsMiPerfil = User.GetUsuarioId() == entity.Id,
        YaReclamadoHoy = YaReclamoHoy(entity)
    };

    // Misma regla que UsuarioUseCase.ReclamarRecompensaDiariaAsync (fecha UTC).
    private static bool YaReclamoHoy(Usuario usuario) =>
        usuario.FechaUltimaRecompensa.HasValue && usuario.FechaUltimaRecompensa.Value.Date == DateTime.UtcNow.Date;

    // Campos que en Alta/Registro no vienen del formulario: los rellena el servidor.
    private void QuitarCamposGestionadosPorServidor()
    {
        ModelState.Remove(nameof(UsuarioViewModel.FechaUltimaRecompensa));
        ModelState.Remove(nameof(UsuarioViewModel.MonederoId));
        ModelState.Remove(nameof(UsuarioViewModel.InventarioId));
    }

    private void QuitarCamposDelRegistro()
    {
        QuitarCamposGestionadosPorServidor();
        ModelState.Remove(nameof(UsuarioViewModel.Estado));
        ModelState.Remove(nameof(UsuarioViewModel.Nivel));
        ModelState.Remove(nameof(UsuarioViewModel.Experiencia));
        ModelState.Remove(nameof(UsuarioViewModel.Verificado));
        ModelState.Remove(nameof(UsuarioViewModel.FechaUltimoLogin));
    }

    private async Task<bool> CorreoEnUsoAsync(string? correo)
    {
        if (string.IsNullOrWhiteSpace(correo)) return false;
        var usuarios = await _usuarioService.ReadAllAsync();
        return usuarios.Any(usuario => string.Equals(usuario.Correo?.Trim(), correo.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}

public static class CuentaNueva
{
    public const string Divisa = "EUR";

    public static Monedero Monedero() => new()
    {
        SaldoDisponible = new Moneda { Valor = 0, Divisa = Divisa },
        SaldoPendiente = new Moneda { Valor = 0, Divisa = Divisa }
    };

    public static InventarioPrivado Inventario() => new()
    {
        ValorEstimadoTotal = new Moneda { Valor = 0, Divisa = Divisa },
        EsPublico = false
    };
}