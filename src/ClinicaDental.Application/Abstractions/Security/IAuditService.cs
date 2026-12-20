using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Application.Abstractions.Security;

public sealed record AuditContext(
    Guid? UsuarioId = null,
    string? RolActivo = null,
    string? IpOrigen = null,
    string? UserAgent = null,
    Guid? CorrelacionId = null);

public sealed record AuditEntryRequest(
    AccionAuditoria Accion,
    string EsquemaOrigen,
    string Entidad,
    string? RegistroId = null,
    string? ColumnasModificadas = null,
    string? ValoresAnteriores = null,
    string? ValoresNuevos = null,
    string? Descripcion = null);

public interface IAuditService
{
    /// <summary>
    /// Registra un evento inmutable en seguridad.bitacora_auditoria aplicando RN-13 (cero fuga clínica).
    /// </summary>
    Task<BitacoraAuditoria> LogAsync(
        AuditEntryRequest request,
        AuditContext context,
        CancellationToken cancellationToken = default);
}
