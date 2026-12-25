using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Application.Security;

public static class AuthClaimTypes
{
    public const string ActiveRole = "active_role";
    public const string AssignedRole = "assigned_role";
    public const string PreferredLanguage = "preferred_language";
    public const string DisplayName = "display_name";
}

public static class AuthorizationPolicies
{
    public const string RequirePacienteActivo = "RequirePacienteActivo";
    public const string RequireSecretariaActiva = "RequireSecretariaActiva";
    public const string RequireOdontologoActivo = "RequireOdontologoActivo";
    public const string RequireAdminActivo = "RequireAdminActivo";
    public const string RequireCajaActiva = "RequireCajaActiva";
    public const string RequirePersonalInterno = "RequirePersonalInterno";
}

public static class SupportedCultures
{
    public const string Spanish = "es";
    public const string English = "en";
    public const string Portuguese = "pt";
    public const string German = "de";

    public static readonly IReadOnlyList<string> All = [Spanish, English, Portuguese, German];

    public static bool IsSupported(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return false;
        }

        string prefix = ExtractLanguagePrefix(culture);
        return prefix is Spanish or English or Portuguese or German;
    }

    public static string NormalizeOrDefault(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return Spanish;
        }

        string prefix = ExtractLanguagePrefix(culture);
        return prefix switch
        {
            English => English,
            Portuguese => Portuguese,
            German => German,
            _ => Spanish
        };
    }

    public static string GetDefaultHomeRoute(RolCodigo activeRole) => activeRole switch
    {
        RolCodigo.Paciente => "/paciente/citas",
        RolCodigo.Secretaria => "/recepcion/agenda",
        RolCodigo.Odontologo => "/clinico/agenda",
        RolCodigo.Administrador => "/admin/dashboard",
        _ => "/"
    };

    private static string ExtractLanguagePrefix(string culture)
    {
        string trimmed = culture.Trim().ToLowerInvariant();
        int dashIndex = trimmed.IndexOf('-', StringComparison.Ordinal);
        return dashIndex > 0 ? trimmed[..dashIndex] : trimmed;
    }
}
