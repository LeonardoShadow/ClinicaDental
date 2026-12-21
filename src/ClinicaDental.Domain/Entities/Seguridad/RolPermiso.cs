namespace ClinicaDental.Domain.Entities.Seguridad;

public sealed class RolPermiso
{
    public short RolId { get; set; }
    public short PermisoId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Rol? Rol { get; set; }
    public Permiso? Permiso { get; set; }
}
