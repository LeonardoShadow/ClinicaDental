using ClinicaDental.Domain.Entities.Seguridad;

namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class Tutor
{
    public Guid Id { get; set; }
    public Guid? UsuarioId { get; set; }
    public Guid? PacienteId { get; set; }
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string DocumentoIdentidad { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Direccion { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public CuentaUsuario? Usuario { get; set; }
    public Paciente? PacientePropio { get; set; }
    public ICollection<PacienteTutor> PacienteTutores { get; } = [];

    public string NombreCompleto => $"{Nombres} {Apellidos}".Trim();
}
