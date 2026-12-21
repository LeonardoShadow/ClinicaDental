using System.Net;
using System.Text.RegularExpressions;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.IntegrationTests.Infrastructure;
using ClinicaDental.Web.Security;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace ClinicaDental.IntegrationTests.Web;

[Collection(PostgresFixtureDefinition.Name)]
public sealed partial class AuthEndpointsAndRn08IntegrationTests(PostgresTestFixture fixture)
{
    private static readonly Guid OscarId = Guid.Parse("10000000-0000-4000-8000-000000000001");

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"", RegexOptions.IgnoreCase)]
    private static partial Regex AntiforgeryTokenRegex();

    private static WebApplicationFactory<Program> CreateFactory()
    {
        IConfiguration testConfig = new ConfigurationBuilder()
            .AddUserSecrets<PostgresTestFixture>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        string? connectionString =
            testConfig.GetConnectionString(ClinicaDental.Infrastructure.DependencyInjection.DefaultConnectionName)
            ?? testConfig["CLINICA_DENTAL_CONNECTION_STRING"];

        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                builder.ConfigureAppConfiguration((_, configBuilder) =>
                {
                    configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] = connectionString,
                        ["Security:AutoUpdateSeedPasswords"] = "false"
                    });
                });
            }
        });
    }

    private static string ExtractAntiforgeryToken(string html)
    {
        Match match = AntiforgeryTokenRegex().Match(html);
        Assert.True(match.Success, "No se encontró el token __RequestVerificationToken en el formulario SSR.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    [Fact]
    public async Task PostLogin_SinTokenAntiforgery_Retorna400BadRequest()
    {
        await using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["email"] = "oscar.cavero@clinicadental.bo",
            ["password"] = fixture.DevSeedPassword
        });

        HttpResponseMessage response = await client.PostAsync("/auth/login", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task FlujoCompletoOscarCavero_LoginSwitchRoleRn08403IdiomaYLogout()
    {
        // Garantizar que las 8 cuentas semilla tienen hashes Argon2id reales antes de probar login.
        await fixture.SeedPasswordUpdater.UpdatePlaceholderHashesAsync(fixture.DevSeedPassword);

        await using WebApplicationFactory<Program> factory = CreateFactory();
        using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
            BaseAddress = new Uri("https://localhost")
        });

        try
        {
            // 1. Obtener token Antiforgery desde /auth/login
            HttpResponseMessage loginPage = await client.GetAsync("/auth/login");
            Assert.Equal(HttpStatusCode.OK, loginPage.StatusCode);
            string loginToken = ExtractAntiforgeryToken(await loginPage.Content.ReadAsStringAsync());

            // 2. POST /auth/login como Dr. Oscar Cavero (doble rol -> inicia en ODONTOLOGO)
            using var loginForm = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = loginToken,
                ["email"] = "oscar.cavero@clinicadental.bo",
                ["password"] = fixture.DevSeedPassword
            });

            HttpResponseMessage loginPost = await client.PostAsync("/auth/login", loginForm);
            Assert.Equal(HttpStatusCode.Redirect, loginPost.StatusCode);
            Assert.Equal("/clinico/agenda", loginPost.Headers.Location?.OriginalString);

            // Verificar atributos de seguridad de la cookie de autenticación
            Assert.True(loginPost.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookies));
            string authCookieHeader = Assert.Single(setCookies, c => c.StartsWith(AuthServiceCollectionExtensions.AuthCookieName + "=", StringComparison.Ordinal));
            Assert.Contains("httponly", authCookieHeader, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("samesite=lax", authCookieHeader, StringComparison.OrdinalIgnoreCase);

            // 3. Con active_role=ODONTOLOGO accede a /clinico/agenda (200) y recibe 403 en /admin/dashboard
            HttpResponseMessage clinicoAsOdontologo = await client.GetAsync("/clinico/agenda");
            Assert.Equal(HttpStatusCode.OK, clinicoAsOdontologo.StatusCode);
            string clinicoHtml = await clinicoAsOdontologo.Content.ReadAsStringAsync();

            HttpResponseMessage adminAsOdontologo = await client.GetAsync("/admin/dashboard");
            Assert.Equal(HttpStatusCode.Forbidden, adminAsOdontologo.StatusCode);

            // 4. Cambiar rol activo a ADMINISTRADOR vía POST /auth/switch-role
            string switchToken = ExtractAntiforgeryToken(clinicoHtml);
            using var switchToAdminForm = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = switchToken,
                ["targetRole"] = "ADMINISTRADOR"
            });

            HttpResponseMessage switchResponse = await client.PostAsync("/auth/switch-role", switchToAdminForm);
            Assert.Equal(HttpStatusCode.Redirect, switchResponse.StatusCode);
            Assert.Equal("/admin/dashboard", switchResponse.Headers.Location?.OriginalString);

            // 5. Compuerta RN-08 (Paso 37): En active_role=ADMINISTRADOR recibe HTTP 403 en /clinico/agenda
            HttpResponseMessage clinicoAsAdmin = await client.GetAsync("/clinico/agenda");
            Assert.Equal(HttpStatusCode.Forbidden, clinicoAsAdmin.StatusCode);

            HttpResponseMessage adminAsAdmin = await client.GetAsync("/admin/dashboard");
            Assert.Equal(HttpStatusCode.OK, adminAsAdmin.StatusCode);
            string adminHtml = await adminAsAdmin.Content.ReadAsStringAsync();

            // 6. Intento de cambiar a rol NO asignado (SECRETARIA) -> HTTP 403
            string adminToken = ExtractAntiforgeryToken(adminHtml);
            using var switchUnassignedForm = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = adminToken,
                ["targetRole"] = "SECRETARIA"
            });

            HttpResponseMessage switchDenied = await client.PostAsync("/auth/switch-role", switchUnassignedForm);
            Assert.Equal(HttpStatusCode.Forbidden, switchDenied.StatusCode);

            // 7. Cambio de idioma vía POST /culture/set sincroniza cookie y BD (idioma_preferido='en')
            using var cultureForm = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = adminToken,
                ["culture"] = "en",
                ["returnUrl"] = "/admin/dashboard"
            });

            HttpResponseMessage cultureResponse = await client.PostAsync("/culture/set", cultureForm);
            Assert.Equal(HttpStatusCode.Redirect, cultureResponse.StatusCode);

            CuentaUsuario? oscarAfterCulture = await fixture.Seguridad.GetCuentaByIdAsync(OscarId);
            Assert.NotNull(oscarAfterCulture);
            Assert.Equal("en", oscarAfterCulture.IdiomaPreferido);

            // 8. POST /auth/logout limpia sesión y redirige a /
            using var logoutForm = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = adminToken
            });

            HttpResponseMessage logoutResponse = await client.PostAsync("/auth/logout", logoutForm);
            Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);
            Assert.Equal("/", logoutResponse.Headers.Location?.OriginalString);
        }
        finally
        {
            // Restaurar idioma_preferido='es' de la cuenta semilla para dejar la BD limpia.
            CuentaUsuario? oscar = await fixture.Seguridad.GetCuentaByIdAsync(OscarId);
            if (oscar is not null && !string.Equals(oscar.IdiomaPreferido, "es", StringComparison.Ordinal))
            {
                oscar.IdiomaPreferido = "es";
                await fixture.Seguridad.UpdateCuentaAsync(oscar);
            }
        }
    }
}
