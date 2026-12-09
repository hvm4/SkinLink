using Microsoft.AspNetCore.Mvc.Rendering;

namespace Skinlink.Web.ViewModels;

public sealed class OperacionMonederoViewModel
{
    public List<SelectListItem> Monederos { get; set; } = new();
    public int? MonederoId { get; set; }

    public bool MonederoFijo { get; set; }

    public string Divisa { get; set; } = "EUR";

    /// <summary>Saldo del monedero seleccionado (null si no hay ninguno seleccionado).</summary>
    public double? SaldoDisponible { get; set; }
    public double? SaldoPendiente { get; set; }
    public string? Propietario { get; set; }

    /// <summary>El titular tiene la identidad verificada (necesario para retirar).</summary>
    public bool IdentidadVerificada { get; set; } = true;

    /// <summary>Últimos movimientos del monedero seleccionado (pantalla Monedero).</summary>
    public List<TransaccionViewModel> UltimosMovimientos { get; set; } = new();

    /// <summary>Límites de retirada de la configuración del sistema (pantalla Retirar saldo).</summary>
    public double? RetiroMinimo { get; set; }
    public double? RetiroMaximoDiario { get; set; }
    public double RetiradoHoy { get; set; }
}

public sealed class VentaOperacionItem
{
    public int VentaId { get; set; }
    public int ActivoId { get; set; }
    public string Texto { get; set; } = string.Empty;
    public double Precio { get; set; }
    public string Divisa { get; set; } = "EUR";
}

public sealed class OperacionVentaViewModel
{
    public List<VentaOperacionItem> Ventas { get; set; } = new();
    public int? VentaId { get; set; }

    /// <summary>Página desde la que se llegó (p. ej. mis activos en venta); se vuelve a ella al terminar.</summary>
    public string? ReturnUrl { get; set; }

    public bool EsAdministrador { get; set; }

    public int? CompradorId { get; set; }
    public string CompradorNombre { get; set; } = string.Empty;

    public List<SelectListItem> Compradores { get; set; } = new();
}
