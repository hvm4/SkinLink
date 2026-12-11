using System.ComponentModel.DataAnnotations;
using ejemplo.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Skinlink.Web.ViewModels;

public sealed class UsuarioPerfilViewModel
{
    public UsuarioViewModel Usuario { get; set; } = new();
    public bool EsAdministrador { get; set; }
    public string? CodigoAuditor { get; set; }
    public double SaldoDisponible { get; set; }
    public double SaldoPendiente { get; set; }
    public string Divisa { get; set; } = string.Empty;
    public bool InventarioPublico { get; set; }
    public bool EsMiPerfil { get; set; }
    public bool YaReclamadoHoy { get; set; }

    // Activos del inventario, de más a menos valiosos (la vista enseña los primeros).
    public List<ActivoDigitalViewModel> Activos { get; set; } = new();
    public double ValorInventario { get; set; }

    // Regla de UsuarioService.SumarExperienciaAsync: nivel = experiencia / 100 + 1.
    public const int ExperienciaPorNivel = 100;
    public int ExperienciaSiguienteNivel => Usuario.Nivel * ExperienciaPorNivel;
    public int PorcentajeNivel =>
        Math.Clamp((Usuario.Experiencia - (Usuario.Nivel - 1) * ExperienciaPorNivel) * 100 / ExperienciaPorNivel, 0, 100);
}

public sealed class UsuarioFiltroEstadoViewModel
{
    [Display(Name = "Estado de la cuenta")]
    public EstadoCuenta Estado { get; set; } = EstadoCuenta.Activo;
    public bool Buscado { get; set; }
    public List<UsuarioViewModel> Resultados { get; set; } = new();
    public HashSet<int> AdministradorIds { get; set; } = new();
}

public sealed class SumarExperienciaViewModel
{
    public int UsuarioId { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public int NivelActual { get; set; }
    public int ExperienciaActual { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Los puntos deben ser positivos.")]
    [Display(Name = "Puntos de experiencia")]
    public int Puntos { get; set; } = 50;
}

public sealed class ReclamarRecompensaViewModel
{
    public int UsuarioId { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public bool YaReclamadoHoy { get; set; }

    [Display(Name = "Caja gratuita")]
    public int? CajaId { get; set; }
    public List<SelectListItem> Cajas { get; set; } = new();
}

public sealed class ActualizarEstadoKYCViewModel
{
    [Display(Name = "Usuario")]
    public int? UsuarioId { get; set; }

    [Display(Name = "Nuevo estado")]
    public EstadoCuenta NuevoEstado { get; set; } = EstadoCuenta.Suspendido;

    public List<SelectListItem> Usuarios { get; set; } = new();
}
