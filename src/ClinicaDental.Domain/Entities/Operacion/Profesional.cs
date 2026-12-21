using System.Diagnostics.CodeAnalysis;

namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class Profesional
{
    public Guid Id { get; set; }
    public Guid EmpleadoId { get; set; }
    public short EspecialidadPrincipalId { get; set; }
    public string MatriculaProfesional { get; set; } = string.Empty;
    public string? Biografia { get; set; }

    [SuppressMessage("Design", "CA1056:URI-like properties should not be strings", Justification = "Mapeo directo EF Core a columna VARCHAR(500) foto_url en PostgreSQL.")]
    public string? FotoUrl { get; set; }

    public string? ColorAgenda { get; set; }
    public bool VisiblePortal { get; set; } = true;
    public bool Activo { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public Empleado? Empleado { get; set; }
    public Especialidad? EspecialidadPrincipal { get; set; }
    public ICollection<ProfesionalEspecialidad> EspecialidadesSecundarias { get; } = [];
    public ICollection<ProfesionalServicio> ProfesionalServicios { get; } = [];
    public ICollection<HorarioLaboral> HorariosLaborales { get; } = [];
    public ICollection<BloqueoAgenda> BloqueosAgenda { get; } = [];
}
