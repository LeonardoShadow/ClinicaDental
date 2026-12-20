using System.Globalization;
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
using PacienteEntity = ClinicaDental.Domain.Entities.Operacion.Paciente;

namespace ClinicaDental.Web.Components.Pages.Odontologo;

public partial class MiAgenda : ComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private ICitaService CitaService { get; set; } = default!;

    [Inject]
    private IPacienteService PacienteService { get; set; } = default!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected bool IsProcessing { get; private set; }
    protected string? ErrorMessage { get; private set; }

    protected DateOnly SelectedDate { get; private set; } = DateOnly.FromDateTime(DateTime.Today);
    protected bool IsWeekView { get; private set; }
    protected string PatientSearchTerm { get; set; } = string.Empty;

    protected IReadOnlyList<Cita> Citas { get; private set; } = [];
    protected IReadOnlyList<PacienteEntity> FoundPatients { get; private set; } = [];

    private ActorContexto? _actor;

    protected string SelectedDateString => SelectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState authState = await AuthenticationStateTask;
            _actor = authState.User.ToActorContexto();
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
                profesionalId: null,
                estado: null,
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

    protected async Task SearchPatientsAsync()
    {
        if (_actor is null)
        {
            return;
        }

        ErrorMessage = null;
        try
        {
            FoundPatients = await PacienteService.BuscarPacientesAsync(
                string.IsNullOrWhiteSpace(PatientSearchTerm) ? null : PatientSearchTerm.Trim(),
                soloMenores: null,
                limite: 10,
                _actor);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            FoundPatients = [];
        }
    }

    protected async Task StartAttentionAsync(Cita cita)
    {
        if (_actor is null)
        {
            return;
        }

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await CitaService.CambiarEstadoCitaAsync(cita.Id, EstadoCita.EnAtencion, observacion: null, _actor);
            ToastService.ShowSuccess(Localizer["Clin_Agenda_Title"], Localizer["Clin_Agenda_AttentionStarted"]);
            NavigationManager.NavigateTo($"/clinico/atencion/cita/{cita.Id}");
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            ToastService.ShowError(Localizer["Clin_Agenda_Title"], ex.Message);
        }
        finally
        {
            IsProcessing = false;
        }
    }
}
