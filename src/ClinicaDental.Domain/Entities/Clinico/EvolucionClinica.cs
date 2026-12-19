using ClinicaDental.Domain.Entities.Operacion;

namespace ClinicaDental.Domain.Entities.Clinico;

public sealed class EvolucionClinica
{
    public Guid Id { get; set; }
    public Guid ExpedienteId { get; set; }
    public Guid? AtencionId { get; set; }
    public Guid ProfesionalId { get; set; }
    public DateTimeOffset FechaEvolucion { get; set; }
    public string NotaEvolucion { get; set; } = string.Empty;
    public string? Indicaciones { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ExpedienteClinico? Expediente { get; set; }
    public AtencionClinica? Atencion { get; set; }
    public Profesional? Profesional { get; set; }
}
