using System.Globalization;
using ClinicaDental.E2ETests.Fixtures;
using Microsoft.Playwright;

namespace ClinicaDental.E2ETests;

/// <summary>
/// Auditoría integral tipo usuario humano en Chromium real basada en la Guía de 48 Casos de Uso.
/// Verifica además 0 errores de consola JS, 0 excepciones no controladas y 0 respuestas HTTP 500.
/// </summary>
[Collection(E2ECollectionDefinition.Name)]
public sealed class GuiaCasosDeUsoAuditoriaE2ETests(E2EWebServerFixture fixture)
{
    private const string MariaPacienteId = "50000000-0000-4000-8000-000000000001";
    private const string OscarProfesionalId = "30000000-0000-4000-8000-000000000001";
    private const string NoemiProfesionalId = "30000000-0000-4000-8000-000000000002";
    private const string GabrielaProfesionalId = "30000000-0000-4000-8000-000000000003";

    [Fact]
    public async Task BloquesAB_PortalPublicoBusquedaMultiIdiomaFeriadosYAuth()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        (List<string> pageErrors, List<string> consoleErrors, List<string> serverErrors) = AttachErrorCollectors(page);

        // CU-01: Cliente curioso recorre todo el portal público sin sesión
        foreach (string route in new[] { "/", "/servicios", "/profesionales", "/odontopediatria" })
        {
            IResponse? resp = await page.GotoAsync(route, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            Assert.NotNull(resp);
            Assert.Equal(200, resp.Status);
            await page.WaitForSelectorAsync("h1");
        }

        // CU-02: Filtros y búsqueda en /servicios en ES y luego en EN
        await page.GotoAsync("/servicios", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='servicios-grid']");
        int totalCards = await page.Locator("[data-testid='servicio-card']").CountAsync();
        Assert.True(totalCards >= 10, $"Se esperaban >= 10 servicios, se encontraron {totalCards}.");

        await page.ClickAsync("[data-testid='filter-area-infantil']");
        await page.WaitForFunctionAsync("() => document.querySelectorAll(\"[data-testid='servicio-card']\").length === 4");
        int infantilCards = await page.Locator("[data-testid='servicio-card']").CountAsync();
        Assert.Equal(4, infantilCards);

        await page.ClickAsync("[data-testid='filter-area-all']");
        await page.FillAsync("[data-testid='servicios-search']", "SER-06");
        await page.WaitForFunctionAsync("() => document.querySelectorAll(\"[data-testid='servicio-card']\").length === 1");

        // Cambiar a EN y buscar por nombre traducido "Whitening"
        await page.SelectOptionAsync("[data-testid='language-selector-form'] select[name='culture']", "en");
        await page.WaitForFunctionAsync("() => document.documentElement.getAttribute('lang') === 'en'");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.WaitForSelectorAsync("[data-testid='servicios-search']");
        await page.FillAsync("[data-testid='servicios-search']", "Whitening");
        await page.WaitForFunctionAsync("() => document.querySelectorAll(\"[data-testid='servicio-card']\").length === 1");
        string enCardText = await page.Locator("[data-testid='servicio-card']").First.InnerTextAsync();
        Assert.Contains("Teeth whitening", enCardText, StringComparison.Ordinal);

        // Volver a ES
        await page.SelectOptionAsync("[data-testid='language-selector-form'] select[name='culture']", "es");
        await page.WaitForFunctionAsync("() => document.documentElement.getAttribute('lang') === 'es'");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // CU-03: Profesionales muestran sus servicios habilitados
        await page.GotoAsync("/profesionales", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        Assert.Equal(3, await page.Locator("[data-testid='profesional-card']").CountAsync());

        // CU-04 y CU-05: Explorar horarios sin sesión y validar 0 slots en domingo (RN-02)
        await page.GotoAsync("/reservar", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.ClickAsync("[data-testid='booking-service-SER-01']");
        await page.WaitForSelectorAsync("[data-testid='booking-step-2']");
        await page.ClickAsync($"[data-testid='booking-prof-{OscarProfesionalId}']");
        await page.WaitForSelectorAsync("[data-testid='booking-step-3']");

        DateOnly nextSunday = GetNextDayOfWeek(DayOfWeek.Sunday);
        await page.FillAsync("[data-testid='slot-picker-date']", nextSunday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        await page.DispatchEventAsync("[data-testid='slot-picker-date']", "change");
        await page.WaitForSelectorAsync("[data-testid='slot-picker-empty']");

        // CU-06: Elegir día hábil y llegar a Paso 4 sin sesión -> muestra auth gate integrado
        DateOnly workday = GetNextWeekday(offsetDays: 21);
        await page.FillAsync("[data-testid='slot-picker-date']", workday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        await page.DispatchEventAsync("[data-testid='slot-picker-date']", "change");
        await page.WaitForSelectorAsync("[data-testid^='slot-btn-']");
        await page.Locator("[data-testid^='slot-btn-']").First.ClickAsync();
        await page.ClickAsync("[data-testid='booking-continue-step4']");
        await page.WaitForSelectorAsync("[data-testid='booking-auth-gate']");
        await page.WaitForSelectorAsync("[data-testid='booking-inline-login']");

        // CU-08: Registro con correo duplicado rechaza limpiamente (sin 500)
        await page.GotoAsync("/auth/registro", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='register-form']");
        await page.FillAsync("#reg-nombres", "Prueba");
        await page.FillAsync("#reg-apellidos", "Duplicada");
        await page.FillAsync("#reg-nacimiento", "1995-05-15");
        await page.FillAsync("#reg-email", "maria.lopez@ejemplo.bo");
        await page.FillAsync("#reg-password", "Clinica2026!");
        await page.FillAsync("#reg-confirm", "Clinica2026!");
        await page.ClickAsync("[data-testid='register-submit']");
        await page.WaitForSelectorAsync("[data-testid='register-error']");

        // CU-11: Ruta inexistente 404 amigable
        await page.GotoAsync("/ruta-inexistente-auditoria-404", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("h1");

        AssertNoBrowserErrors(pageErrors, consoleErrors, serverErrors);
    }

    [Fact]
    public async Task BloquesCD_PacienteReservaCancelaFiltrosPerfilYDependientesRn05Rn06()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        (List<string> pageErrors, List<string> consoleErrors, List<string> serverErrors) = AttachErrorCollectors(page);

        // CU-12: Paciente inicia sesión y reserva cita futura
        await fixture.LoginAsync(page, "maria.lopez@ejemplo.bo");
        await page.WaitForSelectorAsync("[data-testid='paciente-citas-page']");

        // CU-16: Filtros Todas / Propias / Dependientes
        await page.ClickAsync("[data-testid='citas-filter-mine']");
        await page.ClickAsync("[data-testid='citas-filter-dependents']");
        await page.ClickAsync("[data-testid='citas-filter-all']");

        // Reservar nueva cita para luego cancelarla (CU-12 + CU-13)
        await page.GotoAsync("/reservar", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.ClickAsync("[data-testid='booking-service-SER-02']");
        await page.WaitForSelectorAsync("[data-testid='booking-step-2']");
        await page.ClickAsync($"[data-testid='booking-prof-{NoemiProfesionalId}']");
        await page.WaitForSelectorAsync("[data-testid='booking-step-3']");

        DateOnly futureDay = GetNextWeekday(offsetDays: 25);
        await page.FillAsync("[data-testid='slot-picker-date']", futureDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        await page.DispatchEventAsync("[data-testid='slot-picker-date']", "change");
        await page.WaitForSelectorAsync("[data-testid^='slot-btn-']");
        await page.Locator("[data-testid^='slot-btn-']").Last.ClickAsync();
        await page.ClickAsync("[data-testid='booking-continue-step4']");
        await page.WaitForSelectorAsync("[data-testid='booking-patient-confirm']");
        await page.ClickAsync("[data-testid='booking-confirm-btn']");
        await page.WaitForSelectorAsync("[data-testid='booking-success']");

        string codigoCita = (await page.InnerTextAsync("[data-testid='booking-success-code']")).Trim();
        Assert.StartsWith("CIT-", codigoCita, StringComparison.Ordinal);

        // CU-13: Ir a Mis Citas y cancelar esa cita con ConfirmModal
        await page.ClickAsync("[data-testid='booking-go-my-appointments']");
        await page.WaitForSelectorAsync("[data-testid='paciente-citas-page']");
        await page.WaitForSelectorAsync($"[data-testid='cita-cancel-{codigoCita}']");
        await page.ClickAsync($"[data-testid='cita-cancel-{codigoCita}']");
        await page.WaitForSelectorAsync("[data-testid='confirm-modal']");
        await page.ClickAsync("[data-testid='confirm-modal-confirm']");
        await page.WaitForFunctionAsync(
            $"() => !document.querySelector(\"[data-testid='cita-cancel-{codigoCita}']\")");

        // CU-17: Perfil del paciente carga y guarda correctamente
        await page.GotoAsync("/paciente/perfil", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='paciente-perfil-page']");
        await page.ClickAsync("[data-testid='perfil-save-btn']");
        await page.WaitForTimeoutAsync(400);
        Assert.Equal(0, await page.Locator("[data-testid='perfil-error']").CountAsync());

        // CU-18 / CU-19: Mis Dependientes carga lista de Sofía Morales
        await page.GotoAsync("/paciente/dependientes", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("h1");
        string depBody = await page.InnerTextAsync("main");
        Assert.Contains("Sofía", depBody, StringComparison.Ordinal);

        // CU-20: Servicio infantil solo muestra a Dra. Gabriela Rojas (RN-05)
        await page.GotoAsync("/reservar?area=INFANTIL", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.ClickAsync("[data-testid='booking-service-SER-08']");
        await page.WaitForSelectorAsync("[data-testid='booking-step-2']");
        Assert.Equal(1, await page.Locator("[data-testid^='booking-prof-']").CountAsync());
        await page.WaitForSelectorAsync($"[data-testid='booking-prof-{GabrielaProfesionalId}']");

        // CU-10: Logout limpio impide volver a /paciente/citas
        await page.GotoAsync("/paciente/citas", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.ClickAsync("[data-testid='logout-form'] button[type='submit']");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.GotoAsync("/paciente/citas", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='login-form']");

        AssertNoBrowserErrors(pageErrors, consoleErrors, serverErrors);
    }

    [Fact]
    public async Task BloquesEFG_SecretariaCobrosYOdontologoClinico()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        (List<string> pageErrors, List<string> consoleErrors, List<string> serverErrors) = AttachErrorCollectors(page);

        // CU-22..CU-27: Secretaría recorre Agenda, Recepción, Pacientes y Cobros
        await fixture.LoginAsync(page, "secretaria@clinicadental.bo");
        await page.WaitForSelectorAsync("[data-testid='secretaria-agenda-page']");

        await page.GotoAsync("/recepcion/citas", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='secretaria-recepcion-page']");

        await page.GotoAsync("/recepcion/pacientes", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='secretaria-pacientes-page']");
        await page.WaitForSelectorAsync("[data-testid='pacientes-table']");

        // Secretaría NO puede entrar a rutas clínicas (RN-08)
        IResponse? secClinicalResp = await page.GotoAsync($"/clinico/expediente/{MariaPacienteId}", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        Assert.NotNull(secClinicalResp);
        Assert.Equal(403, secClinicalResp.Status);

        // CU-28..CU-31: Cobros y Pagos BOB carga cuentas existentes y detalle
        await page.GotoAsync("/recepcion/cobros", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='cobros-pagos-page']");
        Assert.True(await page.Locator("[data-testid^='cuenta-card-']").CountAsync() > 0);
        await page.Locator("[data-testid^='cuenta-card-']").First.ClickAsync();
        await page.WaitForSelectorAsync("[data-testid='cuenta-detail-panel']");

        // Secretaría también puede abrir /recepcion/reportes
        await page.GotoAsync("/recepcion/reportes", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='admin-reportes-page']");

        // Logout Secretaría
        await page.ClickAsync("[data-testid='logout-form'] button[type='submit']");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // CU-32..CU-35: Odontólogo Dr. Oscar Cavero en Mi Agenda, Expedientes Clínicos (/clinico/pacientes), Expediente de María y Reporte 09
        await fixture.LoginAsync(page, "oscar.cavero@clinicadental.bo");
        await page.WaitForSelectorAsync("[data-testid='clinical-agenda-page']");

        await page.ClickAsync("[data-testid='nav-clinico-pacientes']");
        await page.WaitForSelectorAsync("[data-testid='clinical-records-list-page']");
        await page.WaitForSelectorAsync("[data-testid='clin-records-table']");

        await page.GotoAsync($"/clinico/expediente/{MariaPacienteId}", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='expediente-clinico-page']");
        await page.WaitForSelectorAsync("[data-testid='expediente-timeline']");

        await page.GotoAsync("/clinico/reporte-historial", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='clinico-reporte09-page']");
        string r09Options = await page.InnerTextAsync("[data-testid='report09-patient-select']");
        Assert.Contains("María López", r09Options, StringComparison.Ordinal);
        Assert.DoesNotContain("Sofía Morales", r09Options, StringComparison.Ordinal);

        AssertNoBrowserErrors(pageErrors, consoleErrors, serverErrors);
    }

    [Fact]
    public async Task BloquesHI_AdminDobleRolDashboardReportesAuditoriaYDarkModeInterno()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        (List<string> pageErrors, List<string> consoleErrors, List<string> serverErrors) = AttachErrorCollectors(page);

        // CU-37: Dr. Oscar Cavero inicia como ODONTOLOGO y cambia a ADMINISTRADOR
        await fixture.LoginAsync(page, "oscar.cavero@clinicadental.bo");
        await page.WaitForSelectorAsync("[data-testid='clinical-agenda-page']");

        // Activar modo oscuro antes de navegar por todo el panel administrativo (CU-46)
        await page.ClickAsync("[data-testid='theme-toggle-btn']");
        await page.WaitForFunctionAsync("() => document.documentElement.getAttribute('data-theme') === 'dark'");

        await page.SelectOptionAsync("[data-testid='active-role-switcher'] select[name='targetRole']", "ADMINISTRADOR");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.WaitForSelectorAsync("[data-testid='admin-dashboard-page']");
        Assert.Equal("dark", await page.GetAttributeAsync("html", "data-theme"));

        // CU-38: Como ADMINISTRADOR, /clinico/agenda devuelve 403 (RN-08)
        IResponse? adminClinicalResp = await page.GotoAsync("/clinico/agenda", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        Assert.NotNull(adminClinicalResp);
        Assert.Equal(403, adminClinicalResp.Status);

        // CU-39: Dashboard KPIs y gráficas + 10 Reportes (R01..R08, R10 + aviso R09)
        await page.GotoAsync("/admin/dashboard", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='dashboard-kpi-grid']");
        Assert.Equal("dark", await page.GetAttributeAsync("html", "data-theme"));

        await page.GotoAsync("/admin/reportes", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await page.WaitForSelectorAsync("[data-testid='admin-reportes-page']");
        await page.WaitForSelectorAsync("[data-testid='report09-rn08-notice']");
        foreach (string tab in new[] { "R01", "R02", "R03", "R04", "R05", "R06", "R07", "R08", "R10" })
        {
            await page.ClickAsync($"[data-testid='tab-{tab}']");
            await page.WaitForSelectorAsync($"[data-testid='table-{tab}']");
        }

        // CU-40..CU-42: Navegar por todos los módulos Admin manteniendo Modo Oscuro
        (string Route, string TestId)[] adminPages =
        [
            ("/admin/usuarios", "admin-usuarios-page"),
            ("/admin/profesionales", "admin-profesionales-page"),
            ("/admin/horarios", "admin-horarios-page"),
            ("/admin/portal", "admin-portal-page"),
            ("/admin/auditoria", "admin-auditoria-page")
        ];

        foreach ((string route, string testId) in adminPages)
        {
            await page.ClickAsync($"aside a[href='{route}']");
            await page.WaitForURLAsync($"**{route}", new PageWaitForURLOptions { Timeout = 10_000 });
            await page.WaitForSelectorAsync($"[data-testid='{testId}']");
            Assert.Equal("dark", await page.GetAttributeAsync("html", "data-theme"));
            Assert.Equal("true", await page.GetAttributeAsync("[data-testid='theme-toggle-btn']", "aria-pressed"));
        }

        // Verificar aviso RN-13 en Auditoría
        await page.WaitForSelectorAsync("[data-testid='audit-rn13-notice']");

        AssertNoBrowserErrors(pageErrors, consoleErrors, serverErrors);
    }

    private static (List<string> PageErrors, List<string> ConsoleErrors, List<string> ServerErrors) AttachErrorCollectors(IPage page)
    {
        List<string> pageErrors = [];
        List<string> consoleErrors = [];
        List<string> serverErrors = [];

        page.PageError += (_, error) => pageErrors.Add(error);
        page.Console += (_, msg) =>
        {
            if (string.Equals(msg.Type, "error", StringComparison.OrdinalIgnoreCase))
            {
                // Ignorar el 403 esperado de las pruebas de seguridad RBAC/RN-08
                if (!msg.Text.Contains("403", StringComparison.OrdinalIgnoreCase)
                    && !msg.Text.Contains("404", StringComparison.OrdinalIgnoreCase))
                {
                    consoleErrors.Add(msg.Text);
                }
            }
        };
        page.Response += (_, resp) =>
        {
            if (resp.Status >= 500)
            {
                serverErrors.Add($"{resp.Status} {resp.Url}");
            }
        };

        return (pageErrors, consoleErrors, serverErrors);
    }

    private static void AssertNoBrowserErrors(
        List<string> pageErrors,
        List<string> consoleErrors,
        List<string> serverErrors)
    {
        Assert.True(pageErrors.Count == 0, $"Errores JS no controlados:\n{string.Join('\n', pageErrors)}");
        Assert.True(consoleErrors.Count == 0, $"Errores en consola del navegador:\n{string.Join('\n', consoleErrors)}");
        Assert.True(serverErrors.Count == 0, $"Respuestas HTTP 5xx detectadas:\n{string.Join('\n', serverErrors)}");
    }

    private static DateOnly GetNextDayOfWeek(DayOfWeek target)
    {
        DateOnly date = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        while (date.DayOfWeek != target)
        {
            date = date.AddDays(1);
        }

        return date;
    }

    private static DateOnly GetNextWeekday(int offsetDays)
    {
        DateOnly date = DateOnly.FromDateTime(DateTime.Today.AddDays(offsetDays));
        while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            date = date.AddDays(1);
        }

        return date;
    }
}
