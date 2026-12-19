using ClinicaDental.Domain.Entities.Operacion;

namespace ClinicaDental.Domain.Entities.Clinico;

public sealed class ConsentimientoInformado
{
    public Guid Id { get; set; }
    public Guid ExpedienteId { get; set; }
    public Guid? CitaId { get; set; }
    public Guid? TutorId { get; set; }
    public Guid ProfesionalId { get; set; }
    public string TipoProcedimiento { get; set; } = string.Empty;
    public string DetalleAutorizacion { get; set; } = string.Empty;
    public bool Autorizado { get; set; } = true;
    public DateTimeOffset FechaAutorizacion { get; set; }
    public DateTimeOffset? RevocadoEn { get; set; }
    public string? MotivoRevocacion { get; set; }
    public string? Observaciones { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ExpedienteClinico? Expediente { get; set; }
    public Cita? Cita { get; set; }
    public Tutor? Tutor { get; set; }
    public Profesional? Profesional { get; set; }
}
