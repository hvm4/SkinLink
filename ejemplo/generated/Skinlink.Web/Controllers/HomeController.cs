using System.Diagnostics;
using ejemplo.Application.Abstractions;
using ejemplo.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Skinlink.Web.Assemblers;
using Skinlink.Web.Utils;
using Skinlink.Web.Utils.Security;
using Skinlink.Web.ViewModels;

namespace Skinlink.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public HomeController(IUnitOfWorkFactory unitOfWorkFactory)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    public async Task<IActionResult> Index()
    {
        if (User.EsAdministrador())
        {
            return View();
        }

        await using var uow = _unitOfWorkFactory.Create();
        var todasLasVentas = await uow.VentaRepository.ReadAllAsync();
        var resenas = await uow.ResenaVendedorRepository.ReadAllAsync();

        // Recomendaciones según las valoraciones: nota media de las reseñas visibles de cada vendedor
        // (las ocultadas por moderación no cuentan).
        var valoraciones = resenas
            .Where(r => !r.Oculta && r.Vendedor is not null)
            .GroupBy(r => r.Vendedor.Id)
            .ToDictionary(g => g.Key, g => (Media: g.Average(r => r.Puntuacion), Total: g.Count()));

        // Ventas disponibles de otros usuarios, primero las de los vendedores mejor valorados
        // (a igual nota, el que tiene más reseñas); los vendedores sin reseñas quedan al final.
        var yo = User.GetUsuarioId();
        var ventasRecomendadas = todasLasVentas
            .Where(v => v.EstadoVenta == EstadoVenta.Disponible && v.ActivoDigital is not null && v.Vendedor is not null)
            .Where(v => yo is null || v.Vendedor.Id != yo)
            .OrderByDescending(v => valoraciones.TryGetValue(v.Vendedor.Id, out var val) ? val.Media : 0)
            .ThenByDescending(v => valoraciones.TryGetValue(v.Vendedor.Id, out var val) ? val.Total : 0)
            .ThenByDescending(v => v.FechaPublicacion)
            .Take(3)
            .ToList();

        ViewData["ValoracionVendedores"] = valoraciones;

        ViewData["ImagenesActivos"] = ventasRecomendadas.ToDictionary(
            v => v.Id,
            v => ImagenesDominio.Skin(
                v.ActivoDigital!.Imagen,
                v.ActivoDigital.Atributos?.Rareza ?? Rareza.Comun));

        var modelo = ventasRecomendadas
            .Select(VentaAssembler.ToViewModel)
            .ToList();

        // La tarjeta de la recompensa diaria se oculta hasta mañana si ya se ha reclamado hoy.
        ViewData["RecompensaReclamadaHoy"] = await RecompensaDiaria.ReclamadaHoyAsync(_unitOfWorkFactory, User);

        return View("Inicio", modelo);
    }

    public IActionResult Privacy() => View();

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult ErrorStatus(int code)
    {
        Response.StatusCode = code;

        if (code == StatusCodes.Status404NotFound)
        {
            var feature = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
            ViewData["RutaSolicitada"] = feature?.OriginalPath;
            return View("NotFound");
        }

        return View("Error", new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}