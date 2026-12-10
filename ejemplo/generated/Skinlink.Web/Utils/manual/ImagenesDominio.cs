using System.Globalization;
using System.Text;
using ejemplo.Domain.Enums;
using Microsoft.AspNetCore.Hosting;

namespace Skinlink.Web.Utils;

/// <summary>
/// Rutas de imágenes de skins y cajas. Devuelve siempre una ruta relativa a wwwroot
/// (se usa con Url.Content("~/" + ruta")), con una imagen de reserva si no hay ninguna.
/// </summary>
public static class ImagenesDominio
{
    /// <summary>
    /// Imagen de una skin: la propia del activo (subida o sembrada) o, si no tiene,
    /// la de reserva según su rareza (img/skins/placeholder-{rareza}.jpg).
    /// </summary>
    public static string Skin(string? imagen, Rareza rareza) =>
        string.IsNullOrWhiteSpace(imagen)
            ? $"img/skins/placeholder-{rareza.ToString().ToLowerInvariant()}.jpg"
            : imagen.TrimStart('/');

    /// <summary>
    /// Imagen de una caja. El modelo no guarda imagen para las cajas: se busca img/cajas/{nombre-en-slug}.jpg
    /// y, si no existe, img/cajas/placeholder.jpg.
    /// </summary>
    public static string Caja(IWebHostEnvironment entorno, string? nombre)
    {
        var ruta = $"img/cajas/{Slug(nombre)}.jpg";
        return entorno.WebRootFileProvider.GetFileInfo(ruta).Exists ? ruta : "img/cajas/placeholder.jpg";
    }

    /// <summary>
    /// "AK-47 | Emperatriz" -> "ak-47-emperatriz". Debe coincidir con RutaImagenSkin de InitializeDB/SeedData.cs.
    /// </summary>
    public static string Slug(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
        var sb = new StringBuilder();
        var separador = false;
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsAsciiLetterOrDigit(c))
            {
                sb.Append(char.ToLowerInvariant(c));
                separador = false;
            }
            else if (!separador && sb.Length > 0)
            {
                sb.Append('-');
                separador = true;
            }
        }
        return sb.ToString().Trim('-');
    }
}
