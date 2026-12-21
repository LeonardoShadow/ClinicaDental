using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Pages.Admin;

public partial class ProfesionalesServicios : ComponentBase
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

    protected IReadOnlyList<Profesional> Profesionales { get; private set; } = [];
    protected IReadOnlyList<ServicioOdontologico> Servicios { get; private set; } = [];

    protected Guid? EditingServiceId { get; private set; }
    protected string ServiceCodigo { get; set; } = string.Empty;
    protected string ServiceNombre { get; set; } = string.Empty;
    protected string ServiceDescripcion { get; set; } = string.Empty;
    protected AreaAtencion ServiceArea { get; set; } = AreaAtencion.General;
    protected int ServiceDuracionMinutos { get; set; } = 30;
    protected decimal ServicePrecio { get; set; } = 150m;
    protected bool ServiceRequiereConsentimiento { get; set; }
    protected bool ServiceVisiblePortal { get; set; } = true;
    protected bool ServiceActivo { get; set; } = true;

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
            Profesionales = await AdminService.ObtenerProfesionalesAsync(_actor);
            Servicios = await AdminService.ObtenerServiciosAsync(_actor);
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

    protected void StartNewService()
    {
        EditingServiceId = null;
        ServiceCodigo = string.Empty;
        ServiceNombre = string.Empty;
        ServiceDescripcion = string.Empty;
        ServiceArea = AreaAtencion.General;
        ServiceDuracionMinutos = 30;
        ServicePrecio = 150m;
        ServiceRequiereConsentimiento = false;
        ServiceVisiblePortal = true;
        ServiceActivo = true;
        ErrorMessage = null;
    }

    protected void EditService(ServicioOdontologico servicio)
    {
        ArgumentNullException.ThrowIfNull(servicio);

        EditingServiceId = servicio.Id;
        ServiceCodigo = servicio.Codigo;
        ServiceNombre = servicio.Nombre;
        ServiceDescripcion = servicio.Descripcion ?? string.Empty;
        ServiceArea = servicio.AreaAtencion;
        ServiceDuracionMinutos = servicio.DuracionMinutos;
        ServicePrecio = servicio.PrecioReferencial;
        ServiceRequiereConsentimiento = servicio.RequiereConsentimiento;
        ServiceVisiblePortal = servicio.VisiblePortal;
        ServiceActivo = servicio.Activo;
        ErrorMessage = null;
    }

    protected async Task SaveServiceAsync()
    {
        if (_actor is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(ServiceCodigo) || string.IsNullOrWhiteSpace(ServiceNombre))
        {
            ErrorMessage = Localizer["Admin_ProfServ_RequiredFields"];
            return;
        }

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await AdminService.GuardarServicioAsync(
                new GuardarServicioRequest(
                    Id: EditingServiceId,
                    Codigo: ServiceCodigo,
                    Nombre: ServiceNombre,
                    AreaAtencion: ServiceArea,
                    DuracionMinutos: ServiceDuracionMinutos,
                    PrecioReferencial: ServicePrecio,
                    Descripcion: ServiceDescripcion,
                    RequiereConsentimiento: ServiceRequiereConsentimiento,
                    VisiblePortal: ServiceVisiblePortal,
                    Activo: ServiceActivo),
                _actor);

            ToastService.ShowSuccess(Localizer["Common_Success"], Localizer["Admin_ProfServ_SavedSuccess"]);
            StartNewService();
            await LoadDataAsync();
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

    protected static bool IsServiceEnabledForProfessional(Profesional profesional, Guid servicioId) =>
        profesional.ProfesionalServicios.Any(ps => ps.ServicioId == servicioId && ps.Habilitado);

    protected async Task ToggleProfessionalServiceAsync(Guid profesionalId, Guid servicioId, ChangeEventArgs e)
    {
        if (_actor is null)
        {
            return;
        }

        bool habilitado = e.Value is bool b && b;
        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await AdminService.ConfigurarServicioProfesionalAsync(profesionalId, servicioId, habilitado, _actor);
            ToastService.ShowSuccess(Localizer["Common_Success"], Localizer["Admin_ProfServ_MatrixUpdatedSuccess"]);
            Profesionales = await AdminService.ObtenerProfesionalesAsync(_actor);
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
}
