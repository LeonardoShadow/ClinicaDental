using System.Globalization;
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

namespace ClinicaDental.Web.Components.Pages.Portal;

public partial class ReservarCita : ComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IPortalPublicoService PortalPublicoService { get; set; } = default!;

    [Inject]
    private ICitaService CitaService { get; set; } = default!;

    [Inject]
    private IPacienteService PacienteService { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "servicioId")]
    public Guid? QueryServicioId { get; set; }

    [SupplyParameterFromQuery(Name = "profesionalId")]
    public Guid? QueryProfesionalId { get; set; }

    [SupplyParameterFromQuery(Name = "area")]
    public string? QueryArea { get; set; }

    [SupplyParameterFromQuery(Name = "fecha")]
    public string? QueryFecha { get; set; }

    [SupplyParameterFromQuery(Name = "slot")]
    public string? QuerySlot { get; set; }

    [SupplyParameterFromQuery(Name = "step")]
    public int? QueryStep { get; set; }

    protected bool IsLoadingInitial { get; private set; } = true;
    protected bool IsLoadingProfessionals { get; private set; }
    protected bool IsSubmitting { get; private set; }
    protected string? ErrorMessage { get; private set; }

    protected int CurrentStep { get; set; } = 1;
    protected AreaAtencion? AreaFilter { get; set; }
    protected IReadOnlyList<ServicioOdontologico> AllServices { get; private set; } = [];
    protected IReadOnlyList<Profesional> AvailableProfessionals { get; private set; } = [];

    protected ServicioOdontologico? SelectedServicio { get; private set; }
    protected Profesional? SelectedProfesional { get; private set; }
    protected DateOnly SelectedDate { get; private set; } = ResolveDefaultBookingDate();
    protected HorarioDisponibleRow? SelectedSlot { get; private set; }
    protected int SlotRefreshTrigger { get; private set; }
    protected IReadOnlyList<(DateTimeOffset Inicio, DateTimeOffset Fin)> PatientOccupiedIntervals { get; private set; } = [];

    protected IReadOnlyList<(DateTimeOffset Inicio, DateTimeOffset Fin)> ActiveExcludedIntervals =>
        SelectedServicio?.AreaAtencion == AreaAtencion.Infantil
            ? []
            : PatientOccupiedIntervals;

    protected bool IsAuthenticated { get; private set; }
    protected bool IsActivePatient { get; private set; }
    protected bool ShowRegisterTab { get; set; }
    protected PacienteEntity? PerfilPropio { get; private set; }
    protected IReadOnlyList<PacienteEntity> Dependientes { get; private set; } = [];

    protected bool BookingForMinor { get; set; }
    protected Guid SelectedDependienteId { get; set; }
    protected bool RegisterNewMinorInline { get; set; }
    protected string MinorNombres { get; set; } = string.Empty;
    protected string MinorApellidos { get; set; } = string.Empty;
    protected DateOnly MinorFechaNacimiento { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-7));
    protected ParentescoTutor MinorParentesco { get; set; } = ParentescoTutor.Padre;
    protected string TutorDocumento { get; set; } = string.Empty;
    protected string TutorTelefono { get; set; } = string.Empty;
    protected string MotivoConsulta { get; set; } = string.Empty;

    protected Cita? CreatedCita { get; private set; }

    private ActorContexto? _actor;

    protected string MaxAdultBirthDate =>
        DateOnly.FromDateTime(DateTime.Today.AddYears(-18)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    protected string MinMinorBirthDate =>
        DateOnly.FromDateTime(DateTime.Today.AddYears(-18).AddDays(1)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    protected string MaxTodayDate =>
        DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    protected IReadOnlyList<ServicioOdontologico> FilteredServices =>
        AreaFilter.HasValue
            ? AllServices.Where(s => s.AreaAtencion == AreaFilter.Value).ToList()
            : AllServices;

    protected override async Task OnInitializedAsync()
    {
        IsLoadingInitial = true;
        try
        {
            await LoadAuthenticationContextAsync();
            AllServices = await PortalPublicoService.ObtenerServiciosPublicosAsync();

            if (string.Equals(QueryArea, "INFANTIL", StringComparison.OrdinalIgnoreCase))
            {
                AreaFilter = AreaAtencion.Infantil;
            }
            else if (string.Equals(QueryArea, "GENERAL", StringComparison.OrdinalIgnoreCase))
            {
                AreaFilter = AreaAtencion.General;
            }

            if (DateOnly.TryParseExact(QueryFecha, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsedDate))
            {
                SelectedDate = parsedDate;
            }

            if (QueryServicioId.HasValue)
            {
                ServicioOdontologico? matchedService = AllServices.FirstOrDefault(s => s.Id == QueryServicioId.Value);
                if (matchedService is not null)
                {
                    await SelectServiceInternalAsync(matchedService, advanceToStep2: true);
                }
            }
            else if (QueryProfesionalId.HasValue)
            {
                // Si viene desde una tarjeta de profesional, filtrar servicios habilitados si es posible.
                IReadOnlyList<Profesional> profs = await PortalPublicoService.ObtenerProfesionalesPublicosAsync();
                Profesional? preselected = profs.FirstOrDefault(p => p.Id == QueryProfesionalId.Value);
                if (preselected is not null)
                {
                    HashSet<Guid> enabledIds = preselected.ProfesionalServicios
                        .Where(ps => ps.Habilitado)
                        .Select(ps => ps.ServicioId)
                        .ToHashSet();

                    if (enabledIds.Count > 0)
                    {
                        ServicioOdontologico? first = AllServices.FirstOrDefault(s => enabledIds.Contains(s.Id));
                        if (first is not null && QueryStep is null)
                        {
                            // Dejar al usuario elegir servicio, pero priorizando el área si corresponde.
                            AreaFilter ??= preselected.EspecialidadPrincipal is { EsPediatrica: true }
                                ? AreaAtencion.Infantil
                                : null;
                        }
                    }
                }
            }

            if (SelectedServicio is not null && QueryProfesionalId.HasValue)
            {
                Profesional? matchedProf = AvailableProfessionals.FirstOrDefault(p => p.Id == QueryProfesionalId.Value);
                if (matchedProf is not null)
                {
                    SelectedProfesional = matchedProf;
                    CurrentStep = 3;
                }
            }

            if (SelectedServicio is not null
                && SelectedProfesional is not null
                && !string.IsNullOrWhiteSpace(QuerySlot)
                && DateTimeOffset.TryParse(QuerySlot, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset restoredSlotStart))
            {
                IReadOnlyList<HorarioDisponibleRow> slots = await CitaService.ObtenerHorariosDisponiblesAsync(
                    SelectedProfesional.Id,
                    SelectedServicio.Id,
                    SelectedDate);

                HorarioDisponibleRow? matchedSlot = slots.FirstOrDefault(s => s.FechaHoraInicio == restoredSlotStart);
                if (matchedSlot is not null)
                {
                    SelectedSlot = matchedSlot;
                    CurrentStep = QueryStep == 4 ? 4 : 3;
                    if (CurrentStep == 4)
                    {
                        PrepareStep4Defaults();
                    }
                }
            }
        }
        finally
        {
            IsLoadingInitial = false;
        }
    }

    protected Task SelectServiceAsync(ServicioOdontologico servicio) =>
        SelectServiceInternalAsync(servicio, advanceToStep2: true);

    protected void SelectProfessional(Profesional profesional)
    {
        ErrorMessage = null;
        SelectedProfesional = profesional;
        SelectedSlot = null;
        CurrentStep = 3;
    }

    protected void HandleDateChanged(DateOnly newDate)
    {
        SelectedDate = newDate;
        SelectedSlot = null;
    }

    protected void HandleSlotSelected(HorarioDisponibleRow? slot)
    {
        ErrorMessage = null;
        SelectedSlot = slot;
    }

    protected async Task GoToStep4Async()
    {
        if (SelectedServicio is null || SelectedProfesional is null || SelectedSlot is null)
        {
            return;
        }

        ErrorMessage = null;
        await LoadAuthenticationContextAsync();
        PrepareStep4Defaults();
        CurrentStep = 4;
    }

    protected async Task ConfirmBookingAsync()
    {
        if (SelectedServicio is null || SelectedProfesional is null || SelectedSlot is null || _actor is null || !IsActivePatient)
        {
            return;
        }

        ErrorMessage = null;
        IsSubmitting = true;

        try
        {
            Guid pacienteId;
            Guid? tutorId = null;

            if (!BookingForMinor)
            {
                if (PerfilPropio is null)
                {
                    ErrorMessage = Localizer["Common_UnexpectedError"];
                    return;
                }

                pacienteId = PerfilPropio.Id;
            }
            else
            {
                if (Dependientes.Count == 0 || RegisterNewMinorInline)
                {
                    TutorInputDto? tutorDto = null;
                    if (Dependientes.Count == 0)
                    {
                        tutorDto = new TutorInputDto(
                            Nombres: PerfilPropio?.Nombres ?? string.Empty,
                            Apellidos: PerfilPropio?.Apellidos ?? string.Empty,
                            DocumentoIdentidad: string.IsNullOrWhiteSpace(TutorDocumento)
                                ? (PerfilPropio?.DocumentoIdentidad ?? string.Empty)
                                : TutorDocumento.Trim(),
                            Telefono: string.IsNullOrWhiteSpace(TutorTelefono)
                                ? (PerfilPropio?.Telefono ?? string.Empty)
                                : TutorTelefono.Trim(),
                            Email: PerfilPropio?.Email,
                            Direccion: PerfilPropio?.Direccion,
                            Parentesco: MinorParentesco);
                    }

                    PacienteEntity nuevoMenor = await PacienteService.RegistrarDependienteMenorAsync(
                        new RegistrarDependienteRequest(
                            Nombres: MinorNombres,
                            Apellidos: MinorApellidos,
                            FechaNacimiento: MinorFechaNacimiento,
                            Parentesco: MinorParentesco,
                            DatosTutorSiNoExiste: tutorDto),
                        _actor);

                    Dependientes = await PacienteService.ObtenerDependientesAsync(_actor.UsuarioId);
                    SelectedDependienteId = nuevoMenor.Id;
                    RegisterNewMinorInline = false;
                    pacienteId = nuevoMenor.Id;
                    tutorId = nuevoMenor.PacienteTutores.FirstOrDefault()?.TutorId;
                }
                else
                {
                    PacienteEntity? selectedDep = Dependientes.FirstOrDefault(d => d.Id == SelectedDependienteId)
                        ?? (Dependientes.Count > 0 ? Dependientes[0] : null);

                    if (selectedDep is null)
                    {
                        ErrorMessage = Localizer["Booking_NoDependentsYet"];
                        return;
                    }

                    pacienteId = selectedDep.Id;
                    tutorId = selectedDep.PacienteTutores.FirstOrDefault()?.TutorId;
                }
            }

            CreatedCita = await CitaService.CrearCitaAsync(
                new CrearCitaRequest(
                    PacienteId: pacienteId,
                    ProfesionalId: SelectedProfesional.Id,
                    ServicioId: SelectedServicio.Id,
                    FechaHoraInicio: SelectedSlot.FechaHoraInicio,
                    CanalReserva: CanalReserva.Web,
                    TutorId: tutorId,
                    MotivoConsultaInicial: string.IsNullOrWhiteSpace(MotivoConsulta) ? null : MotivoConsulta.Trim()),
                _actor);

            ToastService.ShowSuccess(Localizer["Booking_SuccessTitle"], CreatedCita.CodigoReserva);
            await RefreshPatientOccupiedIntervalsAsync();
        }
        catch (HorarioOcupadoException ex)
        {
            // RN-01 / RN-15: distinguir solape del propio paciente vs horario ocupado del profesional y refrescar.
            bool isPatientOverlap = !string.IsNullOrWhiteSpace(ex.Message)
                && ex.Message.Contains("paciente", StringComparison.OrdinalIgnoreCase);

            ErrorMessage = isPatientOverlap
                ? ex.Message
                : Localizer["Booking_SlotConflictError"].Value;
            SelectedSlot = null;
            await RefreshPatientOccupiedIntervalsAsync();
            SlotRefreshTrigger++;
            CurrentStep = 3;
            ToastService.ShowWarning(Localizer["Booking_Step3"], ErrorMessage);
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

    protected string BuildReturnUrl()
    {
        if (SelectedServicio is null || SelectedProfesional is null || SelectedSlot is null)
        {
            return "/reservar";
        }

        string fecha = SelectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string slot = Uri.EscapeDataString(SelectedSlot.FechaHoraInicio.ToString("O", CultureInfo.InvariantCulture));
        return $"/reservar?servicioId={SelectedServicio.Id}&profesionalId={SelectedProfesional.Id}&fecha={fecha}&slot={slot}&step=4";
    }

    protected void ResetWizard()
    {
        CreatedCita = null;
        ErrorMessage = null;
        SelectedServicio = null;
        SelectedProfesional = null;
        SelectedSlot = null;
        MotivoConsulta = string.Empty;
        CurrentStep = 1;
    }

    protected string GetStepPillCss(int step)
    {
        if (CreatedCita is not null || step < CurrentStep)
        {
            return "cd-step-pill is-done";
        }

        return step == CurrentStep ? "cd-step-pill is-active" : "cd-step-pill";
    }

    protected string GetAreaFilterCss(AreaAtencion? area) =>
        AreaFilter == area ? "btn-cd-primary btn-sm" : "btn-cd-outline btn-sm";

    private async Task SelectServiceInternalAsync(ServicioOdontologico servicio, bool advanceToStep2)
    {
        ErrorMessage = null;
        SelectedServicio = servicio;
        SelectedProfesional = null;
        SelectedSlot = null;
        IsLoadingProfessionals = true;

        try
        {
            AvailableProfessionals = await PortalPublicoService.ObtenerProfesionalesPublicosAsync(servicioId: servicio.Id);
            if (advanceToStep2)
            {
                CurrentStep = 2;
            }
        }
        finally
        {
            IsLoadingProfessionals = false;
        }
    }

    private async Task LoadAuthenticationContextAsync()
    {
        if (AuthenticationStateTask is null)
        {
            IsAuthenticated = false;
            IsActivePatient = false;
            _actor = null;
            return;
        }

        AuthenticationState authState = await AuthenticationStateTask;
        IsAuthenticated = authState.User.Identity?.IsAuthenticated == true;
        _actor = IsAuthenticated ? authState.User.ToActorContexto() : null;
        IsActivePatient = _actor is { EsPaciente: true };

        if (IsActivePatient && _actor is not null)
        {
            PerfilPropio = await PacienteService.ObtenerPerfilPropioAsync(_actor.UsuarioId);
            Dependientes = await PacienteService.ObtenerDependientesAsync(_actor.UsuarioId);

            if (Dependientes.Count > 0 && SelectedDependienteId == Guid.Empty)
            {
                SelectedDependienteId = Dependientes[0].Id;
            }

            if (PerfilPropio is not null)
            {
                if (string.IsNullOrWhiteSpace(TutorDocumento))
                {
                    TutorDocumento = PerfilPropio.DocumentoIdentidad ?? string.Empty;
                }

                if (string.IsNullOrWhiteSpace(TutorTelefono))
                {
                    TutorTelefono = PerfilPropio.Telefono ?? string.Empty;
                }

                await RefreshPatientOccupiedIntervalsAsync();
            }
        }
    }

    private async Task RefreshPatientOccupiedIntervalsAsync()
    {
        if (!IsActivePatient || _actor is null || PerfilPropio is null)
        {
            PatientOccupiedIntervals = [];
            return;
        }

        try
        {
            IReadOnlyList<Cita> citas = await CitaService.ObtenerCitasPacienteAsync(PerfilPropio.Id, _actor);
            PatientOccupiedIntervals = citas
                .Where(c => c.Estado is not EstadoCita.Cancelada and not EstadoCita.NoAsistio)
                .Select(c => (c.FechaHoraInicio, c.FechaHoraFin))
                .ToList();
        }
        catch (DomainException)
        {
            PatientOccupiedIntervals = [];
        }
    }

    private static DateOnly ResolveDefaultBookingDate()
    {
        DateOnly candidate = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        if (candidate.DayOfWeek == DayOfWeek.Sunday)
        {
            candidate = candidate.AddDays(1);
        }

        return candidate;
    }

    private void PrepareStep4Defaults()
    {
        if (SelectedServicio?.AreaAtencion == AreaAtencion.Infantil)
        {
            BookingForMinor = true;
        }

        if (Dependientes.Count > 0 && SelectedDependienteId == Guid.Empty)
        {
            SelectedDependienteId = Dependientes[0].Id;
        }
    }
}
