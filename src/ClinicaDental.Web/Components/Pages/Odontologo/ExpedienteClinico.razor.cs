using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using PacienteEntity = ClinicaDental.Domain.Entities.Operacion.Paciente;

namespace ClinicaDental.Web.Components.Pages.Odontologo;

public partial class ExpedienteClinico : ComponentBase
{
    protected enum RecordTab
    {
        Timeline,
        Background,
        Consents,
        Plans
    }

    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Parameter]
    public Guid PacienteId { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IClinicoService ClinicoService { get; set; } = default!;

    [Inject]
    private IPacienteService PacienteService { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected bool IsSaving { get; private set; }
    protected bool AccessDenied { get; private set; }
    protected string? ErrorMessage { get; private set; }

    protected RecordTab ActiveTab { get; set; } = RecordTab.Timeline;
    protected ExpedienteResumenDto? Resumen { get; private set; }
    protected PacienteEntity? Paciente { get; private set; }

    protected string GrupoSanguineo { get; set; } = string.Empty;
    protected string Alergias { get; set; } = string.Empty;
    protected string AntecedentesMedicos { get; set; } = string.Empty;
    protected string MedicamentosActuales { get; set; } = string.Empty;
    protected string AntecedentesOdontologicos { get; set; } = string.Empty;
    protected string ObservacionesGenerales { get; set; } = string.Empty;

    protected string ConsentTipo { get; set; } = string.Empty;
    protected string ConsentDetalle { get; set; } = string.Empty;
    protected bool ConsentAutorizado { get; set; } = true;

    protected string EvolutionNote { get; set; } = string.Empty;
    protected string EvolutionInstructions { get; set; } = string.Empty;

    private ActorContexto? _actor;

    protected override async Task OnParametersSetAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState authState = await AuthenticationStateTask;
            _actor = authState.User.ToActorContexto();
        }

        await LoadRecordAsync();
    }

    protected async Task SaveBackgroundAsync()
    {
        if (_actor is null)
        {
            return;
        }

        IsSaving = true;
        ErrorMessage = null;

        try
        {
            await ClinicoService.ActualizarAntecedentesExpedienteAsync(
                PacienteId,
                new ActualizarExpedienteRequest(
                    GrupoSanguineo,
                    AntecedentesMedicos,
                    Alergias,
                    MedicamentosActuales,
                    AntecedentesOdontologicos,
                    ObservacionesGenerales),
                _actor);

            ToastService.ShowSuccess(Localizer["Clin_Record_Title"], Localizer["Clin_Record_BackgroundSaved"]);
            await LoadRecordAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsSaving = false;
        }
    }

    protected async Task SaveConsentAsync()
    {
        if (_actor is null)
        {
            return;
        }

        IsSaving = true;
        ErrorMessage = null;

        try
        {
            await ClinicoService.RegistrarConsentimientoAsync(
                new RegistrarConsentimientoRequest(
                    PacienteId: PacienteId,
                    TipoProcedimiento: ConsentTipo,
                    DetalleAutorizacion: ConsentDetalle,
                    Autorizado: ConsentAutorizado),
                _actor);

            ConsentTipo = string.Empty;
            ConsentDetalle = string.Empty;
            ConsentAutorizado = true;
            ToastService.ShowSuccess(Localizer["Clin_Record_Title"], Localizer["Clin_Record_ConsentSaved"]);
            await LoadRecordAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsSaving = false;
        }
    }

    protected async Task SaveEvolutionAsync()
    {
        if (_actor is null)
        {
            return;
        }

        IsSaving = true;
        ErrorMessage = null;

        try
        {
            await ClinicoService.RegistrarEvolucionAsync(
                new RegistrarEvolucionRequest(
                    PacienteId: PacienteId,
                    NotaEvolucion: EvolutionNote,
                    Indicaciones: string.IsNullOrWhiteSpace(EvolutionInstructions) ? null : EvolutionInstructions.Trim()),
                _actor);

            EvolutionNote = string.Empty;
            EvolutionInstructions = string.Empty;
            ToastService.ShowSuccess(Localizer["Clin_Record_Title"], Localizer["Clin_Record_EvolutionSaved"]);
            await LoadRecordAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsSaving = false;
        }
    }

    protected string GetTabCss(RecordTab tab) =>
        ActiveTab == tab ? "btn-cd-primary btn-sm" : "btn-cd-outline btn-sm";

    private async Task LoadRecordAsync()
    {
        if (_actor is null || PacienteId == Guid.Empty)
        {
            AccessDenied = true;
            IsLoading = false;
            return;
        }

        IsLoading = true;
        AccessDenied = false;
        ErrorMessage = null;

        try
        {
            Resumen = await ClinicoService.ObtenerExpedienteCompletoAsync(PacienteId, _actor);
            Paciente = await PacienteService.ObtenerPacienteAutorizadoAsync(PacienteId, _actor);

            GrupoSanguineo = Resumen.Expediente.GrupoSanguineo ?? string.Empty;
            Alergias = Resumen.Expediente.Alergias ?? string.Empty;
            AntecedentesMedicos = Resumen.Expediente.AntecedentesMedicos ?? string.Empty;
            MedicamentosActuales = Resumen.Expediente.MedicamentosActuales ?? string.Empty;
            AntecedentesOdontologicos = Resumen.Expediente.AntecedentesOdontologicos ?? string.Empty;
            ObservacionesGenerales = Resumen.Expediente.ObservacionesGenerales ?? string.Empty;
        }
        catch (AccesoClinicoDenegadoException ex)
        {
            AccessDenied = true;
            Resumen = null;
            ErrorMessage = ex.Message;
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
}
