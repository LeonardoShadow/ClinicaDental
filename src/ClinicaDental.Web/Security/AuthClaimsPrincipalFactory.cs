using System.Security.Claims;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Common;
using ClinicaDental.Application.Security;
using ClinicaDental.Domain.Enums;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ClinicaDental.Web.Security;

public static class AuthClaimsPrincipalFactory
{
    public static ClaimsPrincipal CreatePrincipal(AuthUserSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        string activeRoleDb = session.RolActivo.ToDbValue();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, session.UsuarioId.ToString()),
            new(ClaimTypes.Email, session.Email),
            new(ClaimTypes.Name, session.NombreMostrar),
            new(AuthClaimTypes.DisplayName, session.NombreMostrar),
            new(AuthClaimTypes.ActiveRole, activeRoleDb),
            // ClaimTypes.Role contiene EXCLUSIVAMENTE el rol activo (defensa en profundidad RN-08).
            new(ClaimTypes.Role, activeRoleDb),
            new(AuthClaimTypes.PreferredLanguage, session.IdiomaPreferido)
        };

        foreach (RolCodigo role in session.RolesAsignados.Distinct())
        {
            claims.Add(new Claim(AuthClaimTypes.AssignedRole, role.ToDbValue()));
        }

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme,
            ClaimTypes.Name,
            ClaimTypes.Role);

        return new ClaimsPrincipal(identity);
    }

    public static Guid? GetUsuarioId(this ClaimsPrincipal? principal)
    {
        string? raw = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out Guid id) ? id : null;
    }

    public static RolCodigo? GetActiveRole(this ClaimsPrincipal? principal)
    {
        string? raw = principal?.FindFirstValue(AuthClaimTypes.ActiveRole);
        return TryParseRoleDbValue(raw, out RolCodigo role) ? role : null;
    }

    public static string? GetActiveRoleDbValue(this ClaimsPrincipal? principal) =>
        principal?.FindFirstValue(AuthClaimTypes.ActiveRole);

    public static IReadOnlyList<RolCodigo> GetAssignedRoles(this ClaimsPrincipal? principal)
    {
        if (principal is null)
        {
            return [];
        }

        var roles = new List<RolCodigo>();
        foreach (Claim claim in principal.FindAll(AuthClaimTypes.AssignedRole))
        {
            if (TryParseRoleDbValue(claim.Value, out RolCodigo role) && !roles.Contains(role))
            {
                roles.Add(role);
            }
        }

        return roles;
    }

    public static bool HasMultipleRoles(this ClaimsPrincipal? principal) =>
        GetAssignedRoles(principal).Count > 1;

    public static ActorContexto? ToActorContexto(this ClaimsPrincipal? principal)
    {
        Guid? usuarioId = principal.GetUsuarioId();
        string? activeRole = principal.GetActiveRoleDbValue();

        if (!usuarioId.HasValue || string.IsNullOrWhiteSpace(activeRole))
        {
            return null;
        }

        return new ActorContexto(usuarioId.Value, activeRole);
    }

    public static bool TryParseRoleDbValue(string? value, out RolCodigo role)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            role = default;
            return false;
        }

        switch (value.Trim().ToUpperInvariant())
        {
            case "PACIENTE":
                role = RolCodigo.Paciente;
                return true;
            case "SECRETARIA":
                role = RolCodigo.Secretaria;
                return true;
            case "ODONTOLOGO":
                role = RolCodigo.Odontologo;
                return true;
            case "ADMINISTRADOR":
                role = RolCodigo.Administrador;
                return true;
            default:
                role = default;
                return false;
        }
    }
}
