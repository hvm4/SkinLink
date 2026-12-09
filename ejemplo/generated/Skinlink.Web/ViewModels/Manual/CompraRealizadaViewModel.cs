namespace Skinlink.Web.ViewModels;

/// <summary>Datos de la pantalla de confirmación "Compra realizada".</summary>
public sealed class CompraRealizadaViewModel
{
    public int VentaId { get; set; }

    public ActivoDigitalViewModel Activo { get; set; } = new();

    public double Precio { get; set; }
    public string Divisa { get; set; } = "EUR";

    public int? VendedorId { get; set; }
    public string Vendedor { get; set; } = string.Empty;
    public string Comprador { get; set; } = string.Empty;

    /// <summary>Saldo disponible del comprador tras la compra (null si no se pudo cargar el monedero).</summary>
    public double? SaldoRestante { get; set; }
    public string? DivisaSaldo { get; set; }

    /// <summary>Solo el comprador puede valorar al vendedor desde esta pantalla.</summary>
    public bool EsComprador { get; set; }
}
