using ClinicaDental.Domain.Entities.Clinico;

namespace ClinicaDental.Application.Abstractions.Persistence;

public interface IClinicoRepository
{
    Task<bool> ProfesionalTieneAccesoAsync(
        Guid profesionalId,
        Guid pacienteId,
        CancellationToken cancellationToken = default);
    Task<ExpedienteClinico?> GetExpedienteByPacienteIdAsync(
        Guid pacienteId,
        CancellationToken cancellationToken = default);
    Task<ExpedienteClinico?> GetExpedienteByIdAsync(
        Guid expedienteId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AtencionClinica>> GetAtencionesPorExpedienteAsync(
        Guid expedienteId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConsentimientoInformado>> GetConsentimientosPorExpedienteAsync(
        Guid expedienteId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlanTratamiento>> GetPlanesPorExpedienteAsync(
        Guid expedienteId,
        CancellationToken cancellationToken = default);
    Task<ExpedienteClinico> AddExpedienteAsync(ExpedienteClinico expediente, CancellationToken cancellationToken = default);
    Task UpdateExpedienteAsync(ExpedienteClinico expediente, CancellationToken cancellationToken = default);
    Task<ConsentimientoInformado> AddConsentimientoAsync(
        ConsentimientoInformado consentimiento,
        CancellationToken cancellationToken = default);
    Task<AtencionClinica> AddAtencionAsync(AtencionClinica atencion, CancellationToken cancellationToken = default);
    Task<Diagnostico> AddDiagnosticoAsync(Diagnostico diagnostico, CancellationToken cancellationToken = default);
    Task<PlanTratamiento> AddPlanTratamientoAsync(PlanTratamiento plan, CancellationToken cancellationToken = default);
    Task<ProcedimientoClinico> AddProcedimientoAsync(
        ProcedimientoClinico procedimiento,
        CancellationToken cancellationToken = default);
    Task<EvolucionClinica> AddEvolucionAsync(EvolucionClinica evolucion, CancellationToken cancellationToken = default);
    Task<AccesoClinicoAutorizado> AddAccesoAutorizadoAsync(
        AccesoClinicoAutorizado acceso,
        CancellationToken cancellationToken = default);
}
