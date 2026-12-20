using System.Globalization;
using ClinicaDental.Domain.Entities.Operacion;

namespace ClinicaDental.Web.Services;

public static class PortalAssetHelper
{
    public const string HeroClinicImage = "images/hero_clinica.jpg";
    public const string PediatricImage = "images/odontopediatria.jpg";

    public static string ResolveProfessionalPhoto(Profesional profesional)
    {
        ArgumentNullException.ThrowIfNull(profesional);

        if (!string.IsNullOrWhiteSpace(profesional.FotoUrl)
            && IsSafeLocalImagePath(profesional.FotoUrl))
        {
            return profesional.FotoUrl.TrimStart('/');
        }

        string fullName = profesional.Empleado?.NombreCompleto ?? string.Empty;
        if (fullName.Contains("Oscar", StringComparison.OrdinalIgnoreCase)
            || fullName.Contains("Cavero", StringComparison.OrdinalIgnoreCase))
        {
            return "images/dr_oscar_cavero.jpg";
        }

        if (fullName.Contains("Noem", StringComparison.OrdinalIgnoreCase)
            || fullName.Contains("Flores", StringComparison.OrdinalIgnoreCase))
        {
            return "images/dra_noemi_flores.jpg";
        }

        if (fullName.Contains("Gabriela", StringComparison.OrdinalIgnoreCase)
            || fullName.Contains("Rojas", StringComparison.OrdinalIgnoreCase))
        {
            return "images/dra_gabriela_rojas.jpg";
        }

        return HeroClinicImage;
    }

    public static string ResolveAccentColor(Profesional? profesional)
    {
        if (profesional is null || string.IsNullOrWhiteSpace(profesional.ColorAgenda))
        {
            return "var(--color-primary)";
        }

        string color = profesional.ColorAgenda.Trim();
        if (color.Length == 7 && color[0] == '#')
        {
            for (int i = 1; i < color.Length; i++)
            {
                if (!Uri.IsHexDigit(color[i]))
                {
                    return "var(--color-primary)";
                }
            }

            return color;
        }

        return "var(--color-primary)";
    }

    public static string FormatBs(decimal monto) =>
        $"Bs {monto.ToString("N2", CultureInfo.CurrentCulture)}";

    public static int CalculateAge(DateOnly birthDate, DateOnly referenceDate)
    {
        int age = referenceDate.Year - birthDate.Year;
        if (birthDate > referenceDate.AddYears(-age))
        {
            age--;
        }

        return Math.Max(0, age);
    }

    private static bool IsSafeLocalImagePath(string path)
    {
        string trimmed = path.Trim();
        if (trimmed.Contains("..", StringComparison.Ordinal)
            || trimmed.Contains('\0', StringComparison.Ordinal)
            || trimmed.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return trimmed.StartsWith("images/", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("/images/", StringComparison.OrdinalIgnoreCase);
    }
}
