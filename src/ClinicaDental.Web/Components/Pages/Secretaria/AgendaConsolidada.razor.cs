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

namespace ClinicaDental.Web.Components.Pages.Secretaria;

public partial class AgendaConsolidada : ComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private ICitaService CitaService { get; set; } = default!;

    [Inject]
    private IPortalPublicoService PortalPublicoService { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected bool IsProcessing { get; private set; }
    protected string? ErrorMessage { get; private set; }

    protected DateOnly SelectedDate { get; private set; } = DateOnly.FromDateTime(DateTime.Today);
    protected bool IsWeekView { get; private set; }
    protected Guid? SelectedProfesionalId { get; private set; }
    protected EstadoCita? SelectedEstado { get; private set; }

    protected IReadOnlyList<Profesional> Profesionales { get; private set; } = [];
    protected IReadOnlyList<Cita> Citas { get; private set; } = [];

    protected Cita? CancellingCita { get; private set; }
    protected Cita? ReschedulingCita { get; private set; }
    protected DateOnly RescheduleDate { get; private set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
    protected HorarioDisponibleRow? RescheduleSlot { get; private set; }
    protected string RescheduleReason { get; set; } = string.Empty;
    protected int RescheduleRefreshTrigger { get; private set; }

    private ActorContexto? _actor;

    protected string SelectedDateString => SelectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    protected string SelectedProfesionalIdString => SelectedProfesionalId?.ToString() ?? string.Empty;
    protected string SelectedEstadoString => SelectedEstado?.ToString() ?? string.Empty;

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState authState = await AuthenticationStateTask;
            _actor = authState.User.ToActorContexto();
        }

        try
        {
            Profesionales = await PortalPublicoService.ObtenerProfesionalesPublicosAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }

        await LoadAgendaAsync();
    }

    protected async Task LoadAgendaAsync()
    {
        if (_actor is null)
        {
            Citas = [];
            IsLoading = false;
            return;
        }

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            DateTime startLocal = SelectedDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local);
            DateTime endLocal = IsWeekView
                ? SelectedDate.AddDays(7).ToDateTime(TimeOnly.MinValue, DateTimeKind.Local)
                : SelectedDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Local);

            Citas = await CitaService.ObtenerAgendaAsync(
                new DateTimeOffset(startLocal),
                new DateTimeOffset(endLocal),
                SelectedProfesionalId,
                SelectedEstado,
                _actor);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            Citas = [];
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected Task GoTodayAsync()
    {
        SelectedDate = DateOnly.FromDateTime(DateTime.Today);
        return LoadAgendaAsync();
    }

    protected Task GoPreviousPeriodAsync()
    {
        SelectedDate = SelectedDate.AddDays(IsWeekView ? -7 : -1);
        return LoadAgendaAsync();
    }

    protected Task GoNextPeriodAsync()
    {
        SelectedDate = SelectedDate.AddDays(IsWeekView ? 7 : 1);
        return LoadAgendaAsync();
    }

    protected async Task HandleDateChangedAsync(ChangeEventArgs args)
    {
        string? raw = args.Value?.ToString();
        if (DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsed))
        {
            SelectedDate = parsed;
            await LoadAgendaAsync();
        }
    }

    protected async Task HandleViewModeChangedAsync(ChangeEventArgs args)
    {
        IsWeekView = string.Equals(args.Value?.ToString(), "week", StringComparison.OrdinalIgnoreCase);
        await LoadAgendaAsync();
    }

    protected async Task HandleProfesionalFilterChangedAsync(ChangeEventArgs args)
    {
        string? raw = args.Value?.ToString();
        SelectedProfesionalId = Guid.TryParse(raw, out Guid id) ? id : null;
        await LoadAgendaAsync();
    }

    protected async Task HandleEstadoFilterChangedAsync(ChangeEventArgs args)
    {
        string? raw = args.Value?.ToString();
        SelectedEstado = Enum.TryParse<EstadoCita>(raw, out EstadoCita parsed) ? parsed : null;
        await LoadAgendaAsync();
    }

    protected async Task ChangeStatusAsync(Cita cita, EstadoCita nuevoEstado)
    {
        if (_actor is null)
        {
            return;
        }

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await CitaService.CambiarEstadoCitaAsync(cita.Id, nuevoEstado, observacion: null, _actor);
            ToastService.ShowSuccess(
                Localizer["Sec_Agenda_Title"],
                Localizer["Sec_Agenda_StatusUpdated"]);
            await LoadAgendaAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            ToastService.ShowError(Localizer["Sec_Agenda_Title"], ex.Message);
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected void RequestCancel(Cita cita)
    {
        ErrorMessage = null;
        CancellingCita = cita;
    }

    protected void CloseCancelModal() => CancellingCita = null;

    protected async Task ConfirmCancelAsync()
    {
        if (CancellingCita is null || _actor is null)
        {
            return;
        }

        Cita target = CancellingCita;
        CancellingCita = null;
        await ChangeStatusAsync(target, EstadoCita.Cancelada);
    }

    protected void StartReschedule(Cita cita)
    {
        ErrorMessage = null;
        ReschedulingCita = cita;
        RescheduleDate = DateOnly.FromDateTime(cita.FechaHoraInicio.ToLocalTime().Date);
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

    protected void HandleRescheduleSlotChanged(HorarioDisponibleRow? slot) =>
        RescheduleSlot = slot;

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
            ToastService.ShowSuccess(Localizer["Sec_Agenda_RescheduleTitle"], Localizer["Patient_RescheduleSuccess"]);
            await LoadAgendaAsync();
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

    protected int CountByEstado(EstadoCita estado) =>
        Citas.Count(c => c.Estado == estado);

    protected string GetProfesionalName(Profesional? prof) =>
        prof?.Empleado?.NombreCompleto ?? Localizer["Common_NotAvailable"];

    protected static string GetSafeColor(string? colorHex)
    {
        if (string.IsNullOrWhiteSpace(colorHex))
        {
            return "#0F766E";
        }

        string trimmed = colorHex.Trim();
        return trimmed.Length == 7 && trimmed[0] == '#' && trimmed.Skip(1).All(Uri.IsHexDigit)
            ? trimmed
            : "#0F766E";
    }
}
