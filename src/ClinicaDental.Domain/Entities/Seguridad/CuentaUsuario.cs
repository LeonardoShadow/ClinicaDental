namespace ClinicaDental.Domain.Entities.Seguridad;

public sealed class CuentaUsuario
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string NombreMostrar { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string IdiomaPreferido { get; set; } = "es";
    public bool EmailVerificado { get; set; }
    public bool DebeCambiarPassword { get; set; }
    public bool Activo { get; set; } = true;
    public short IntentosFallidos { get; set; }
    public DateTimeOffset? BloqueadoHasta { get; set; }
    public DateTimeOffset? UltimoAccesoEn { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ICollection<UsuarioRol> UsuarioRoles { get; } = [];
}
