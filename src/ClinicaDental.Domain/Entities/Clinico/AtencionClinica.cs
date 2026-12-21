using ClinicaDental.Domain.Entities.Operacion;

namespace ClinicaDental.Domain.Entities.Clinico;

public sealed class AtencionClinica
{
    public Guid Id { get; set; }
    public Guid ExpedienteId { get; set; }
    public Guid? CitaId { get; set; }
    public Guid ProfesionalId { get; set; }
    public DateTimeOffset FechaAtencion { get; set; }
    public string MotivoConsulta { get; set; } = string.Empty;
    public string EvaluacionClinica { get; set; } = string.Empty;
    public string? EvolucionObservaciones { get; set; }
    public string? IndicacionesPaciente { get; set; }
    public DateOnly? FechaProximaCitaSugerida { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ExpedienteClinico? Expediente { get; set; }
    public Cita? Cita { get; set; }
    public Profesional? Profesional { get; set; }
    public ICollection<Diagnostico> Diagnosticos { get; } = [];
    public ICollection<ProcedimientoClinico> Procedimientos { get; } = [];
    public ICollection<EvolucionClinica> Evoluciones { get; } = [];
}
