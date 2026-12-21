using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Clinico;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.ReadModels;

namespace ClinicaDental.Application.Abstractions.Services;

public sealed record ExpedienteResumenDto(
    ExpedienteClinico Expediente,
    IReadOnlyList<ConsentimientoInformado> Consentimientos,
    IReadOnlyList<AtencionClinica> Atenciones,
    IReadOnlyList<PlanTratamiento> PlanesTratamiento,
    IReadOnlyList<Reporte09HistorialAtencionRow> LineaTiempo);

public sealed record ActualizarExpedienteRequest(
    string? GrupoSanguineo,
    string? AntecedentesMedicos,
    string? Alergias,
    string? MedicamentosActuales,
    string? AntecedentesOdontologicos,
    string? ObservacionesGenerales);

public sealed record RegistrarConsentimientoRequest(
    Guid PacienteId,
    string TipoProcedimiento,
    string DetalleAutorizacion,
    bool Autorizado = true,
    Guid? CitaId = null,
    Guid? TutorId = null,
    string? Observaciones = null);

public sealed record DiagnosticoInputDto(
    string Descripcion,
    string? CodigoCie = null,
    TipoDiagnostico Tipo = TipoDiagnostico.Definitivo,
    SeveridadDiagnostico? Severidad = null,
    short? PiezaDentalFdi = null);

public sealed record ProcedimientoInputDto(
    Guid ServicioId,
    short? PiezaDentalFdi = null,
    int Cantidad = 1,
    EstadoProcedimiento Estado = EstadoProcedimiento.Planificado,
    string? NotasClinicas = null);

public sealed record PlanTratamientoInputDto(
    string Titulo,
    string? Descripcion = null,
    DateOnly? FechaFinEstimada = null,
    IReadOnlyList<ProcedimientoInputDto>? Procedimientos = null);

public sealed record RegistrarAtencionRequest(
    Guid PacienteId,
    string MotivoConsulta,
    string EvaluacionClinica,
    Guid? CitaId = null,
    string? EvolucionObservaciones = null,
    string? IndicacionesPaciente = null,
    DateOnly? FechaProximaCitaSugerida = null,
    IReadOnlyList<DiagnosticoInputDto>? Diagnosticos = null,
    PlanTratamientoInputDto? PlanTratamiento = null,
    string? NotaEvolucionAdicional = null,
    bool FinalizarCita = false);

public sealed record RegistrarEvolucionRequest(
    Guid PacienteId,
    string NotaEvolucion,
    string? Indicaciones = null,
    Guid? AtencionId = null);

public interface IClinicoService
{
    Task<IReadOnlyList<Paciente>> ObtenerPacientesAutorizadosAsync(
        string? busqueda,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<ExpedienteResumenDto> ObtenerExpedienteCompletoAsync(
        Guid pacienteId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<ExpedienteClinico> ActualizarAntecedentesExpedienteAsync(
        Guid pacienteId,
        ActualizarExpedienteRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<ConsentimientoInformado> RegistrarConsentimientoAsync(
        RegistrarConsentimientoRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<AtencionClinica> RegistrarAtencionAsync(
        RegistrarAtencionRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<EvolucionClinica> RegistrarEvolucionAsync(
        RegistrarEvolucionRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);
}
