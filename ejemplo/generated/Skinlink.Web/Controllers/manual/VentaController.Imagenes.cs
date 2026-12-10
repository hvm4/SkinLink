using ejemplo.Domain.Entities;
using ejemplo.Domain.Enums;
using Skinlink.Web.Utils;

namespace Skinlink.Web.Controllers;

public partial class VentaController
{
    /// <summary>
    /// Imagen del activo de cada venta (id de venta -> ruta relativa a wwwroot) para el listado del marketplace.
    /// Hay que llamarlo con las ventas cuyo ActivoDigital ya está cargado en el mismo contexto.
    /// </summary>
    private static Dictionary<int, string> ImagenesDeActivos(IEnumerable<Venta> ventas) =>
        ventas.Where(v => v.ActivoDigital is not null)
              .ToDictionary(v => v.Id,
                            v => ImagenesDominio.Skin(v.ActivoDigital!.Imagen, v.ActivoDigital.Atributos?.Rareza ?? Rareza.Comun));
}
