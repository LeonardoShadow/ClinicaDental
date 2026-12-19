using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Seguridad;

public sealed class Permiso
{
    public short Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public ModuloPermiso Modulo { get; set; }
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<RolPermiso> RolPermisos { get; } = [];
}
