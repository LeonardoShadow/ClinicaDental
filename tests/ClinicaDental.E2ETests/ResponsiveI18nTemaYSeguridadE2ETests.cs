using ClinicaDental.E2ETests.Fixtures;
using Microsoft.Playwright;

namespace ClinicaDental.E2ETests;

[Collection(E2ECollectionDefinition.Name)]
public sealed class ResponsiveI18nTemaYSeguridadE2ETests(E2EWebServerFixture fixture)
{
    private const string MariaPacienteId = "50000000-0000-4000-8000-000000000001";
    private const string GabrielaProfesionalId = "30000000-0000-4000-8000-000000000003";

    [Fact]
    public async Task Caso14_ResponsiveMovil390x844_SinDesbordamientoHorizontal()
    {
        await using IBrowserContext mobileContext = await fixture.CreateContextAsync(width: 390, height: 844);
        IPage page = await mobileContext.NewPageAsync();

        string[] publicRoutes = ["/", "/servicios", "/odontopediatria", "/reservar"];
        foreach (string route in publicRoutes)
        {
            await page.GotoAsync(route, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            await page.WaitForSelectorAsync("h1");

            int overflow = await page.EvaluateAsync<int>(
                "() => document.documentElement.scrollWidth - window.innerWidth");

            Assert.True(
                overflow <= 2,
                $"Desbordamiento horizontal detectado en '{route}' a 390x844: {overflow}px.");

            if (string.Equals(route, "/", StringComparison.Ordinal))
            {
                await fixture.SaveScreenshotAsync(page, "09_movil_portal_390x844.png");
            }
            else if (string.Equals(route, "/reservar", StringComparison.Ordinal))
            {
                await fixture.SaveScreenshotAsync(page, "10_movil_reservar_390x844.png");
            }
        }
    }

    [Fact]
    public async Task MultiIdiomaEsEnPt_YToggleTemaClaroOscuroPersistente()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();

        await page.GotoAsync("/", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        Assert.Equal("es", await page.GetAttributeAsync("html", "lang"));

        // Cambiar idioma a Inglés (en) y verificar que tanto UI como catálogo/portal se traduzcan
        await page.SelectOptionAsync("[data-testid='language-selector-form'] select[name='culture']", "en");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Assert.Equal("en", await page.GetAttributeAsync("html", "lang"));
        string enBody = await page.InnerTextAsync("main");
        Assert.Contains("Teeth whitening", enBody, StringComparison.Ordinal);
        Assert.Contains("Pediatric Dentistry Specialists", enBody, StringComparison.Ordinal);
        await fixture.SaveScreenshotAsync(page, "11_portal_en.png", fullPage: false);

        // Cambiar idioma a Portugués (pt) y verificar que catálogo/portal se traduzcan
        await page.SelectOptionAsync("[data-testid='language-selector-form'] select[name='culture']", "pt");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Assert.Equal("pt", await page.GetAttributeAsync("html", "lang"));
        string ptBody = await page.InnerTextAsync("main");
        Assert.Contains("Clareamento dental", ptBody, StringComparison.Ordinal);
        Assert.Contains("Especialistas em Odontologia Infantil", ptBody, StringComparison.Ordinal);
        await fixture.SaveScreenshotAsync(page, "12_portal_pt.png", fullPage: false);

        // Volver a Español (es)
        await page.SelectOptionAsync("[data-testid='language-selector-form'] select[name='culture']", "es");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Assert.Equal("es", await page.GetAttributeAsync("html", "lang"));

        // Toggle Modo Claro -> Modo Oscuro y validar persistencia anti-FOUC tras recarga
        await page.WaitForSelectorAsync("[data-testid='theme-toggle-btn']");
        await page.ClickAsync("[data-testid='theme-toggle-btn']");
        await page.WaitForFunctionAsync(
            "() => document.documentElement.getAttribute('data-theme') === 'dark'");

        string? storedTheme = await page.EvaluateAsync<string?>("() => localStorage.getItem('clinica-theme')");
        Assert.Equal("dark", storedTheme);

        await page.ReloadAsync(new PageReloadOptions { WaitUntil = WaitUntilState.NetworkIdle });
        Assert.Equal("dark", await page.GetAttributeAsync("html", "data-theme"));

        // Navegar entre páginas mediante Blazor Enhanced Navigation y confirmar que el tema oscuro y el botón se mantienen sincronizados
        string[] navLinks = ["/servicios", "/profesionales", "/odontopediatria", "/reservar"];
        foreach (string href in navLinks)
        {
            await page.ClickAsync($"header nav a[href='{href}']");
            await page.WaitForURLAsync($"**{href}", new PageWaitForURLOptions { Timeout = 10_000 });
            await page.WaitForSelectorAsync("h1");
            await page.WaitForFunctionAsync(
                "() => document.documentElement.getAttribute('data-theme') === 'dark'");

            Assert.Equal("dark", await page.GetAttributeAsync("html", "data-theme"));
            Assert.Equal("true", await page.GetAttributeAsync("[data-testid='theme-toggle-btn']", "aria-pressed"));
        }

        await fixture.SaveScreenshotAsync(page, "13_portal_modo_oscuro.png", fullPage: false);
    }

    [Fact]
    public async Task Caso05_ServicioInfantil_MuestraSoloOdontopediatraHabilitada()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();

        await page.GotoAsync("/reservar", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='booking-step-1']");

        await page.ClickAsync("[data-testid='booking-service-SER-07']");
        await page.WaitForSelectorAsync("[data-testid='booking-step-2']");

        ILocator profCards = page.Locator("[data-testid^='booking-prof-']");
        Assert.Equal(1, await profCards.CountAsync());
        await page.WaitForSelectorAsync($"[data-testid='booking-prof-{GabrielaProfesionalId}']");
    }

    [Fact]
    public async Task Caso11_PacienteIntentaAccederARutasInternasYAdmin_Recibe403()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();

        await fixture.LoginAsync(page, "maria.lopez@ejemplo.bo");
        Assert.Contains("/paciente/citas", page.Url, StringComparison.OrdinalIgnoreCase);

        string[] forbiddenRoutes =
        [
            "/admin/dashboard",
            "/admin/usuarios",
            "/admin/reportes",
            "/recepcion/agenda",
            "/recepcion/cobros",
            "/clinico/agenda",
            $"/clinico/expediente/{MariaPacienteId}"
        ];

        foreach (string route in forbiddenRoutes)
        {
            IResponse? response = await page.GotoAsync(route, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            Assert.NotNull(response);
            Assert.Equal(403, response.Status);

            if (string.Equals(route, "/admin/dashboard", StringComparison.Ordinal))
            {
                await fixture.SaveScreenshotAsync(page, "14_caso11_paciente_admin_403.png", fullPage: false);
            }
        }
    }

    [Fact]
    public async Task Caso12_OdontologoSinRelacionClinica_BloqueadoEnExpedienteAjenoRn08()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();

        // Dra. Gabriela Rojas (Odontopediatra) no tiene relación clínica con María López (adulta)
        await fixture.LoginAsync(page, "gabriela.rojas@clinicadental.bo");
        await page.WaitForSelectorAsync("[data-testid='clinical-agenda-page']");

        await page.GotoAsync($"/clinico/expediente/{MariaPacienteId}", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='clinical-access-denied']");
        await fixture.SaveScreenshotAsync(page, "15_caso12_odontologo_bola_rn08.png", fullPage: false);
    }
}
