namespace Skinlink.Web.ViewModels;

// Portada propia del administrador (Home/Index para el rol Administrador).
public sealed class PanelAdminViewModel
{
    public int Usuarios { get; set; }
    public int Suspendidos { get; set; }
    public int SinVerificar { get; set; }
    public int VentasDisponibles { get; set; }
    public int IntercambiosPendientes { get; set; }
    public int ResenasOcultas { get; set; }
    public int CajasActivas { get; set; }
    public List<RegistroAuditoriaItem> UltimaActividad { get; set; } = new();
}

// Registro de auditoría propio (RegistroAuditoria/Registro): solo lectura, no se crea ni se borra a mano.
public sealed class RegistroAuditoriaListadoViewModel
{
    public List<RegistroAuditoriaItem> Registros { get; set; } = new();
    public string? TipoFiltro { get; set; }
    public List<(string Tipo, int Total)> Tipos { get; set; } = new();
    public int Total { get; set; }
}

public sealed class RegistroAuditoriaItem
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Detalle { get; set; } = string.Empty;
    public string Administrador { get; set; } = string.Empty;

    // Las acciones se guardan como "Tipo: detalle" (Reglas/manual/OperacionesAuditadas.cs y los servicios de KYC y moderación).
    public static RegistroAuditoriaItem Desde(ejemplo.Domain.Entities.RegistroAuditoria registro)
    {
        var accion = registro.Accion ?? string.Empty;
        var separador = accion.IndexOf(':');
        return new RegistroAuditoriaItem
        {
            Id = registro.Id,
            Fecha = registro.Fecha,
            Tipo = separador > 0 ? accion[..separador].Trim() : "Otra",
            Detalle = separador > 0 ? accion[(separador + 1)..].Trim() : accion,
            Administrador = registro.Administrador?.NombreUsuario ?? "Administrador"
        };
    }

    public string ClaseEtiqueta => Tipo switch
    {
        "Suspensión" => "text-bg-danger",
        "Verificación" => "text-bg-success",
        "KYC" => "text-bg-warning",
        "Moderación" => "text-bg-info",
        _ => "text-bg-secondary"
    };

    public string Icono => Tipo switch
    {
        "Suspensión" => "bi-person-slash",
        "Verificación" => "bi-person-check",
        "KYC" => "bi-shield-check",
        "Moderación" => "bi-chat-square-text",
        _ => "bi-journal-text"
    };
}
