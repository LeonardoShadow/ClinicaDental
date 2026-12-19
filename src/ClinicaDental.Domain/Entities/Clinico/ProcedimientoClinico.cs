using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Clinico;

public sealed class ProcedimientoClinico
{
    public Guid Id { get; set; }
    public Guid PlanTratamientoId { get; set; }
    public Guid? AtencionId { get; set; }
    public Guid ServicioId { get; set; }
    public Guid ProfesionalId { get; set; }
    public short? PiezaDentalFdi { get; set; }
    public int Cantidad { get; set; } = 1;
    public EstadoProcedimiento Estado { get; set; } = EstadoProcedimiento.Planificado;
    public string? NotasClinicas { get; set; }
    public DateTimeOffset? FechaRealizacion { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public PlanTratamiento? PlanTratamiento { get; set; }
    public AtencionClinica? Atencion { get; set; }
    public ServicioOdontologico? Servicio { get; set; }
    public Profesional? Profesional { get; set; }
}
