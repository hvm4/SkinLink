// HARIA-WEB MVC managed controller
/*PROTECTED REGION ID(IntercambioController_usings) START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ejemplo.Domain.Entities;
using ejemplo.Application.Services;
using Skinlink.Web.Assemblers;

using ejemplo.Domain.Enums;
using ejemplo.Domain.ValueObjects;
/*PROTECTED REGION END*/

namespace Skinlink.Web.Controllers;

/*PROTECTED REGION ID(IntercambioController_class_attributes) ENABLED START*/
[Authorize(Roles = Skinlink.Web.Utils.Security.Roles.Todos)]
/*PROTECTED REGION END*/
public partial class IntercambioController : Controller
{
    /*PROTECTED REGION ID(IntercambioController_dependencies) START*/
    private readonly ejemplo.Application.Abstractions.IUnitOfWorkFactory _useCaseUnitOfWorkFactory;
    private readonly IntercambioService _intercambioService;
    private readonly ILogger<IntercambioController> _logger;
    private readonly ejemplo.Application.Abstractions.IUnitOfWorkFactory _formUnitOfWorkFactory;
    public IntercambioController(IntercambioService intercambioService, ejemplo.Application.Abstractions.IUnitOfWorkFactory formUnitOfWorkFactory, ejemplo.Application.Abstractions.IUnitOfWorkFactory useCaseUnitOfWorkFactory, ILogger<IntercambioController>? logger = null)
    {
        _intercambioService = intercambioService;

        _formUnitOfWorkFactory = formUnitOfWorkFactory;
        _useCaseUnitOfWorkFactory = useCaseUnitOfWorkFactory;
        _logger = logger ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<IntercambioController>.Instance;
    }
    /*PROTECTED REGION END*/
    [HttpGet]
    /*PROTECTED REGION ID(IntercambioController_Index_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Index()
    {
    /*PROTECTED REGION ID(IntercambioController_Index_GET_body) ENABLED START*/
        // Un usuario solo ve sus propios intercambios; el listado completo es del administrador.
        if (!Skinlink.Web.Utils.Security.UsuarioClaimsExtensions.EsAdministrador(User))
            return RedirectToAction(nameof(MisIntercambios));

        var entities = await _intercambioService.ReadAllAsync();
        // Vista manual (Listado) en lugar de la generada Index, que HariaWeb sobrescribe.
        return View("Listado", entities
            .OrderByDescending(item => item.FechaCreacion)
            .Select(IntercambioAssembler.ToViewModel)
            .ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(IntercambioController_Details_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Details(int id)
    {
    /*PROTECTED REGION ID(IntercambioController_Details_GET_body) ENABLED START*/

        var entity = await _intercambioService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        var model = IntercambioAssembler.ToViewModel(entity);
        // Solo lo ven sus participantes y el administrador.
        var yo = Skinlink.Web.Utils.Security.UsuarioClaimsExtensions.GetUsuarioId(User);
        if (!Skinlink.Web.Utils.Security.UsuarioClaimsExtensions.EsAdministrador(User)
            && yo != model.ProponenteId && yo != model.ReceptorId)
            return Forbid();
        return View("Ficha", model);
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(IntercambioController_Create_GET_attributes) ENABLED START*/
    [Authorize(Roles = Skinlink.Web.Utils.Security.Roles.Administrador)]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Create()
    {
    /*PROTECTED REGION ID(IntercambioController_Create_GET_body) ENABLED START*/

        var model = new Skinlink.Web.ViewModels.IntercambioViewModel();

        await LoadFormOptionsAsync(model);
        return View("Alta", model);
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(IntercambioController_Create_POST_attributes) ENABLED START*/
    [Authorize(Roles = Skinlink.Web.Utils.Security.Roles.Administrador)]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Create(Skinlink.Web.ViewModels.IntercambioViewModel model)
    {
    /*PROTECTED REGION ID(IntercambioController_Create_POST_body) ENABLED START*/


        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var service = new global::ejemplo.Application.Services.IntercambioService(unitOfWork);





        await LoadFormOptionsAsync(model, unitOfWork);
        if (model.ProponenteId is int selectedProponente &&
            !model.ProponenteOptions.Any(option => option.Value == Convert.ToString(selectedProponente, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("ProponenteId", "Selecciona un registro existente de Usuario.");
        if (model.ProponenteId is null) ModelState.AddModelError("ProponenteId", "Debes seleccionar una opción.");
        if (model.ReceptorId is int selectedReceptor &&
            !model.ReceptorOptions.Any(option => option.Value == Convert.ToString(selectedReceptor, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("ReceptorId", "Selecciona un registro existente de Usuario.");
        if (model.ReceptorId is null) ModelState.AddModelError("ReceptorId", "Debes seleccionar una opción.");




        if (!ModelState.IsValid) return View("Alta", model);


        try
        {
            await unitOfWork.BeginTransactionAsync("MVC.Intercambio.Create");


            var entity = await service.NewAsync(model.Estado, model.FechaCreacion, model.ProponenteId.GetValueOrDefault(), model.ReceptorId.GetValueOrDefault());

            await service.ApplyIntercambioRelationsAsync(entity, p_proponente_id: model.ProponenteId, p_receptor_id: model.ReceptorId);

            await service.ModifierIntercambioDefaultAsync(entity);


            await unitOfWork.CommitAsync();
        }
        catch (Exception error)
        {
            await unitOfWork.RollbackAsync();
            if (error is OperationCanceledException) throw;
            _logger.LogError(error, "Could not save the record and its lines.");
            ModelState.AddModelError(string.Empty, "No se han podido guardar el registro y sus líneas.");
            return View("Alta", model);
        }


        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(IntercambioController_Edit_GET_attributes) ENABLED START*/
    [Authorize(Roles = Skinlink.Web.Utils.Security.Roles.Administrador)]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Edit(int id)
    {
    /*PROTECTED REGION ID(IntercambioController_Edit_GET_body) ENABLED START*/

        var entity = await _intercambioService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        var model = IntercambioAssembler.ToViewModel(entity);
        await LoadFormOptionsAsync(model);
        return View("Edicion", model);
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(IntercambioController_Edit_POST_attributes) ENABLED START*/
    [Authorize(Roles = Skinlink.Web.Utils.Security.Roles.Administrador)]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Edit(int id, Skinlink.Web.ViewModels.IntercambioViewModel model)
    {
    /*PROTECTED REGION ID(IntercambioController_Edit_POST_body) ENABLED START*/


        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var service = new global::ejemplo.Application.Services.IntercambioService(unitOfWork);

        var entity = await service.ReadOIDIntercambioDefaultAsync(id);
        if (entity is null) return NotFound();



        await LoadFormOptionsAsync(model, unitOfWork);
        if (model.ProponenteId is int selectedProponente &&
            !model.ProponenteOptions.Any(option => option.Value == Convert.ToString(selectedProponente, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("ProponenteId", "Selecciona un registro existente de Usuario.");
        if (model.ProponenteId is null) ModelState.AddModelError("ProponenteId", "Debes seleccionar una opción.");
        if (model.ReceptorId is int selectedReceptor &&
            !model.ReceptorOptions.Any(option => option.Value == Convert.ToString(selectedReceptor, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("ReceptorId", "Selecciona un registro existente de Usuario.");
        if (model.ReceptorId is null) ModelState.AddModelError("ReceptorId", "Debes seleccionar una opción.");




        if (!ModelState.IsValid) return View("Edicion", model);


        try
        {
            await unitOfWork.BeginTransactionAsync("MVC.Intercambio.Edit");


            await service.ModifyAsync(id, model.Estado, model.FechaCreacion);
            entity = await service.ReadOIDIntercambioDefaultAsync(id) ?? throw new InvalidOperationException("Entity disappeared during update.");
            await service.ApplyIntercambioRelationsAsync(entity, p_proponente_id: model.ProponenteId, p_receptor_id: model.ReceptorId);

            await service.ModifierIntercambioDefaultAsync(entity);


            await unitOfWork.CommitAsync();
        }
        catch (Exception error)
        {
            await unitOfWork.RollbackAsync();
            if (error is OperationCanceledException) throw;
            _logger.LogError(error, "Could not save the record and its lines.");
            ModelState.AddModelError(string.Empty, "No se han podido guardar el registro y sus líneas.");
            return View("Edicion", model);
        }


        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(IntercambioController_Delete_GET_attributes) ENABLED START*/
    [Authorize(Roles = Skinlink.Web.Utils.Security.Roles.Administrador)]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Delete(int id)
    {
    /*PROTECTED REGION ID(IntercambioController_Delete_GET_body) ENABLED START*/

        var entity = await _intercambioService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        return View("Baja", IntercambioAssembler.ToViewModel(entity));
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(IntercambioController_DeleteConfirmed_POST_attributes) ENABLED START*/
    [Authorize(Roles = Skinlink.Web.Utils.Security.Roles.Administrador)]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
    /*PROTECTED REGION ID(IntercambioController_DeleteConfirmed_POST_body) ENABLED START*/

        if (!ModelState.IsValid) return View("Baja", new Skinlink.Web.ViewModels.IntercambioViewModel());
        try
        {
            await _intercambioService.DestroyAsync(id);
            TempData["ExitoBorrado"] = "Registro eliminado.";
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            TempData["ErrorBorrado"] = this.MensajeDeErrorAlEliminar(error);
            return RedirectToAction(nameof(Delete), new { id });
        }
        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    /*PROTECTED REGION ID(IntercambioController_method_LoadFormOptionsAsync_SkinlinkWebViewModelsIntercambioViewModel) START*/
    private async Task LoadFormOptionsAsync(Skinlink.Web.ViewModels.IntercambioViewModel model)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        await LoadFormOptionsAsync(model, unitOfWork);
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(IntercambioController_method_LoadFormOptionsAsync_SkinlinkWebViewModelsIntercambioViewModel_ejemploApplicationAbstractionsIUnitOfWork) START*/
    private async Task LoadFormOptionsAsync(Skinlink.Web.ViewModels.IntercambioViewModel model, ejemplo.Application.Abstractions.IUnitOfWork unitOfWork)
    {

        var options0 = (await unitOfWork.UsuarioRepository.ReadAllAsync()).Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem { Value = Convert.ToString(item.Id, System.Globalization.CultureInfo.InvariantCulture), Text = Convert.ToString(item.NombreUsuario, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty }).ToList();
        model.ProponenteOptions = options0.Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
        {
            Value = item.Value,
            Text = item.Text
        }).ToList();
        model.ReceptorOptions = options0.Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
        {
            Value = item.Value,
            Text = item.Text
        }).ToList();

    }
    /*PROTECTED REGION END*/

}
