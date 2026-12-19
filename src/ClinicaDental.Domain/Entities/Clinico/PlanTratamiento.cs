using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Clinico;

public sealed class PlanTratamiento
{
    public Guid Id { get; set; }
    public Guid ExpedienteId { get; set; }
    public Guid? AtencionOrigenId { get; set; }
    public Guid ProfesionalId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public EstadoPlanTratamiento Estado { get; set; } = EstadoPlanTratamiento.Planificado;
    public DateOnly FechaInicio { get; set; }
    public DateOnly? FechaFinEstimada { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ExpedienteClinico? Expediente { get; set; }
    public AtencionClinica? AtencionOrigen { get; set; }
    public Profesional? Profesional { get; set; }
    public ICollection<ProcedimientoClinico> Procedimientos { get; } = [];
}
