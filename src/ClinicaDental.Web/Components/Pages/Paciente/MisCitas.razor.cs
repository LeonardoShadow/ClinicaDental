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

namespace ClinicaDental.Web.Components.Pages.Paciente;

public partial class MisCitas : ComponentBase
{
    protected enum AppointmentsFilter
    {
        All,
        Mine,
        Dependents
    }

    protected sealed record PatientAppointmentItem(
        Cita Cita,
        string PatientName,
        bool IsDependent);

    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IPacienteService PacienteService { get; set; } = default!;

    [Inject]
    private ICitaService CitaService { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected bool IsProcessing { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected AppointmentsFilter ActiveFilter { get; set; } = AppointmentsFilter.All;

    protected Cita? CancellingCita { get; private set; }
    protected Cita? ReschedulingCita { get; private set; }
    protected DateOnly RescheduleDate { get; private set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
    protected HorarioDisponibleRow? RescheduleSlot { get; private set; }
    protected string RescheduleReason { get; set; } = string.Empty;
    protected int RescheduleRefreshTrigger { get; private set; }

    private ActorContexto? _actor;
    private List<PatientAppointmentItem> _items = [];

    protected IReadOnlyList<PatientAppointmentItem> FilteredItems =>
        ActiveFilter switch
        {
            AppointmentsFilter.Mine => _items.Where(i => !i.IsDependent).ToList(),
            AppointmentsFilter.Dependents => _items.Where(i => i.IsDependent).ToList(),
            _ => _items
        };

    protected override async Task OnInitializedAsync()
    {
        await LoadAppointmentsAsync();
    }

    protected void RequestCancel(Cita cita)
    {
        ErrorMessage = null;
        CancellingCita = cita;
    }

    protected void CloseCancelModal()
    {
        CancellingCita = null;
    }

    protected async Task ConfirmCancelAsync()
    {
        if (CancellingCita is null || _actor is null)
        {
            return;
        }

        Cita target = CancellingCita;
        CancellingCita = null;
        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await CitaService.CambiarEstadoCitaAsync(
                target.Id,
                EstadoCita.Cancelada,
                observacion: null,
                _actor);

            ToastService.ShowSuccess(Localizer["Patient_CancelAppointment"], Localizer["Patient_CancelSuccess"]);
            await LoadAppointmentsAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            ToastService.ShowError(Localizer["Patient_CancelAppointment"], ex.Message);
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected void StartReschedule(Cita cita)
    {
        ErrorMessage = null;
        ReschedulingCita = cita;
        RescheduleDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        RescheduleSlot = null;
        RescheduleReason = string.Empty;
        RescheduleRefreshTrigger++;
    }

    protected void CancelReschedule()
    {
        ReschedulingCita = null;
        RescheduleSlot = null;
    }

    protected void HandleRescheduleDateChanged(DateOnly newDate)
    {
        RescheduleDate = newDate;
        RescheduleSlot = null;
    }

    protected void HandleRescheduleSlotChanged(HorarioDisponibleRow? slot)
    {
        RescheduleSlot = slot;
    }

    protected async Task ConfirmRescheduleAsync()
    {
        if (ReschedulingCita is null || RescheduleSlot is null || _actor is null)
        {
            return;
        }

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await CitaService.ReprogramarCitaAsync(
                ReschedulingCita.Id,
                new ReprogramarCitaRequest(
                    NuevaFechaHoraInicio: RescheduleSlot.FechaHoraInicio,
                    Motivo: string.IsNullOrWhiteSpace(RescheduleReason) ? null : RescheduleReason.Trim()),
                _actor);

            ReschedulingCita = null;
            RescheduleSlot = null;
            ToastService.ShowSuccess(Localizer["Patient_RescheduleTitle"], Localizer["Patient_RescheduleSuccess"]);
            await LoadAppointmentsAsync();
        }
        catch (HorarioOcupadoException)
        {
            ErrorMessage = Localizer["Booking_SlotConflictError"];
            RescheduleSlot = null;
            RescheduleRefreshTrigger++;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected string GetFilterCss(AppointmentsFilter filter) =>
        ActiveFilter == filter ? "btn-cd-primary btn-sm" : "btn-cd-outline btn-sm";

    private async Task LoadAppointmentsAsync()
    {
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            if (AuthenticationStateTask is null)
            {
                _items = [];
                return;
            }

            AuthenticationState authState = await AuthenticationStateTask;
            _actor = authState.User.ToActorContexto();
            if (_actor is null)
            {
                _items = [];
                return;
            }

            var collected = new List<PatientAppointmentItem>();

            Domain.Entities.Operacion.Paciente? ownProfile = await PacienteService.ObtenerPerfilPropioAsync(_actor.UsuarioId);
            if (ownProfile is not null)
            {
                IReadOnlyList<Cita> ownCitas = await CitaService.ObtenerCitasPacienteAsync(ownProfile.Id, _actor);
                collected.AddRange(ownCitas.Select(c => new PatientAppointmentItem(c, ownProfile.NombreCompleto, IsDependent: false)));
            }

            IReadOnlyList<Domain.Entities.Operacion.Paciente> dependents = await PacienteService.ObtenerDependientesAsync(_actor.UsuarioId);
            foreach (Domain.Entities.Operacion.Paciente dep in dependents)
            {
                IReadOnlyList<Cita> depCitas = await CitaService.ObtenerCitasPacienteAsync(dep.Id, _actor);
                collected.AddRange(depCitas.Select(c => new PatientAppointmentItem(c, dep.NombreCompleto, IsDependent: true)));
            }

            _items = collected
                .OrderByDescending(i => i.Cita.FechaHoraInicio)
                .ToList();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            _items = [];
        }
        finally
        {
            IsLoading = false;
        }
    }
}
