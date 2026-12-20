using System.Globalization;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using PacienteEntity = ClinicaDental.Domain.Entities.Operacion.Paciente;

namespace ClinicaDental.Web.Components.Pages.Odontologo;

public partial class ReporteHistorialClinico : ComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [SupplyParameterFromQuery(Name = "pacienteId")]
    public Guid? QueryPacienteId { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IReporteService ReporteService { get; set; } = default!;

    [Inject]
    private IPacienteService PacienteService { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    protected bool IsLoading { get; private set; }
    protected bool IsSearching { get; private set; }
    protected bool HasLoaded { get; private set; }
    protected bool AccessDenied { get; private set; }
    protected string? ErrorMessage { get; private set; }

    protected string SearchTerm { get; set; } = string.Empty;
    protected string SelectedPacienteIdString { get; set; } = string.Empty;
    protected IReadOnlyList<PacienteEntity> Pacientes { get; private set; } = [];
    protected IReadOnlyList<Reporte09HistorialAtencionRow> Rows { get; private set; } = [];

    private ActorContexto? _actor;

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState state = await AuthenticationStateTask;
            _actor = state.User.ToActorContexto();
        }

        await SearchPatientsAsync();

        if (QueryPacienteId.HasValue && QueryPacienteId.Value != Guid.Empty)
        {
            SelectedPacienteIdString = QueryPacienteId.Value.ToString();
            await LoadHistoryAsync();
        }
    }

    protected async Task SearchPatientsAsync()
    {
        if (_actor is null)
        {
            return;
        }

        IsSearching = true;
        ErrorMessage = null;

        try
        {
            Pacientes = await PacienteService.BuscarPacientesAsync(
                string.IsNullOrWhiteSpace(SearchTerm) ? null : SearchTerm.Trim(),
                null,
                50,
                _actor);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsSearching = false;
        }
    }

    protected async Task LoadHistoryAsync()
    {
        if (_actor is null || !Guid.TryParse(SelectedPacienteIdString, out Guid pacienteId))
        {
            return;
        }

        IsLoading = true;
        HasLoaded = false;
        AccessDenied = false;
        ErrorMessage = null;
        Rows = [];

        try
        {
            Rows = await ReporteService.ObtenerReporte09HistorialClinicoAsync(pacienteId, _actor);
            HasLoaded = true;
        }
        catch (AccesoClinicoDenegadoException ex)
        {
            AccessDenied = true;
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

    protected async Task ExportCsvAsync()
    {
        if (Rows.Count == 0)
        {
            return;
        }

        string csv = CsvExportHelper.BuildCsv(
            ["FechaAtencion", "NumeroExpediente", "Paciente", "Odontologo", "MotivoConsulta", "EvaluacionClinica", "Diagnosticos", "Procedimientos", "ProximaCita"],
            Rows.Select(r => (IReadOnlyList<object?>)
            [
                r.FechaAtencion.ToOffset(TimeSpan.FromHours(-4)).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                r.NumeroExpediente,
                r.Paciente,
                r.Odontologo,
                r.MotivoConsulta,
                r.EvaluacionClinica,
                r.DiagnosticosResumen,
                r.ProcedimientosResumen,
                r.FechaProximaCitaSugerida?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            ]));

        try
        {
            await JsRuntime.InvokeVoidAsync("clinicaFiles.downloadCsv", "clinica_dental_r09_historial_clinico.csv", csv);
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

    protected async Task PrintAsync()
    {
        try
        {
            await JsRuntime.InvokeVoidAsync("window.print");
        }
        catch (JSException)
        {
            // No disponible fuera de navegador real.
        }
        catch (InvalidOperationException)
        {
            // No disponible durante prerender.
        }
    }
}
