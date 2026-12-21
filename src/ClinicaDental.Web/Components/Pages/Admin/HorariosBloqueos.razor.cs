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

namespace ClinicaDental.Web.Components.Pages.Admin;

public partial class HorariosBloqueos : ComponentBase
{
    private static readonly TimeSpan BoliviaOffset = TimeSpan.FromHours(-4);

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
    protected IReadOnlyList<HorarioLaboral> Horarios { get; private set; } = [];
    protected IReadOnlyList<BloqueoAgenda> Bloqueos { get; private set; } = [];

    protected Guid? FilterProfesionalId { get; private set; }
    protected string FilterProfesionalIdString => FilterProfesionalId?.ToString() ?? string.Empty;

    protected Guid? EditingHorarioId { get; private set; }
    protected Guid HorarioProfesionalId { get; set; }
    protected short HorarioDiaSemana { get; set; } = 1;
    protected string HorarioInicioStr { get; set; } = "08:30";
    protected string HorarioFinStr { get; set; } = "12:30";
    protected bool HorarioActivo { get; set; } = true;

    protected string BloqueoProfesionalIdString { get; set; } = string.Empty;
    protected TipoBloqueo BloqueoTipo { get; set; } = TipoBloqueo.Feriado;
    protected string BloqueoFechaInicioStr { get; set; } = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(BoliviaOffset).DateTime.AddDays(1)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    protected string BloqueoHoraInicioStr { get; set; } = "08:00";
    protected string BloqueoFechaFinStr { get; set; } = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(BoliviaOffset).DateTime.AddDays(1)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    protected string BloqueoHoraFinStr { get; set; } = "18:00";
    protected string BloqueoMotivo { get; set; } = string.Empty;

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
            if (HorarioProfesionalId == Guid.Empty && Profesionales.Count > 0)
            {
                HorarioProfesionalId = Profesionales[0].Id;
            }

            Horarios = await AdminService.ObtenerHorariosLaboralesAsync(FilterProfesionalId, _actor);
            Bloqueos = await AdminService.ObtenerBloqueosAgendaAsync(FilterProfesionalId, _actor);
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

    protected async Task OnFilterProfesionalChangedAsync(ChangeEventArgs e)
    {
        string? raw = e.Value?.ToString();
        FilterProfesionalId = Guid.TryParse(raw, out Guid id) ? id : null;
        await LoadDataAsync();
    }

    protected void EditHorario(HorarioLaboral horario)
    {
        ArgumentNullException.ThrowIfNull(horario);

        EditingHorarioId = horario.Id;
        HorarioProfesionalId = horario.ProfesionalId;
        HorarioDiaSemana = horario.DiaSemana;
        HorarioInicioStr = horario.HoraInicio.ToString("HH:mm", CultureInfo.InvariantCulture);
        HorarioFinStr = horario.HoraFin.ToString("HH:mm", CultureInfo.InvariantCulture);
        HorarioActivo = horario.Activo;
        ErrorMessage = null;
    }

    protected void ResetHorarioForm()
    {
        EditingHorarioId = null;
        HorarioDiaSemana = 1;
        HorarioInicioStr = "08:30";
        HorarioFinStr = "12:30";
        HorarioActivo = true;
    }

    protected async Task SaveHorarioAsync()
    {
        if (_actor is null)
        {
            return;
        }

        if (HorarioProfesionalId == Guid.Empty
            || !TimeOnly.TryParseExact(HorarioInicioStr, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly inicio)
            || !TimeOnly.TryParseExact(HorarioFinStr, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly fin))
        {
            ErrorMessage = Localizer["Admin_Sched_InvalidTimeRange"];
            return;
        }

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await AdminService.GuardarHorarioLaboralAsync(
                new GuardarHorarioLaboralRequest(
                    Id: EditingHorarioId,
                    ProfesionalId: HorarioProfesionalId,
                    DiaSemana: HorarioDiaSemana,
                    HoraInicio: inicio,
                    HoraFin: fin,
                    Activo: HorarioActivo),
                _actor);

            ToastService.ShowSuccess(Localizer["Common_Success"], Localizer["Admin_Sched_HourSavedSuccess"]);
            ResetHorarioForm();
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

    protected async Task RegisterBloqueoAsync()
    {
        if (_actor is null)
        {
            return;
        }

        if (!DateOnly.TryParseExact(BloqueoFechaInicioStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly fIni)
            || !DateOnly.TryParseExact(BloqueoFechaFinStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly fFin)
            || !TimeOnly.TryParseExact(BloqueoHoraInicioStr, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly hIni)
            || !TimeOnly.TryParseExact(BloqueoHoraFinStr, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly hFin))
        {
            ErrorMessage = Localizer["Admin_Sched_InvalidTimeRange"];
            return;
        }

        if (string.IsNullOrWhiteSpace(BloqueoMotivo))
        {
            ErrorMessage = Localizer["Admin_Sched_BlockReasonRequired"];
            return;
        }

        Guid? profId = Guid.TryParse(BloqueoProfesionalIdString, out Guid parsed) ? parsed : null;
        var inicio = new DateTimeOffset(fIni.ToDateTime(hIni), BoliviaOffset);
        var fin = new DateTimeOffset(fFin.ToDateTime(hFin), BoliviaOffset);

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await AdminService.RegistrarBloqueoAgendaAsync(
                new RegistrarBloqueoAgendaRequest(profId, BloqueoTipo, inicio, fin, BloqueoMotivo),
                _actor);

            ToastService.ShowSuccess(Localizer["Common_Success"], Localizer["Admin_Sched_BlockSavedSuccess"]);
            BloqueoMotivo = string.Empty;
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

    protected async Task ToggleBloqueoAsync(BloqueoAgenda bloqueo)
    {
        if (_actor is null)
        {
            return;
        }

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await AdminService.CambiarEstadoBloqueoAgendaAsync(bloqueo.Id, !bloqueo.Activo, _actor);
            ToastService.ShowSuccess(Localizer["Common_Success"], Localizer["Admin_Sched_BlockStatusSuccess"]);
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

    protected string GetDayLabel(short diaSemana) => diaSemana switch
    {
        1 => Localizer["Day_1"],
        2 => Localizer["Day_2"],
        3 => Localizer["Day_3"],
        4 => Localizer["Day_4"],
        5 => Localizer["Day_5"],
        6 => Localizer["Day_6"],
        7 => Localizer["Day_7"],
        _ => diaSemana.ToString(CultureInfo.InvariantCulture)
    };
}
