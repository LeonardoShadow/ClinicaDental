using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Pages.Admin;

public partial class ConfiguracionPortal : ComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IAdminService AdminService { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected bool IsProcessing { get; private set; }
    protected string? ErrorMessage { get; private set; }

    protected ConfiguracionClinica? Configuracion { get; private set; }
    protected IReadOnlyList<ContenidoPortal> Contenidos { get; private set; } = [];

    protected Guid? EditingBlockId { get; private set; }
    protected string BlockClave { get; set; } = string.Empty;
    protected string BlockTitulo { get; set; } = string.Empty;
    protected string BlockContenido { get; set; } = string.Empty;
    protected short BlockOrden { get; set; } = 10;
    protected bool BlockActivo { get; set; } = true;

    private ActorContexto? _actor;

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState state = await AuthenticationStateTask;
            _actor = state.User.ToActorContexto();
        }

        await LoadDataAsync();
    }

    protected async Task LoadDataAsync()
    {
        if (_actor is null)
        {
            IsLoading = false;
            return;
        }

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            Configuracion = await AdminService.ObtenerConfiguracionClinicaAsync(_actor);
            Contenidos = await AdminService.ObtenerContenidosPortalAsync(_actor);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected async Task SaveConfiguracionAsync()
    {
        if (_actor is null || Configuracion is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(Configuracion.NombreClinica))
        {
            ErrorMessage = Localizer["Admin_Portal_ClinicNameRequired"];
            return;
        }

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            Configuracion = await AdminService.ActualizarConfiguracionClinicaAsync(Configuracion, _actor);
            ToastService.ShowSuccess(Localizer["Common_Success"], Localizer["Admin_Portal_ConfigSavedSuccess"]);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            ToastService.ShowError(Localizer["Common_Error"], ex.Message);
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected void StartNewBlock()
    {
        EditingBlockId = null;
        BlockClave = string.Empty;
        BlockTitulo = string.Empty;
        BlockContenido = string.Empty;
        BlockOrden = 10;
        BlockActivo = true;
        ErrorMessage = null;
    }

    protected void EditBlock(ContenidoPortal bloque)
    {
        ArgumentNullException.ThrowIfNull(bloque);

        EditingBlockId = bloque.Id;
        BlockClave = bloque.Clave;
        BlockTitulo = bloque.Titulo;
        BlockContenido = bloque.Contenido;
        BlockOrden = bloque.Orden;
        BlockActivo = bloque.Activo;
        ErrorMessage = null;
    }

    protected async Task SaveBlockAsync()
    {
        if (_actor is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(BlockClave) || string.IsNullOrWhiteSpace(BlockTitulo))
        {
            ErrorMessage = Localizer["Admin_Portal_BlockRequiredFields"];
            return;
        }

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await AdminService.GuardarContenidoPortalAsync(
                new ContenidoPortal
                {
                    Id = EditingBlockId ?? Guid.Empty,
                    Clave = BlockClave.Trim().ToLowerInvariant(),
                    Titulo = BlockTitulo.Trim(),
                    Contenido = BlockContenido.Trim(),
                    Orden = BlockOrden,
                    Activo = BlockActivo
                },
                _actor);

            ToastService.ShowSuccess(Localizer["Common_Success"], Localizer["Admin_Portal_BlockSavedSuccess"]);
            StartNewBlock();
            Contenidos = await AdminService.ObtenerContenidosPortalAsync(_actor);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            ToastService.ShowError(Localizer["Common_Error"], ex.Message);
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected string GetBlockStatusLabel(bool activo) =>
        activo ? Localizer["Admin_Common_Active"] : Localizer["Admin_Common_Inactive"];
}
