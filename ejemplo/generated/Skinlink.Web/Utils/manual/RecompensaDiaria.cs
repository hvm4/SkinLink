using System.Security.Claims;
using ejemplo.Application.Abstractions;
using Skinlink.Web.Utils.Security;

namespace Skinlink.Web.Utils;

// Saber si el usuario ya ha abierto hoy la caja gratuita, para ocultarla hasta el día siguiente.
public static class RecompensaDiaria
{
    // Misma regla que UsuarioUseCase.ReclamarRecompensaDiariaAsync (fecha UTC).
    public static bool ReclamadaHoy(DateTime? fechaUltimaRecompensa) =>
        fechaUltimaRecompensa.HasValue && fechaUltimaRecompensa.Value.Date == DateTime.UtcNow.Date;

    // Sin sesión se considera no reclamada: el visitante sigue viendo la caja gratuita.
    public static async Task<bool> ReclamadaHoyAsync(IUnitOfWorkFactory unitOfWorkFactory, ClaimsPrincipal usuario)
    {
        if (usuario.GetUsuarioId() is not int usuarioId) return false;
        await using var unitOfWork = unitOfWorkFactory.Create();
        var entidad = await unitOfWork.UsuarioRepository.ReadAsync(usuarioId);
        return ReclamadaHoy(entidad?.FechaUltimaRecompensa);
    }
}
