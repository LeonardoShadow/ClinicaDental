namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class ProfesionalServicio
{
    public Guid ProfesionalId { get; set; }
    public Guid ServicioId { get; set; }
    public decimal? PrecioPersonalizado { get; set; }
    public bool Habilitado { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    public Profesional? Profesional { get; set; }
    public ServicioOdontologico? Servicio { get; set; }
}
