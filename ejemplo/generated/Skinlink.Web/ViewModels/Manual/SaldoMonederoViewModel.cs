namespace Skinlink.Web.ViewModels;

/// <summary>Datos del saldo que se muestra en la barra superior.</summary>
public sealed class SaldoMonederoViewModel
{
    public int MonederoId { get; set; }
    public double SaldoDisponible { get; set; }
    public string Divisa { get; set; } = "EUR";
}
