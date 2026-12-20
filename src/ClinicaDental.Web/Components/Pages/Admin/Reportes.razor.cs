using System.Globalization;
using ApexCharts;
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
using Microsoft.JSInterop;

namespace ClinicaDental.Web.Components.Pages.Admin;

public partial class Reportes : ComponentBase
{
    public sealed record ReportTabItem(string Code, string LabelKey);

    protected static readonly IReadOnlyList<ReportTabItem> ReportTabs =
    [
        new("R01", "Admin_Reports_Tab_R01"),
        new("R02", "Admin_Reports_Tab_R02"),
        new("R03", "Admin_Reports_Tab_R03"),
        new("R04", "Admin_Reports_Tab_R04"),
        new("R05", "Admin_Reports_Tab_R05"),
        new("R06", "Admin_Reports_Tab_R06"),
        new("R07", "Admin_Reports_Tab_R07"),
        new("R08", "Admin_Reports_Tab_R08"),
        new("R10", "Admin_Reports_Tab_R10")
    ];

    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IReporteService ReporteService { get; set; } = default!;

    [Inject]
    private IPortalPublicoService PortalPublicoService { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected bool IsDarkTheme { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string SelectedReportCode { get; private set; } = "R04";
    protected string ActiveRoleLabel { get; private set; } = string.Empty;

    protected string DesdeString { get; set; } = string.Empty;
    protected string HastaString { get; set; } = string.Empty;
    protected string PeriodoMesString { get; set; } = string.Empty;
    protected string ProfesionalIdString { get; set; } = string.Empty;
    protected string AreaFilterString { get; set; } = string.Empty;
    protected string MetodoPagoFilterString { get; set; } = string.Empty;

    protected IReadOnlyList<Profesional> Profesionales { get; private set; } = [];

    protected IReadOnlyList<Reporte01CitasFechaOdontologoRow> R01Rows { get; private set; } = [];
    protected IReadOnlyList<Reporte02PacientesProfesionalRow> R02Rows { get; private set; } = [];
    protected IReadOnlyList<Reporte03ServiciosSolicitadosRow> R03Rows { get; private set; } = [];
    protected IReadOnlyList<Reporte04IngresosPeriodoRow> R04Rows { get; private set; } = [];
    protected IReadOnlyList<Reporte05SaldosPendientesRow> R05Rows { get; private set; } = [];
    protected IReadOnlyList<Reporte06CancelacionesInasistenciasRow> R06Rows { get; private set; } = [];
    protected IReadOnlyList<Reporte07PacientesInfantilesRow> R07Rows { get; private set; } = [];
    protected IReadOnlyList<Reporte08CitasCanalRow> R08Rows { get; private set; } = [];
    protected IReadOnlyList<Reporte10OcupacionAgendaRow> R10Rows { get; private set; } = [];

    protected List<Dashboard.ChartDatum> ChartData { get; private set; } = [];
    protected string ChartSeriesLabel { get; private set; } = string.Empty;
    protected string SummaryBadgeText { get; private set; } = string.Empty;
    protected string ChartRenderKey => $"{SelectedReportCode}-{IsDarkTheme}-{ChartData.Count}-{_chartVersion}";

    protected bool UsesDateRange => SelectedReportCode is "R01" or "R04" or "R06" or "R07" or "R10";
    protected bool UsesMonthFilter => SelectedReportCode is "R08";
    protected bool UsesProfessionalFilter => SelectedReportCode is "R01" or "R02" or "R06" or "R07";
    protected bool UsesAreaFilter => SelectedReportCode is "R03";
    protected bool UsesPaymentMethodFilter => SelectedReportCode is "R04";

    protected string CurrentReportTitle
    {
        get
        {
            ReportTabItem? tab = ReportTabs.FirstOrDefault(t => t.Code == SelectedReportCode);
            return tab is null ? SelectedReportCode : $"{tab.Code} · {Localizer[tab.LabelKey]}";
        }
    }

    protected int CurrentRowCount => SelectedReportCode switch
    {
        "R01" => R01Rows.Count,
        "R02" => R02Rows.Count,
        "R03" => R03Rows.Count,
        "R04" => R04Rows.Count,
        "R05" => R05Rows.Count,
        "R06" => R06Rows.Count,
        "R07" => R07Rows.Count,
        "R08" => R08Rows.Count,
        "R10" => R10Rows.Count,
        _ => 0
    };

    protected ApexChartOptions<Dashboard.ChartDatum> CurrentChartOptions => new()
    {
        Theme = new Theme { Mode = IsDarkTheme ? Mode.Dark : Mode.Light },
        Chart = new Chart { Background = "transparent", Toolbar = new Toolbar { Show = false } },
        Colors = ["#0F766E", "#2563EB", "#EC4899", "#D97706"]
    };

    private ActorContexto? _actor;
    private int _chartVersion;

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState state = await AuthenticationStateTask;
            _actor = state.User.ToActorContexto();
            ActiveRoleLabel = _actor?.RolActivo ?? string.Empty;
        }

        try
        {
            Profesionales = await PortalPublicoService.ObtenerProfesionalesPublicosAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }

        await LoadSelectedReportAsync();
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

    protected async Task SelectReportAsync(string code)
    {
        SelectedReportCode = code;
        await LoadSelectedReportAsync();
    }

    protected async Task ClearFiltersAsync()
    {
        DesdeString = string.Empty;
        HastaString = string.Empty;
        PeriodoMesString = string.Empty;
        ProfesionalIdString = string.Empty;
        AreaFilterString = string.Empty;
        MetodoPagoFilterString = string.Empty;
        await LoadSelectedReportAsync();
    }

    protected async Task LoadSelectedReportAsync()
    {
        if (_actor is null)
        {
            IsLoading = false;
            return;
        }

        IsLoading = true;
        ErrorMessage = null;
        ChartData = [];
        SummaryBadgeText = string.Empty;

        try
        {
            DateOnly? desde = ParseDate(DesdeString);
            DateOnly? hasta = ParseDate(HastaString);
            DateOnly? periodoMes = ParseMonth(PeriodoMesString);
            Guid? profId = Guid.TryParse(ProfesionalIdString, out Guid p) ? p : null;
            AreaAtencion? area = Enum.TryParse<AreaAtencion>(AreaFilterString, out AreaAtencion a) ? a : null;
            MetodoPago? metodo = Enum.TryParse<MetodoPago>(MetodoPagoFilterString, out MetodoPago m) ? m : null;

            switch (SelectedReportCode)
            {
                case "R01":
                    R01Rows = await ReporteService.ObtenerReporte01Async(desde, hasta, profId, _actor);
                    ChartSeriesLabel = Localizer["Admin_Reports_ColCount"];
                    ChartData = R01Rows
                        .GroupBy(r => r.Odontologo)
                        .Select(g => new Dashboard.ChartDatum { Label = g.Key, Value = g.Sum(x => x.CantidadCitas) })
                        .ToList();
                    SummaryBadgeText = $"{Localizer["Admin_Dash_KpiScheduled"]}: {R01Rows.Sum(r => r.CantidadCitas)}";
                    break;

                case "R02":
                    R02Rows = await ReporteService.ObtenerReporte02Async(profId, _actor);
                    ChartSeriesLabel = Localizer["Admin_Dash_KpiCompleted"];
                    ChartData = R02Rows
                        .Select(r => new Dashboard.ChartDatum { Label = r.Odontologo, Value = r.TotalAtencionesRealizadas })
                        .ToList();
                    SummaryBadgeText = $"{Localizer["Admin_Dash_KpiCompleted"]}: {R02Rows.Sum(r => r.TotalAtencionesRealizadas)}";
                    break;

                case "R03":
                    R03Rows = await ReporteService.ObtenerReporte03Async(area, _actor);
                    ChartSeriesLabel = Localizer["Admin_Reports_ColRequests"];
                    ChartData = R03Rows
                        .Take(8)
                        .Select(r => new Dashboard.ChartDatum { Label = r.Servicio, Value = r.TotalSolicitudes })
                        .ToList();
                    SummaryBadgeText = $"{Localizer["Admin_Reports_ColRequests"]}: {R03Rows.Sum(r => r.TotalSolicitudes)}";
                    break;

                case "R04":
                    R04Rows = await ReporteService.ObtenerReporte04IngresosAsync(desde, hasta, metodo, _actor);
                    ChartSeriesLabel = Localizer["Admin_Dash_KpiIncomeBob"];
                    ChartData = R04Rows
                        .GroupBy(r => r.MetodoPago)
                        .Select(g => new Dashboard.ChartDatum { Label = LocalizePaymentMethod(g.Key), Value = g.Sum(x => x.TotalIngresos) })
                        .ToList();
                    SummaryBadgeText = $"Bs {R04Rows.Sum(r => r.TotalIngresos).ToString("N2", CultureInfo.CurrentCulture)}";
                    break;

                case "R05":
                    R05Rows = await ReporteService.ObtenerReporte05SaldosAsync(null, _actor);
                    ChartSeriesLabel = Localizer["Billing_RemainingBalance"];
                    ChartData = R05Rows
                        .Take(8)
                        .Select(r => new Dashboard.ChartDatum { Label = r.Paciente, Value = r.SaldoPendiente })
                        .ToList();
                    SummaryBadgeText = $"Bs {R05Rows.Sum(r => r.SaldoPendiente).ToString("N2", CultureInfo.CurrentCulture)}";
                    break;

                case "R06":
                    R06Rows = await ReporteService.ObtenerReporte06Async(desde, hasta, profId, _actor);
                    ChartSeriesLabel = Localizer["Admin_Reports_ColCount"];
                    ChartData = R06Rows
                        .GroupBy(r => r.Estado)
                        .Select(g => new Dashboard.ChartDatum { Label = g.Key, Value = g.Sum(x => x.Cantidad) })
                        .ToList();
                    SummaryBadgeText = $"{Localizer["Admin_Reports_ColCount"]}: {R06Rows.Sum(r => r.Cantidad)}";
                    break;

                case "R07":
                    R07Rows = await ReporteService.ObtenerReporte07InfantilesAsync(desde, hasta, profId, _actor);
                    ChartSeriesLabel = Localizer["Admin_Reports_ColPediatricVisits"];
                    ChartData = R07Rows
                        .GroupBy(r => r.Servicio)
                        .Select(g => new Dashboard.ChartDatum { Label = g.Key, Value = g.Sum(x => x.AtencionesInfantiles) })
                        .ToList();
                    SummaryBadgeText = $"{Localizer["Admin_Reports_ColPediatricVisits"]}: {R07Rows.Sum(r => r.AtencionesInfantiles)}";
                    break;

                case "R08":
                    R08Rows = await ReporteService.ObtenerReporte08CanalAsync(periodoMes, _actor);
                    ChartSeriesLabel = Localizer["Admin_Dash_KpiScheduled"];
                    ChartData = R08Rows
                        .GroupBy(r => r.CanalReserva)
                        .Select(g => new Dashboard.ChartDatum { Label = LocalizeChannel(g.Key), Value = g.Sum(x => x.TotalCitas) })
                        .ToList();
                    SummaryBadgeText = $"{Localizer["Admin_Dash_KpiScheduled"]}: {R08Rows.Sum(r => r.TotalCitas)}";
                    break;

                case "R10":
                    DateOnly today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-4)).DateTime);
                    DateOnly r10Desde = desde ?? new DateOnly(today.Year, today.Month, 1);
                    DateOnly r10Hasta = hasta ?? r10Desde.AddDays(DateTime.DaysInMonth(r10Desde.Year, r10Desde.Month) - 1);
                    R10Rows = await ReporteService.ObtenerReporte10OcupacionAsync(r10Desde, r10Hasta, _actor);
                    ChartSeriesLabel = Localizer["Admin_Reports_ColOccupancyPct"];
                    ChartData = R10Rows
                        .GroupBy(r => r.Odontologo)
                        .Select(g =>
                        {
                            decimal disp = g.Sum(x => x.MinutosDisponibles);
                            decimal res = g.Sum(x => x.MinutosReservados);
                            decimal pct = disp > 0m ? Math.Round(res * 100m / disp, 1) : 0m;
                            return new Dashboard.ChartDatum { Label = g.Key, Value = pct };
                        })
                        .ToList();
                    SummaryBadgeText = string.Format(CultureInfo.CurrentCulture, Localizer["Admin_Reports_RecordsCount"], R10Rows.Count);
                    break;
            }

            _chartVersion++;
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

    protected async Task ExportCurrentCsvAsync()
    {
        if (CurrentRowCount == 0)
        {
            return;
        }

        string csv = BuildCurrentCsv();
        string fileName = $"clinica_dental_{SelectedReportCode.ToLowerInvariant()}_{DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-4)):yyyyMMdd_HHmm}.csv";

        try
        {
            await JsRuntime.InvokeVoidAsync("clinicaFiles.downloadCsv", fileName, csv);
            ToastService.ShowSuccess(Localizer["Common_Success"], Localizer["Admin_Reports_CsvExportedSuccess"]);
        }
        catch (JSException)
        {
            ToastService.ShowError(Localizer["Common_Error"], Localizer["Admin_Reports_CsvExportError"]);
        }
        catch (InvalidOperationException)
        {
            ToastService.ShowError(Localizer["Common_Error"], Localizer["Admin_Reports_CsvExportError"]);
        }
    }

    protected string BuildCurrentCsv() => SelectedReportCode switch
    {
        "R01" => CsvExportHelper.BuildCsv(
            ["Fecha", "Odontologo", "Especialidad", "Estado", "CantidadCitas"],
            R01Rows.Select(r => (IReadOnlyList<object?>)[r.FechaLocal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), r.Odontologo, r.Especialidad, r.Estado, r.CantidadCitas])),
        "R02" => CsvExportHelper.BuildCsv(
            ["Odontologo", "Especialidad", "AtencionesRealizadas", "PacientesUnicos"],
            R02Rows.Select(r => (IReadOnlyList<object?>)[r.Odontologo, r.Especialidad, r.TotalAtencionesRealizadas, r.PacientesUnicosAtendidos])),
        "R03" => CsvExportHelper.BuildCsv(
            ["Codigo", "Servicio", "AreaAtencion", "PrecioBOB", "Solicitudes", "Finalizadas", "Canceladas"],
            R03Rows.Select(r => (IReadOnlyList<object?>)[r.Codigo, r.Servicio, r.AreaAtencion, r.PrecioReferencial, r.TotalSolicitudes, r.TotalFinalizadas, r.TotalCanceladas])),
        "R04" => CsvExportHelper.BuildCsv(
            ["Fecha", "PeriodoMes", "MetodoPago", "Moneda", "CantidadPagos", "TotalIngresos"],
            R04Rows.Select(r => (IReadOnlyList<object?>)[r.FechaLocal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), r.PeriodoMes.ToString("yyyy-MM", CultureInfo.InvariantCulture), r.MetodoPago, r.Moneda, r.CantidadPagos, r.TotalIngresos])),
        "R05" => CsvExportHelper.BuildCsv(
            ["NumeroCuenta", "CodigoPaciente", "Paciente", "Telefono", "TotalNeto", "TotalPagado", "SaldoPendiente", "Estado"],
            R05Rows.Select(r => (IReadOnlyList<object?>)[r.NumeroCuenta, r.CodigoPaciente, r.Paciente, r.Telefono, r.TotalNeto, r.TotalPagado, r.SaldoPendiente, r.Estado])),
        "R06" => CsvExportHelper.BuildCsv(
            ["Fecha", "Odontologo", "Estado", "Cantidad"],
            R06Rows.Select(r => (IReadOnlyList<object?>)[r.FechaLocal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), r.Odontologo, r.Estado, r.Cantidad])),
        "R07" => CsvExportHelper.BuildCsv(
            ["Fecha", "Odontologo", "Servicio", "AtencionesInfantiles", "PacientesUnicos"],
            R07Rows.Select(r => (IReadOnlyList<object?>)[r.FechaLocal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), r.Odontologo, r.Servicio, r.AtencionesInfantiles, r.PacientesInfantilesUnicos])),
        "R08" => CsvExportHelper.BuildCsv(
            ["PeriodoMes", "CanalReserva", "TotalCitas", "Finalizadas", "Canceladas"],
            R08Rows.Select(r => (IReadOnlyList<object?>)[r.PeriodoMes.ToString("yyyy-MM", CultureInfo.InvariantCulture), r.CanalReserva, r.TotalCitas, r.CitasFinalizadas, r.CitasCanceladas])),
        "R10" => CsvExportHelper.BuildCsv(
            ["Fecha", "Odontologo", "MinutosDisponibles", "MinutosReservados", "PorcentajeOcupacion"],
            R10Rows.Select(r => (IReadOnlyList<object?>)[r.Fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), r.Odontologo, r.MinutosDisponibles, r.MinutosReservados, r.PorcentajeOcupacion])),
        _ => string.Empty
    };

    protected string LocalizePaymentMethod(string code)
    {
        LocalizedString localized = Localizer[$"PaymentMethod_{code}"];
        return localized.ResourceNotFound ? code : localized.Value;
    }

    protected string LocalizeChannel(string code)
    {
        LocalizedString localized = Localizer[$"Channel_{code}"];
        return localized.ResourceNotFound ? code : localized.Value;
    }

    private static DateOnly? ParseDate(string raw) =>
        DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly d) ? d : null;

    private static DateOnly? ParseMonth(string raw) =>
        !string.IsNullOrWhiteSpace(raw)
        && DateOnly.TryParseExact(raw + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly d)
            ? d
            : null;
}
