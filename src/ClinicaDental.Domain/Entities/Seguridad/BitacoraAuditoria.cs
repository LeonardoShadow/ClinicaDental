using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Seguridad;

public sealed class BitacoraAuditoria
{
    public long Id { get; set; }
    public Guid? UsuarioId { get; set; }
    public string? RolActivo { get; set; }
    public AccionAuditoria Accion { get; set; }
    public string EsquemaOrigen { get; set; } = string.Empty;
    public string Entidad { get; set; } = string.Empty;
    public string? RegistroId { get; set; }
    public string? ColumnasModificadas { get; set; }
    public string? ValoresAnteriores { get; set; }
    public string? ValoresNuevos { get; set; }
    public Guid? CorrelacionId { get; set; }
    public string? IpOrigen { get; set; }
    public string? UserAgent { get; set; }
    public string? Descripcion { get; set; }
    public DateTimeOffset OcurridoEn { get; set; }

    public CuentaUsuario? Usuario { get; set; }
}
