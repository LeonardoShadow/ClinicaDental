namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class Especialidad
{
    public short Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public bool EsPediatrica { get; set; }
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<Profesional> ProfesionalesPrincipales { get; } = [];
    public ICollection<ProfesionalEspecialidad> ProfesionalEspecialidades { get; } = [];
}
