using System.Globalization;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.Validators;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using PacienteEntity = ClinicaDental.Domain.Entities.Operacion.Paciente;

namespace ClinicaDental.Web.Components.Pages.Odontologo;

public partial class RegistrarAtencion : ComponentBase
{
    protected sealed class DiagnosticoRowModel
    {
        public string? CodigoCie { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public short? PiezaFdi { get; set; }
        public TipoDiagnostico Tipo { get; set; } = TipoDiagnostico.Definitivo;
        public SeveridadDiagnostico? Severidad { get; set; }
    }

    protected sealed class ProcedimientoRowModel
    {
        public Guid ServicioId { get; set; }
        public short? PiezaFdi { get; set; }
        public int Cantidad { get; set; } = 1;
        public EstadoProcedimiento Estado { get; set; } = EstadoProcedimiento.Planificado;
        public string? NotasClinicas { get; set; }
    }

    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Parameter]
    public Guid? PacienteId { get; set; }

    [Parameter]
    public Guid? CitaId { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IClinicoService ClinicoService { get; set; } = default!;

    [Inject]
    private ICitaService CitaService { get; set; } = default!;

    [Inject]
    private IPacienteService PacienteService { get; set; } = default!;

    [Inject]
    private IPortalPublicoService PortalPublicoService { get; set; } = default!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected bool IsSaving { get; private set; }
    protected bool AccessDenied { get; private set; }
    protected string? ErrorMessage { get; private set; }

    protected Guid ResolvedPacienteId { get; private set; }
    protected PacienteEntity? Paciente { get; private set; }
    protected Cita? CitaActual { get; private set; }
    protected IReadOnlyList<ServicioOdontologico> Servicios { get; private set; } = [];

    protected string MotivoConsulta { get; set; } = string.Empty;
    protected string EvaluacionClinica { get; set; } = string.Empty;
    protected string EvolucionObservaciones { get; set; } = string.Empty;
    protected string IndicacionesPaciente { get; set; } = string.Empty;
    protected DateOnly? FechaProximaCitaSugerida { get; private set; }
    protected string NotaEvolucionAdicional { get; set; } = string.Empty;
    protected bool FinalizarCita { get; set; } = true;

    protected List<DiagnosticoRowModel> Diagnosticos { get; } = [];
    protected bool IncluirPlanTratamiento { get; set; }
    protected string PlanTitulo { get; set; } = string.Empty;
    protected string PlanDescripcion { get; set; } = string.Empty;
    protected List<ProcedimientoRowModel> Procedimientos { get; } = [];

    private ActorContexto? _actor;

    protected string ProximaCitaString =>
        FechaProximaCitaSugerida?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

    protected override async Task OnParametersSetAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState authState = await AuthenticationStateTask;
            _actor = authState.User.ToActorContexto();
        }

        await LoadContextAsync();
    }

    protected void HandleProximaCitaChanged(ChangeEventArgs args)
    {
        string? raw = args.Value?.ToString();
        FechaProximaCitaSugerida = DateOnly.TryParseExact(
            raw,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateOnly parsed)
            ? parsed
            : null;
    }

    protected void AddDiagnosticoRow() => Diagnosticos.Add(new DiagnosticoRowModel());

    protected void RemoveDiagnosticoRow(int index)
    {
        if (index >= 0 && index < Diagnosticos.Count)
        {
            Diagnosticos.RemoveAt(index);
        }
    }

    protected void AddProcedimientoRow() => Procedimientos.Add(new ProcedimientoRowModel());

    protected void RemoveProcedimientoRow(int index)
    {
        if (index >= 0 && index < Procedimientos.Count)
        {
            Procedimientos.RemoveAt(index);
        }
    }

    protected static bool IsFdiValid(short? piezaFdi) => PiezaFdiValidator.EsValidaONula(piezaFdi);

    protected async Task SubmitAtencionAsync()
    {
        if (_actor is null || ResolvedPacienteId == Guid.Empty)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(MotivoConsulta) || string.IsNullOrWhiteSpace(EvaluacionClinica))
        {
            ErrorMessage = Localizer["Clin_Attention_RequiredFields"];
            return;
        }

        if (Diagnosticos.Any(d => !IsFdiValid(d.PiezaFdi))
            || (IncluirPlanTratamiento && Procedimientos.Any(p => !IsFdiValid(p.PiezaFdi))))
        {
            ErrorMessage = Localizer["Clin_Attention_InvalidFdi"];
            return;
        }

        IsSaving = true;
        ErrorMessage = null;

        try
        {
            List<DiagnosticoInputDto> diagDtos = Diagnosticos
                .Where(d => !string.IsNullOrWhiteSpace(d.Descripcion))
                .Select(d => new DiagnosticoInputDto(
                    Descripcion: d.Descripcion.Trim(),
                    CodigoCie: string.IsNullOrWhiteSpace(d.CodigoCie) ? null : d.CodigoCie.Trim(),
                    Tipo: d.Tipo,
                    Severidad: d.Severidad,
                    PiezaDentalFdi: d.PiezaFdi))
                .ToList();

            PlanTratamientoInputDto? planDto = null;
            if (IncluirPlanTratamiento)
            {
                if (string.IsNullOrWhiteSpace(PlanTitulo))
                {
                    ErrorMessage = Localizer["Clin_Attention_PlanTitleRequired"];
                    return;
                }

                List<ProcedimientoInputDto> procDtos = Procedimientos
                    .Where(p => p.ServicioId != Guid.Empty)
                    .Select(p => new ProcedimientoInputDto(
                        ServicioId: p.ServicioId,
                        PiezaDentalFdi: p.PiezaFdi,
                        Cantidad: Math.Max(1, p.Cantidad),
                        Estado: p.Estado,
                        NotasClinicas: p.NotasClinicas))
                    .ToList();

                planDto = new PlanTratamientoInputDto(
                    Titulo: PlanTitulo.Trim(),
                    Descripcion: string.IsNullOrWhiteSpace(PlanDescripcion) ? null : PlanDescripcion.Trim(),
                    Procedimientos: procDtos);
            }

            await ClinicoService.RegistrarAtencionAsync(
                new RegistrarAtencionRequest(
                    PacienteId: ResolvedPacienteId,
                    MotivoConsulta: MotivoConsulta.Trim(),
                    EvaluacionClinica: EvaluacionClinica.Trim(),
                    CitaId: CitaId,
                    EvolucionObservaciones: string.IsNullOrWhiteSpace(EvolucionObservaciones) ? null : EvolucionObservaciones.Trim(),
                    IndicacionesPaciente: string.IsNullOrWhiteSpace(IndicacionesPaciente) ? null : IndicacionesPaciente.Trim(),
                    FechaProximaCitaSugerida: FechaProximaCitaSugerida,
                    Diagnosticos: diagDtos,
                    PlanTratamiento: planDto,
                    NotaEvolucionAdicional: string.IsNullOrWhiteSpace(NotaEvolucionAdicional) ? null : NotaEvolucionAdicional.Trim(),
                    FinalizarCita: CitaId.HasValue && FinalizarCita),
                _actor);

            ToastService.ShowSuccess(Localizer["Clin_Attention_Title"], Localizer["Clin_Attention_SavedSuccess"]);
            NavigationManager.NavigateTo($"/clinico/expediente/{ResolvedPacienteId}");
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
            IsSaving = false;
        }
    }

    private async Task LoadContextAsync()
    {
        if (_actor is null)
        {
            AccessDenied = true;
            IsLoading = false;
            return;
        }

        IsLoading = true;
        AccessDenied = false;
        ErrorMessage = null;

        try
        {
            if (CitaId.HasValue && CitaId.Value != Guid.Empty)
            {
                CitaActual = await CitaService.ObtenerPorIdAsync(CitaId.Value, _actor);
                ResolvedPacienteId = CitaActual.PacienteId;
                if (string.IsNullOrWhiteSpace(MotivoConsulta) && !string.IsNullOrWhiteSpace(CitaActual.MotivoConsultaInicial))
                {
                    MotivoConsulta = CitaActual.MotivoConsultaInicial;
                }
            }
            else if (PacienteId.HasValue && PacienteId.Value != Guid.Empty)
            {
                ResolvedPacienteId = PacienteId.Value;
            }
            else
            {
                AccessDenied = true;
                return;
            }

            // Verifica acceso clínico RN-08 desde el primer momento
            await ClinicoService.ObtenerExpedienteCompletoAsync(ResolvedPacienteId, _actor);
            Paciente = await PacienteService.ObtenerPacienteAutorizadoAsync(ResolvedPacienteId, _actor);
            Servicios = await PortalPublicoService.ObtenerServiciosPublicosAsync();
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
}
