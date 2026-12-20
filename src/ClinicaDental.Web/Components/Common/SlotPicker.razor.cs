using System.Globalization;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;
using ClinicaDental.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Common;

public partial class SlotPicker : ComponentBase
{
    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private ICitaService CitaService { get; set; } = default!;

    [Parameter]
    public Guid ProfesionalId { get; set; }

    [Parameter]
    public Guid ServicioId { get; set; }

    [Parameter]
    public DateOnly SelectedDate { get; set; }

    [Parameter]
    public EventCallback<DateOnly> SelectedDateChanged { get; set; }

    [Parameter]
    public HorarioDisponibleRow? SelectedSlot { get; set; }

    [Parameter]
    public EventCallback<HorarioDisponibleRow?> SelectedSlotChanged { get; set; }

    [Parameter]
    public int RefreshTrigger { get; set; }

    [Parameter]
    public IReadOnlyList<(DateTimeOffset Inicio, DateTimeOffset Fin)>? ExcludedIntervals { get; set; }

    protected string DateInputId { get; } = $"slot-date-{Guid.NewGuid():N}";
    protected bool IsLoading { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected IReadOnlyList<HorarioDisponibleRow> Slots { get; private set; } = [];

    private Guid _loadedProfesionalId;
    private Guid _loadedServicioId;
    private DateOnly _loadedDate;
    private int _loadedRefreshTrigger = -1;

    protected string MinDateString => DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    protected string SelectedDateString =>
        (SelectedDate == default ? DateOnly.FromDateTime(DateTime.Today) : SelectedDate)
            .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    protected override async Task OnParametersSetAsync()
    {
        if (SelectedDate == default)
        {
            SelectedDate = DateOnly.FromDateTime(DateTime.Today);
        }

        if (ProfesionalId == Guid.Empty || ServicioId == Guid.Empty)
        {
            Slots = [];
            return;
        }

        bool needsReload = _loadedProfesionalId != ProfesionalId
            || _loadedServicioId != ServicioId
            || _loadedDate != SelectedDate
            || _loadedRefreshTrigger != RefreshTrigger;

        if (needsReload)
        {
            await LoadSlotsAsync();
        }
    }

    protected async Task HandleDateChangedAsync(ChangeEventArgs args)
    {
        string? raw = args.Value?.ToString();
        if (!DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsed))
        {
            return;
        }

        SelectedDate = parsed;
        await SelectedDateChanged.InvokeAsync(parsed);
        await SelectedSlotChanged.InvokeAsync(null);
        await LoadSlotsAsync();
    }

    protected Task RefreshSlotsAsync() => LoadSlotsAsync();

    protected Task SelectSlotAsync(HorarioDisponibleRow slot) =>
        SelectedSlotChanged.InvokeAsync(slot);

    protected bool IsSlotSelected(HorarioDisponibleRow slot) =>
        SelectedSlot is not null
        && SelectedSlot.FechaHoraInicio == slot.FechaHoraInicio;

    private async Task LoadSlotsAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        _loadedProfesionalId = ProfesionalId;
        _loadedServicioId = ServicioId;
        _loadedDate = SelectedDate;
        _loadedRefreshTrigger = RefreshTrigger;

        try
        {
            IReadOnlyList<HorarioDisponibleRow> rawSlots = await CitaService.ObtenerHorariosDisponiblesAsync(
                ProfesionalId,
                ServicioId,
                SelectedDate);

            Slots = ExcludedIntervals is { Count: > 0 } excluded
                ? rawSlots
                    .Where(slot => !excluded.Any(ex => slot.FechaHoraInicio < ex.Fin && ex.Inicio < slot.FechaHoraFin))
                    .ToList()
                : rawSlots;

            if (SelectedSlot is not null
                && !Slots.Any(s => s.FechaHoraInicio == SelectedSlot.FechaHoraInicio))
            {
                await SelectedSlotChanged.InvokeAsync(null);
            }
        }
        catch (DomainException ex)
        {
            Slots = [];
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }
}
