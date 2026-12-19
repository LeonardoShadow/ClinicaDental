using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class Paciente
{
    public Guid Id { get; set; }
    public Guid? UsuarioId { get; set; }
    public string CodigoPaciente { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string? DocumentoIdentidad { get; set; }
    public DateOnly FechaNacimiento { get; set; }
    public SexoPaciente? Sexo { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public string? Direccion { get; set; }
    public string? ContactoEmergenciaNombre { get; set; }
    public string? ContactoEmergenciaTelefono { get; set; }
    public bool EsMenor { get; set; }
    public bool Activo { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public CuentaUsuario? Usuario { get; set; }
    public ICollection<PacienteTutor> PacienteTutores { get; } = [];
    public ICollection<Cita> Citas { get; } = [];
    public ICollection<CuentaCobro> CuentasCobro { get; } = [];

    public string NombreCompleto => $"{Nombres} {Apellidos}".Trim();
}
