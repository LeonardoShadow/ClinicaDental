using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using PacienteEntity = ClinicaDental.Domain.Entities.Operacion.Paciente;

namespace ClinicaDental.Web.Components.Pages.Secretaria;

public partial class RecepcionCitas : ComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [SupplyParameterFromQuery(Name = "pacienteId")]
    public Guid? QueryPacienteId { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IPacienteService PacienteService { get; set; } = default!;

    [Inject]
    private IPortalPublicoService PortalPublicoService { get; set; } = default!;

    [Inject]
    private ICitaService CitaService { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    protected string PatientSearchTerm { get; set; } = string.Empty;
    protected bool IsSearchingPatients { get; private set; }
    protected bool IsSubmitting { get; private set; }
    protected string? ErrorMessage { get; private set; }

    protected IReadOnlyList<PacienteEntity> FoundPatients { get; private set; } = [];
    protected PacienteEntity? SelectedPatient { get; private set; }
    protected string SelectedTutorIdString { get; set; } = string.Empty;

    protected CanalReserva SelectedCanal { get; set; } = CanalReserva.Presencial;
    protected bool ConfirmarInmediatamente { get; set; } = true;
    protected IReadOnlyList<ServicioOdontologico> Servicios { get; private set; } = [];
    protected IReadOnlyList<Profesional> ProfesionalesElegibles { get; private set; } = [];
    protected Guid? SelectedServicioId { get; private set; }
    protected Guid? SelectedProfesionalId { get; private set; }
    protected DateOnly SelectedDate { get; private set; } = DateOnly.FromDateTime(DateTime.Today);
    protected HorarioDisponibleRow? SelectedSlot { get; private set; }
    protected int SlotRefreshTrigger { get; private set; }
    protected string MotivoConsulta { get; set; } = string.Empty;
    protected string ObservacionesRecepcion { get; set; } = string.Empty;

    protected Cita? CreatedCita { get; private set; }
    protected IReadOnlyList<Cita> PendingWebCitas { get; private set; } = [];

    private ActorContexto? _actor;

    protected string SelectedServicioIdString => SelectedServicioId?.ToString() ?? string.Empty;
    protected string SelectedProfesionalIdString => SelectedProfesionalId?.ToString() ?? string.Empty;

    protected bool CanSubmit =>
        SelectedPatient is not null
        && SelectedServicioId.HasValue
        && SelectedProfesionalId.HasValue
        && SelectedSlot is not null;

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState authState = await AuthenticationStateTask;
            _actor = authState.User.ToActorContexto();
        }

        try
        {
            Servicios = await PortalPublicoService.ObtenerServiciosPublicosAsync();
            if (QueryPacienteId.HasValue && _actor is not null)
            {
                SelectedPatient = await PacienteService.ObtenerPacienteAutorizadoAsync(QueryPacienteId.Value, _actor);
                SetDefaultTutorForPatient(SelectedPatient);
            }
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }

        await LoadPendingWebAsync();
    }

    protected async Task SearchPatientsAsync()
    {
        if (_actor is null)
        {
            return;
        }

        IsSearchingPatients = true;
        ErrorMessage = null;

        try
        {
            FoundPatients = await PacienteService.BuscarPacientesAsync(
                string.IsNullOrWhiteSpace(PatientSearchTerm) ? null : PatientSearchTerm.Trim(),
                soloMenores: null,
                limite: 15,
                _actor);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            FoundPatients = [];
        }
        finally
        {
            IsSearchingPatients = false;
        }
    }

    protected async Task SelectPatientAsync(PacienteEntity paciente)
    {
        if (_actor is null)
        {
            return;
        }

        ErrorMessage = null;
        try
        {
            SelectedPatient = await PacienteService.ObtenerPacienteAutorizadoAsync(paciente.Id, _actor);
            SetDefaultTutorForPatient(SelectedPatient);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    protected async Task HandleServiceChangedAsync(ChangeEventArgs args)
    {
        ErrorMessage = null;
        SelectedProfesionalId = null;
        SelectedSlot = null;

        if (!Guid.TryParse(args.Value?.ToString(), out Guid servicioId))
        {
            SelectedServicioId = null;
            ProfesionalesElegibles = [];
            return;
        }

        SelectedServicioId = servicioId;
        try
        {
            ProfesionalesElegibles = await PortalPublicoService.ObtenerProfesionalesPublicosAsync(servicioId: servicioId);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            ProfesionalesElegibles = [];
        }
    }

    protected void HandleProfesionalChanged(ChangeEventArgs args)
    {
        SelectedProfesionalId = Guid.TryParse(args.Value?.ToString(), out Guid id) ? id : null;
        SelectedSlot = null;
        SlotRefreshTrigger++;
    }

    protected void HandleDateChanged(DateOnly newDate)
    {
        SelectedDate = newDate;
        SelectedSlot = null;
    }

    protected void HandleSlotChanged(HorarioDisponibleRow? slot) =>
        SelectedSlot = slot;

    protected async Task SubmitCitaAsync()
    {
        if (!CanSubmit || _actor is null || SelectedPatient is null || !SelectedServicioId.HasValue || !SelectedProfesionalId.HasValue || SelectedSlot is null)
        {
            return;
        }

        IsSubmitting = true;
        ErrorMessage = null;
        CreatedCita = null;

        try
        {
            Guid? tutorId = Guid.TryParse(SelectedTutorIdString, out Guid parsedTutor) ? parsedTutor : null;

            CreatedCita = await CitaService.CrearCitaAsync(
                new CrearCitaRequest(
                    PacienteId: SelectedPatient.Id,
                    ProfesionalId: SelectedProfesionalId.Value,
                    ServicioId: SelectedServicioId.Value,
                    FechaHoraInicio: SelectedSlot.FechaHoraInicio,
                    CanalReserva: SelectedCanal,
                    TutorId: tutorId,
                    MotivoConsultaInicial: string.IsNullOrWhiteSpace(MotivoConsulta) ? null : MotivoConsulta.Trim(),
                    ObservacionesRecepcion: string.IsNullOrWhiteSpace(ObservacionesRecepcion) ? null : ObservacionesRecepcion.Trim(),
                    ConfirmarInmediatamente: ConfirmarInmediatamente),
                _actor);

            SelectedSlot = null;
            SlotRefreshTrigger++;
            ToastService.ShowSuccess(Localizer["Sec_Reception_Title"], Localizer["Sec_Reception_CreatedSuccess"]);
            await LoadPendingWebAsync();
        }
        catch (HorarioOcupadoException)
        {
            ErrorMessage = Localizer["Booking_SlotConflictError"];
            SelectedSlot = null;
            SlotRefreshTrigger++;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    protected async Task LoadPendingWebAsync()
    {
        if (_actor is null)
        {
            return;
        }

        try
        {
            DateTimeOffset desde = new(DateTime.Today, DateTimeOffset.Now.Offset);
            DateTimeOffset hasta = desde.AddDays(30);
            IReadOnlyList<Cita> pendientes = await CitaService.ObtenerAgendaAsync(
                desde,
                hasta,
                profesionalId: null,
                estado: EstadoCita.Pendiente,
                _actor);

            PendingWebCitas = pendientes
                .Where(c => c.CanalReserva == CanalReserva.Web)
                .OrderBy(c => c.FechaHoraInicio)
                .ToList();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            PendingWebCitas = [];
        }
    }

    protected async Task QuickConfirmWebAsync(Cita cita)
    {
        if (_actor is null)
        {
            return;
        }

        IsSubmitting = true;
        ErrorMessage = null;

        try
        {
            await CitaService.CambiarEstadoCitaAsync(cita.Id, EstadoCita.Confirmada, observacion: null, _actor);
            ToastService.ShowSuccess(Localizer["Sec_Agenda_Title"], Localizer["Sec_Agenda_StatusUpdated"]);
            await LoadPendingWebAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    private void SetDefaultTutorForPatient(PacienteEntity? patient)
    {
        if (patient is null || !patient.EsMenor)
        {
            SelectedTutorIdString = string.Empty;
            return;
        }

        PacienteTutor? principal = patient.PacienteTutores.FirstOrDefault(pt => pt.Activo && pt.EsPrincipal)
            ?? patient.PacienteTutores.FirstOrDefault(pt => pt.Activo);
        SelectedTutorIdString = principal?.TutorId.ToString() ?? string.Empty;
    }
}
