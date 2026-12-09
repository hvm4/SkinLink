using ejemplo.Domain.Enums;

namespace Skinlink.Web.ViewModels;

/// <summary>Datos de las pantallas de confirmación "Depósito realizado" y "Retirada solicitada".</summary>
public sealed class MovimientoMonederoViewModel
{
    public int TransaccionId { get; set; }
    public TipoTransaccion Tipo { get; set; }

    public double Importe { get; set; }
    public string Divisa { get; set; } = "EUR";

    public DateTime Fecha { get; set; }
    public string Concepto { get; set; } = string.Empty;

    public int MonederoId { get; set; }
    public string Titular { get; set; } = string.Empty;

    /// <summary>Saldo disponible tras el movimiento (null si no se pudo cargar).</summary>
    public double? SaldoDisponible { get; set; }
    public string? DivisaSaldo { get; set; }

    /// <summary>false cuando lo consulta un administrador sobre el monedero de otro usuario.</summary>
    public bool EsTitular { get; set; }
}

/// <summary>Textos de las transacciones del monedero.</summary>
public static class TextosMonedero
{
    public static string Tipo(TipoTransaccion tipo) => tipo switch
    {
        TipoTransaccion.Deposito => "Depósito",
        TipoTransaccion.Retiro => "Retirada",
        TipoTransaccion.CobroVenta => "Cobro de venta",
        TipoTransaccion.PagoVenta => "Pago de compra",
        TipoTransaccion.CosteCaja => "Apertura de caja",
        _ => tipo.ToString()
    };

    /// <summary>Depósitos y cobros suman saldo; el resto lo resta.</summary>
    public static bool EsEntrada(TipoTransaccion tipo) =>
        tipo is TipoTransaccion.Deposito or TipoTransaccion.CobroVenta;

    public static string ClaseImporte(TipoTransaccion tipo) => EsEntrada(tipo) ? "text-success" : "text-body-emphasis";

    /// <summary>Importe con signo: +12,00 € / −12,00 €.</summary>
    public static string ImporteConSigno(TipoTransaccion tipo, double valor, string? divisa) =>
        (EsEntrada(tipo) ? "+" : "−") + TextosDominio.Precio(valor, divisa);
}
