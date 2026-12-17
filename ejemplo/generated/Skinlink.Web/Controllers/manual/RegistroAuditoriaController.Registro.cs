using Microsoft.AspNetCore.Mvc;
using Skinlink.Web.ViewModels;

namespace Skinlink.Web.Controllers;

// Registro de auditoría propio para el administrador (el controlador ya exige el rol Administrador).
// Es de solo lectura: las entradas las crean las operaciones auditadas, no se editan ni se borran a mano.
public partial class RegistroAuditoriaController
{
    [HttpGet]
    public async Task<IActionResult> Registro(string? tipo = null)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        // Se cargan los usuarios en el mismo contexto para tener el nombre de cada administrador.
        await unitOfWork.UsuarioRepository.ReadAllAsync();
        var registros = (await unitOfWork.RegistroAuditoriaRepository.ReadAllAsync())
            .OrderByDescending(r => r.Fecha)
            .Select(RegistroAuditoriaItem.Desde)
            .ToList();

        var model = new RegistroAuditoriaListadoViewModel
        {
            Total = registros.Count,
            TipoFiltro = string.IsNullOrWhiteSpace(tipo) ? null : tipo,
            Tipos = registros
                .GroupBy(r => r.Tipo)
                .Select(g => (g.Key, g.Count()))
                .OrderBy(t => t.Key)
                .ToList()
        };
        model.Registros = model.TipoFiltro is null
            ? registros
            : registros.Where(r => string.Equals(r.Tipo, model.TipoFiltro, StringComparison.OrdinalIgnoreCase)).ToList();
        return View(model);
    }
}
