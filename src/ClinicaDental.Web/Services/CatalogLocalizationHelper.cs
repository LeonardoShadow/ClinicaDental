using System.Globalization;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Web.Resources;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Services;

/// <summary>
/// Localiza contenido de catálogo y portal almacenado en español en PostgreSQL
/// cuando la cultura activa de la interfaz es distinta de español (por ejemplo, EN o PT),
/// preservando siempre el valor de base de datos en español o como respaldo para registros nuevos.
/// </summary>
public static class CatalogLocalizationHelper
{
    private static bool IsSpanishCulture =>
        string.Equals(
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
            "es",
            StringComparison.OrdinalIgnoreCase);

    public static string ServiceName(
        ServicioOdontologico? servicio,
        IStringLocalizer<SharedResource> localizer,
        string fallback = "")
    {
        ArgumentNullException.ThrowIfNull(localizer);

        if (servicio is null)
        {
            return fallback;
        }

        return ResolveLocalized(
            $"Catalog_Service_{servicio.Codigo}_Name",
            servicio.Nombre,
            localizer,
            fallback);
    }

    public static string? ServiceDescription(
        ServicioOdontologico? servicio,
        IStringLocalizer<SharedResource> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        if (servicio is null || string.IsNullOrWhiteSpace(servicio.Descripcion))
        {
            return null;
        }

        return ResolveLocalized(
            $"Catalog_Service_{servicio.Codigo}_Desc",
            servicio.Descripcion,
            localizer,
            servicio.Descripcion);
    }

    public static string SpecialtyName(
        Especialidad? especialidad,
        IStringLocalizer<SharedResource> localizer,
        string fallback = "")
    {
        ArgumentNullException.ThrowIfNull(localizer);

        if (especialidad is null)
        {
            return fallback;
        }

        return ResolveLocalized(
            $"Catalog_Specialty_{especialidad.Codigo}",
            especialidad.Nombre,
            localizer,
            fallback);
    }

    public static string? ProfessionalBio(
        Profesional? profesional,
        IStringLocalizer<SharedResource> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        if (profesional is null || string.IsNullOrWhiteSpace(profesional.Biografia))
        {
            return null;
        }

        return ResolveLocalized(
            $"Catalog_Prof_{profesional.MatriculaProfesional}_Bio",
            profesional.Biografia,
            localizer,
            profesional.Biografia);
    }

    public static string PortalBlockTitle(
        ContenidoPortal? bloque,
        IStringLocalizer<SharedResource> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        if (bloque is null)
        {
            return string.Empty;
        }

        return ResolveLocalized(
            $"Catalog_PortalBlock_{bloque.Clave}_Title",
            bloque.Titulo,
            localizer,
            bloque.Titulo);
    }

    public static string PortalBlockBody(
        ContenidoPortal? bloque,
        IStringLocalizer<SharedResource> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        if (bloque is null)
        {
            return string.Empty;
        }

        return ResolveLocalized(
            $"Catalog_PortalBlock_{bloque.Clave}_Body",
            bloque.Contenido,
            localizer,
            bloque.Contenido);
    }

    public static string ClinicDescription(
        ConfiguracionClinica? config,
        IStringLocalizer<SharedResource> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        string fallback = localizer["Home_HeroSubtitle"].Value;
        return ResolveLocalized(
            "Catalog_Clinic_Description",
            config?.DescripcionInstitucional,
            localizer,
            fallback);
    }

    public static string PediatricSection(
        ConfiguracionClinica? config,
        IStringLocalizer<SharedResource> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        string fallback = localizer["Pediatric_PageSubtitle"].Value;
        return ResolveLocalized(
            "Catalog_Clinic_PediatricSection",
            config?.SeccionOdontopediatria,
            localizer,
            fallback);
    }

    public static string ClinicHours(
        ConfiguracionClinica? config,
        IStringLocalizer<SharedResource> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        return ResolveLocalized(
            "Catalog_Clinic_Hours",
            config?.HorarioAtencionTexto,
            localizer,
            config?.HorarioAtencionTexto ?? string.Empty);
    }

    private static string ResolveLocalized(
        string resourceKey,
        string? dbValue,
        IStringLocalizer<SharedResource> localizer,
        string fallback)
    {
        if (IsSpanishCulture)
        {
            return string.IsNullOrWhiteSpace(dbValue) ? fallback : dbValue;
        }

        LocalizedString localized = localizer[resourceKey];
        if (!localized.ResourceNotFound && !string.IsNullOrWhiteSpace(localized.Value))
        {
            return localized.Value;
        }

        return string.IsNullOrWhiteSpace(dbValue) ? fallback : dbValue;
    }
}
