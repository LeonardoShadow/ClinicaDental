using ClinicaDental.Domain.Entities.Seguridad;

namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class Empleado
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string DocumentoIdentidad { get; set; } = string.Empty;
    public string Cargo { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Direccion { get; set; }
    public DateOnly FechaIngreso { get; set; }
    public DateOnly? FechaBaja { get; set; }
    public bool Activo { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public CuentaUsuario? Usuario { get; set; }
    public Profesional? Profesional { get; set; }

    public string NombreCompleto => $"{Nombres} {Apellidos}".Trim();
}
