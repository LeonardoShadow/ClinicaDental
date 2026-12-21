namespace ClinicaDental.Domain.Entities.Seguridad;

public sealed class UsuarioRol
{
    public Guid UsuarioId { get; set; }
    public short RolId { get; set; }
    public DateTimeOffset AsignadoEn { get; set; }
    public Guid? AsignadoPor { get; set; }

    public CuentaUsuario? Usuario { get; set; }
    public Rol? Rol { get; set; }
    public CuentaUsuario? AsignadoPorUsuario { get; set; }
}
