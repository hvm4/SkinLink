using Microsoft.AspNetCore.Mvc;
using Skinlink.Web.Assemblers;
using Skinlink.Web.Utils.Security;

namespace Skinlink.Web.Controllers;

// Subida de la foto de perfil. Está en su propio fichero porque UsuarioController.Manual.cs lo gestiona HARIA Web.
public partial class UsuarioController
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarFotoPerfil(IFormFile? archivo)
    {
        var usuarioId = User.GetUsuarioId();
        if (usuarioId is not int id) return Forbid();

        if (archivo is null || archivo.Length == 0)
        {
            TempData["Error"] = "Selecciona una imagen válida.";
            return RedirectToAction(nameof(Perfil));
        }

        const long maxBytes = 5 * 1024 * 1024;
        if (archivo.Length > maxBytes)
        {
            TempData["Error"] = "La imagen no puede superar los 5 MB.";
            return RedirectToAction(nameof(Perfil));
        }

        var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        var extensionesPermitidas = new[] { ".png", ".jpg", ".jpeg" };
        var tiposPermitidos = new[] { "image/png", "image/jpeg" };

        if (!extensionesPermitidas.Contains(extension) || !tiposPermitidos.Contains(archivo.ContentType.ToLowerInvariant()))
        {
            TempData["Error"] = "Solo se permiten imágenes PNG o JPG.";
            return RedirectToAction(nameof(Perfil));
        }

        try
        {
            var env = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
            var carpetaRelativa = Path.Combine("uploads", "perfiles");
            var carpetaFisica = Path.Combine(env.WebRootPath, carpetaRelativa);
            Directory.CreateDirectory(carpetaFisica);

            var nombreArchivo = $"{id}_{Guid.NewGuid():N}{extension}";
            var rutaFisica = Path.Combine(carpetaFisica, nombreArchivo);

            await using (var stream = new FileStream(rutaFisica, FileMode.Create))
            {
                await archivo.CopyToAsync(stream);
            }

            await using var unitOfWork = _formUnitOfWorkFactory.Create();
            var cuenta = await unitOfWork.UsuarioRepository.ReadAsync(id);
            if (cuenta is null)
            {
                if (System.IO.File.Exists(rutaFisica)) System.IO.File.Delete(rutaFisica);
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(cuenta.FotoPerfil))
            {
                var anteriorFisica = Path.Combine(
                    env.WebRootPath,
                    cuenta.FotoPerfil.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (System.IO.File.Exists(anteriorFisica))
                {
                    System.IO.File.Delete(anteriorFisica);
                }
            }

            cuenta.FotoPerfil = $"uploads/perfiles/{nombreArchivo}";
            await unitOfWork.UsuarioRepository.SaveAsync(cuenta);

            var claseDominio = User.EsAdministrador() ? "Administrador" : "Usuario";
            await HariaWebAuthentication.SignInAsync(HttpContext, claseDominio, cuenta.Id, cuenta);
            HttpContext.Session.SetUser(UsuarioAssembler.ToViewModel(cuenta));

            TempData["Exito"] = "Tu foto de perfil se ha actualizado.";
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            TempData["Error"] = this.MensajeDeError(error);
        }

        return RedirectToAction(nameof(Perfil));
    }
}
