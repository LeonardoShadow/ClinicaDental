using ClinicaDental.Domain.Common;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Application.Abstractions.Security;

public sealed record LoginRequest(
    string Email,
    string Password,
    RolCodigo? PreferredRole = null);

public sealed record RegisterPacienteRequest(
    string Email,
    string Password,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string? Telefono = null,
    string? DocumentoIdentidad = null,
    string? IdiomaPreferido = null);

public sealed record AuthUserSession(
    Guid UsuarioId,
    string Email,
    string NombreMostrar,
    RolCodigo RolActivo,
    IReadOnlyList<RolCodigo> RolesAsignados,
    string IdiomaPreferido);

public interface IAuthService
{
    Task<OperationResult<AuthUserSession>> LoginAsync(
        LoginRequest request,
        AuditContext auditContext,
        CancellationToken cancellationToken = default);

    Task<OperationResult<AuthUserSession>> RegisterPacienteAsync(
        RegisterPacienteRequest request,
        AuditContext auditContext,
        CancellationToken cancellationToken = default);

    Task<OperationResult<AuthUserSession>> SwitchActiveRoleAsync(
        Guid usuarioId,
        RolCodigo targetRole,
        AuditContext auditContext,
        CancellationToken cancellationToken = default);

    Task<OperationResult> UpdatePreferredLanguageAsync(
        Guid usuarioId,
        string cultureCode,
        AuditContext auditContext,
        CancellationToken cancellationToken = default);

    Task LogoutAsync(
        Guid usuarioId,
        string? activeRole,
        AuditContext auditContext,
        CancellationToken cancellationToken = default);
}
