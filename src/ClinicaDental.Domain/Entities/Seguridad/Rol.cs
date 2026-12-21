using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Seguridad;

public sealed class Rol
{
    public short Id { get; set; }
    public RolCodigo Codigo { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool PermiteAccesoClinico { get; set; }
    public bool Activo { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<RolPermiso> RolPermisos { get; } = [];
    public ICollection<UsuarioRol> UsuarioRoles { get; } = [];
}
