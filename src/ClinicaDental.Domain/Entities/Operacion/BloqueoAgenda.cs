using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class BloqueoAgenda
{
    public Guid Id { get; set; }
    public Guid? ProfesionalId { get; set; }
    public TipoBloqueo TipoBloqueo { get; set; }
    public DateTimeOffset FechaHoraInicio { get; set; }
    public DateTimeOffset FechaHoraFin { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public Profesional? Profesional { get; set; }
}
