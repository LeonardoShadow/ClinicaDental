namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class ProfesionalEspecialidad
{
    public Guid ProfesionalId { get; set; }
    public short EspecialidadId { get; set; }
    public bool Activo { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    public Profesional? Profesional { get; set; }
    public Especialidad? Especialidad { get; set; }
}
