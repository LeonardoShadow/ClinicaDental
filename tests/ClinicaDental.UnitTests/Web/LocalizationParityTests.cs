using System.Globalization;
using System.Xml.Linq;
using ClinicaDental.Web.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.UnitTests.Web;

public sealed class LocalizationParityTests
{
    private static string GetResourcesDirectory()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            string candidate = Path.Combine(current.FullName, "src", "ClinicaDental.Web", "Resources");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("No se encontró el directorio src/ClinicaDental.Web/Resources.");
    }

    private static Dictionary<string, string> LoadResxKeys(string filePath)
    {
        XDocument doc = XDocument.Load(filePath);
        return doc.Descendants("data")
            .ToDictionary(
                el => el.Attribute("name")?.Value ?? throw new InvalidOperationException("Clave nula en resx."),
                el => el.Element("value")?.Value ?? string.Empty,
                StringComparer.Ordinal);
    }

    [Fact]
    public void SharedResourceResx_TieneParidad100PorCientoEntreEsEnPtYDefault()
    {
        string dir = GetResourcesDirectory();
        Dictionary<string, string> defaultResx = LoadResxKeys(Path.Combine(dir, "SharedResource.resx"));
        Dictionary<string, string> esResx = LoadResxKeys(Path.Combine(dir, "SharedResource.es.resx"));
        Dictionary<string, string> enResx = LoadResxKeys(Path.Combine(dir, "SharedResource.en.resx"));
        Dictionary<string, string> ptResx = LoadResxKeys(Path.Combine(dir, "SharedResource.pt.resx"));

        Assert.NotEmpty(esResx);
        Assert.Equal(defaultResx.Keys.Order(), esResx.Keys.Order());
        Assert.Equal(esResx.Keys.Order(), enResx.Keys.Order());
        Assert.Equal(esResx.Keys.Order(), ptResx.Keys.Order());

        Assert.All(esResx, kv => Assert.False(string.IsNullOrWhiteSpace(kv.Value), $"Clave vacía en es: {kv.Key}"));
        Assert.All(enResx, kv => Assert.False(string.IsNullOrWhiteSpace(kv.Value), $"Clave vacía en en: {kv.Key}"));
        Assert.All(ptResx, kv => Assert.False(string.IsNullOrWhiteSpace(kv.Value), $"Clave vacía en pt: {kv.Key}"));
    }

    [Theory]
    [InlineData("es", "Iniciar sesión", "Clínica Dental Cavero")]
    [InlineData("en", "Sign in", "Cavero Dental Clinic")]
    [InlineData("pt", "Entrar", "Clínica Odontológica Cavero")]
    public void StringLocalizer_ResuelveTraduccionesRealesEnEsEnPt(
        string cultureCode,
        string expectedLogin,
        string expectedBrand)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization();
        using ServiceProvider provider = services.BuildServiceProvider();

        IStringLocalizer<SharedResource> localizer = provider.GetRequiredService<IStringLocalizer<SharedResource>>();

        CultureInfo previousCulture = CultureInfo.CurrentCulture;
        CultureInfo previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            var culture = new CultureInfo(cultureCode);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            LocalizedString login = localizer["Auth_Login"];
            LocalizedString brand = localizer["Brand_Name"];

            Assert.False(login.ResourceNotFound);
            Assert.False(brand.ResourceNotFound);
            Assert.Equal(expectedLogin, login.Value);
            Assert.Equal(expectedBrand, brand.Value);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }
}
