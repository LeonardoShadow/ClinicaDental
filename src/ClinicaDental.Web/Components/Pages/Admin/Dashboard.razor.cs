using System.Globalization;
using ApexCharts;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace ClinicaDental.Web.Components.Pages.Admin;

public partial class Dashboard : ComponentBase
{
    public sealed class ChartDatum
    {
        public string Label { get; init; } = string.Empty;
        public decimal Value { get; init; }
    }

    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IReporteService ReporteService { get; set; } = default!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected string? ErrorMessage { get; private set; }
    protected bool IsDarkTheme { get; private set; }
    protected string SelectedMonthString { get; private set; } = string.Empty;

    protected IReadOnlyList<DashboardResumenMensualRow> ResumenMensual { get; private set; } = [];
    protected List<ChartDatum> IngresosPorMetodoChart { get; private set; } = [];
    protected List<ChartDatum> CitasPorCanalChart { get; private set; } = [];
    protected List<ChartDatum> TopServiciosChart { get; private set; } = [];
    protected List<ChartDatum> OcupacionPorOdontologoChart { get; private set; } = [];

    protected long KpiPacientesActivos => ResumenMensual.Count > 0 ? ResumenMensual[0].PacientesRegistradosActivos : 0;
    protected long KpiCitasProgramadas => ResumenMensual.Sum(r => r.CitasProgramadas);
    protected long KpiAtencionesRealizadas => ResumenMensual.Sum(r => r.AtencionesRealizadas);
    protected decimal KpiIngresosBob => ResumenMensual.Sum(r => r.IngresosBob);
    protected decimal KpiSaldoPendienteBob => ResumenMensual.Count > 0 ? ResumenMensual[0].SaldoPendienteTotalBob : 0m;

    protected ApexChartOptions<ChartDatum> BarChartOptions => BuildChartOptions(horizontal: false, isDonut: false);
    protected ApexChartOptions<ChartDatum> HorizontalBarOptions => BuildChartOptions(horizontal: true, isDonut: false);
    protected ApexChartOptions<ChartDatum> OccupancyChartOptions => BuildChartOptions(horizontal: true, isDonut: false, colors: ["#2563EB", "#0D9488", "#EC4899"]);
    protected ApexChartOptions<ChartDatum> DonutChartOptions => BuildChartOptions(horizontal: false, isDonut: true);

    private ActorContexto? _actor;

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState state = await AuthenticationStateTask;
            _actor = state.User.ToActorContexto();
        }

        await LoadDashboardAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            string? theme = await JsRuntime.InvokeAsync<string>("clinicaTheme.get");
            bool dark = string.Equals(theme, "dark", StringComparison.OrdinalIgnoreCase);
            if (dark != IsDarkTheme)
            {
                IsDarkTheme = dark;
                StateHasChanged();
            }
        }
        catch (JSException)
        {
            // Sin JS activo en entorno de pruebas o SSR.
        }
        catch (InvalidOperationException)
        {
            // Interop no disponible durante prerender estático.
        }
    }

    protected async Task LoadDashboardAsync()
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
            DateOnly? periodoMes = ParseMonth(SelectedMonthString);
            DateOnly? desde = periodoMes;
            DateOnly? hasta = periodoMes.HasValue
                ? new DateOnly(periodoMes.Value.Year, periodoMes.Value.Month, DateTime.DaysInMonth(periodoMes.Value.Year, periodoMes.Value.Month))
                : null;

            DateOnly todayBolivia = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-4)).DateTime);
            DateOnly occDesde = desde ?? new DateOnly(todayBolivia.Year, todayBolivia.Month, 1);
            DateOnly occHasta = hasta ?? occDesde.AddDays(DateTime.DaysInMonth(occDesde.Year, occDesde.Month) - 1);

            ResumenMensual = await ReporteService.ObtenerDashboardMensualAsync(periodoMes, _actor);

            IReadOnlyList<Reporte04IngresosPeriodoRow> rep04 =
                await ReporteService.ObtenerReporte04IngresosAsync(desde, hasta, null, _actor);
            IngresosPorMetodoChart = rep04
                .GroupBy(r => r.MetodoPago)
                .Select(g => new ChartDatum
                {
                    Label = LocalizePaymentMethod(g.Key),
                    Value = g.Sum(x => x.TotalIngresos)
                })
                .OrderByDescending(d => d.Value)
                .ToList();

            IReadOnlyList<Reporte08CitasCanalRow> rep08 =
                await ReporteService.ObtenerReporte08CanalAsync(periodoMes, _actor);
            CitasPorCanalChart = rep08
                .GroupBy(r => r.CanalReserva)
                .Select(g => new ChartDatum
                {
                    Label = LocalizeChannel(g.Key),
                    Value = g.Sum(x => x.TotalCitas)
                })
                .OrderByDescending(d => d.Value)
                .ToList();

            IReadOnlyList<Reporte03ServiciosSolicitadosRow> rep03 =
                await ReporteService.ObtenerReporte03Async(null, _actor);
            TopServiciosChart = rep03
                .Take(6)
                .Select(r => new ChartDatum
                {
                    Label = r.Servicio,
                    Value = r.TotalSolicitudes
                })
                .ToList();

            IReadOnlyList<Reporte10OcupacionAgendaRow> rep10 =
                await ReporteService.ObtenerReporte10OcupacionAsync(occDesde, occHasta, _actor);
            OcupacionPorOdontologoChart = rep10
                .GroupBy(r => r.Odontologo)
                .Select(g =>
                {
                    decimal disp = g.Sum(x => x.MinutosDisponibles);
                    decimal res = g.Sum(x => x.MinutosReservados);
                    decimal pct = disp > 0m ? Math.Round(res * 100m / disp, 1) : 0m;
                    return new ChartDatum { Label = g.Key, Value = pct };
                })
                .OrderByDescending(d => d.Value)
                .ToList();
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

    protected async Task OnMonthChangedAsync(ChangeEventArgs e)
    {
        SelectedMonthString = e.Value?.ToString() ?? string.Empty;
        await LoadDashboardAsync();
    }

    protected async Task ClearMonthFilterAsync()
    {
        SelectedMonthString = string.Empty;
        await LoadDashboardAsync();
    }

    private ApexChartOptions<ChartDatum> BuildChartOptions(
        bool horizontal,
        bool isDonut,
        List<string>? colors = null)
    {
        var options = new ApexChartOptions<ChartDatum>
        {
            Theme = new Theme
            {
                Mode = IsDarkTheme ? Mode.Dark : Mode.Light
            },
            Chart = new Chart
            {
                Background = "transparent",
                Toolbar = new Toolbar { Show = false }
            },
            Colors = colors ?? ["#0F766E", "#2563EB", "#EC4899", "#D97706", "#0D9488", "#6366F1"],
            Legend = new Legend
            {
                Position = isDonut ? LegendPosition.Bottom : LegendPosition.Top
            }
        };

        if (horizontal)
        {
            options.PlotOptions = new PlotOptions
            {
                Bar = new PlotOptionsBar
                {
                    Horizontal = true,
                    BorderRadius = 4
                }
            };
        }

        return options;
    }

    private string LocalizePaymentMethod(string code)
    {
        string key = $"PaymentMethod_{code}";
        LocalizedString localized = Localizer[key];
        return localized.ResourceNotFound ? code : localized.Value;
    }

    private string LocalizeChannel(string code)
    {
        string key = $"Channel_{code}";
        LocalizedString localized = Localizer[key];
        return localized.ResourceNotFound ? code : localized.Value;
    }

    private static DateOnly? ParseMonth(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        if (DateOnly.TryParseExact(raw + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsed))
        {
            return parsed;
        }

        return null;
    }
}
