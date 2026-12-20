using System.Globalization;
using ClinicaDental.E2ETests.Fixtures;
using Microsoft.Playwright;

namespace ClinicaDental.E2ETests;

[Collection(E2ECollectionDefinition.Name)]
public sealed class FlujoDefensaE2ETests(E2EWebServerFixture fixture)
{
    private const string OscarProfesionalId = "30000000-0000-4000-8000-000000000001";
    private const string MariaPacienteId = "50000000-0000-4000-8000-000000000001";
    private const string ServicioConsultaId = "40000000-0000-4000-8000-000000000001";

    [Fact]
    public async Task FlujoCompletoDeDefensa_ReservaConfirmacionAtencionPagoParcialYCambioRolRn08()
    {
        string bookedDateIso;
        string codigoReserva;

        // =========================================================================
        // 1. PORTAL PÚBLICO + RESERVA WEB + LOGIN INTEGRADO (María López - PACIENTE)
        // =========================================================================
        await using (IBrowserContext pacienteContext = await fixture.CreateContextAsync())
        {
            IPage page = await pacienteContext.NewPageAsync();

            await page.GotoAsync("/", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            await page.WaitForSelectorAsync("h1");
            await fixture.SaveScreenshotAsync(page, "01_portal_publico.png");

            await page.GotoAsync("/reservar", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            await page.WaitForSelectorAsync("[data-testid='booking-step-1']");

            // Paso 1: Servicio SER-01 (Consulta odontológica - GENERAL)
            await page.ClickAsync("[data-testid='booking-service-SER-01']");
            await page.WaitForSelectorAsync("[data-testid='booking-step-2']");

            // Paso 2: Dr. Oscar Cavero
            await page.ClickAsync($"[data-testid='booking-prof-{OscarProfesionalId}']");
            await page.WaitForSelectorAsync("[data-testid='booking-step-3']");

            // Paso 3: Buscar el primer día hábil futuro con slots disponibles
            bookedDateIso = await PickFirstAvailableSlotAsync(page);

            // Avanzar al Paso 4 -> debe exigir login integrado conservando el slot
            await page.ClickAsync("[data-testid='booking-continue-step4']");
            await page.WaitForSelectorAsync("[data-testid='booking-auth-gate']");

            await page.FillAsync("#bk-login-email", "maria.lopez@ejemplo.bo");
            await page.FillAsync("#bk-login-pass", fixture.DevSeedPassword);

            await page.ClickAsync("[data-testid='booking-inline-login'] button[type='submit']");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            // Tras el login SSR debe regresar a /reservar en Paso 4 autenticado
            await page.WaitForSelectorAsync("[data-testid='booking-patient-confirm']");
            await page.ClickAsync("[data-testid='booking-for-me']");
            await page.FillAsync("#bk-reason", "Control integral flujo de defensa E2E");
            await page.ClickAsync("[data-testid='booking-confirm-btn']");

            await page.WaitForSelectorAsync("[data-testid='booking-success']");
            codigoReserva = (await page.InnerTextAsync("[data-testid='booking-success-code']")).Trim();
            Assert.False(string.IsNullOrWhiteSpace(codigoReserva));
            await fixture.SaveScreenshotAsync(page, "02_reserva_web_confirmada.png");
        }

        // =========================================================================
        // 2. RECEPCIÓN SECRETARÍA: CONFIRMAR (CASO 7) Y REGISTRAR LLEGADA (EN_ESPERA)
        // =========================================================================
        await using IBrowserContext secretariaContext = await fixture.CreateContextAsync();
        IPage secPage = await secretariaContext.NewPageAsync();
        await fixture.LoginAsync(secPage, "secretaria@clinicadental.bo");
        await secPage.WaitForSelectorAsync("[data-testid='secretaria-agenda-page']");

        await secPage.FillAsync("#agenda-fecha", bookedDateIso);
        await secPage.DispatchEventAsync("#agenda-fecha", "change");

        string cardSelector = $"[data-testid='agenda-card-{codigoReserva}']";
        await secPage.WaitForSelectorAsync(cardSelector);

        // Confirmar cita web (PENDIENTE -> CONFIRMADA)
        await secPage.ClickAsync($"[data-testid='btn-confirmar-{codigoReserva}']");
        await secPage.WaitForSelectorAsync($"[data-testid='btn-llegada-{codigoReserva}']");
        await fixture.SaveScreenshotAsync(secPage, "03_secretaria_agenda_confirmada.png");

        // Registrar llegada del paciente (CONFIRMADA -> EN_ESPERA)
        await secPage.ClickAsync($"[data-testid='btn-llegada-{codigoReserva}']");
        await secPage.WaitForSelectorAsync($"[data-testid='btn-llegada-{codigoReserva}']", new PageWaitForSelectorOptions
        {
            State = WaitForSelectorState.Detached
        });

        // =========================================================================
        // 3. ODONTÓLOGO (Dr. Oscar Cavero con active_role=ODONTOLOGO): ATENCIÓN (CASO 9)
        // =========================================================================
        await using IBrowserContext oscarContext = await fixture.CreateContextAsync();
        IPage oscarPage = await oscarContext.NewPageAsync();
        await fixture.LoginAsync(oscarPage, "oscar.cavero@clinicadental.bo");
        await oscarPage.WaitForSelectorAsync("[data-testid='clinical-agenda-page']");

        await oscarPage.FillAsync("#clin-fecha", bookedDateIso);
        await oscarPage.DispatchEventAsync("#clin-fecha", "change");

        await oscarPage.WaitForSelectorAsync($"[data-testid='clin-cita-{codigoReserva}']");
        await oscarPage.ClickAsync($"[data-testid='btn-iniciar-atencion-{codigoReserva}']");
        await oscarPage.WaitForURLAsync("**/clinico/atencion/cita/**");

        await oscarPage.WaitForSelectorAsync("[data-testid='registrar-atencion-page']");
        await oscarPage.FillAsync("#at-motivo", "Evaluación general y control de caries");
        await oscarPage.FillAsync("#at-eval", "Pieza 16 con caries dentinaria superficial; encías sin inflamación.");
        await oscarPage.FillAsync("#at-ind", "Técnica de cepillado modificada y control en 6 meses.");

        await oscarPage.ClickAsync("[data-testid='btn-add-diagnostico']");
        ILocator diagRow = oscarPage.Locator("[data-testid='diagnosticos-list'] > div").First;
        await diagRow.Locator("input[placeholder='K02.1']").FillAsync("K02.1");
        await diagRow.Locator("input[maxlength='300']").FillAsync("Caries de la dentina pieza 16");
        await diagRow.Locator("input[type='number']").FillAsync("16");

        // Asegurar checkbox Finalizar Cita marcado y guardar atención
        ILocator finalizarChk = oscarPage.Locator("[data-testid='chk-finalizar-cita']");
        if (!await finalizarChk.IsCheckedAsync())
        {
            await finalizarChk.CheckAsync();
        }

        await oscarPage.ClickAsync("[data-testid='btn-guardar-atencion']");
        await oscarPage.WaitForURLAsync("**/clinico/expediente/**");
        await oscarPage.WaitForSelectorAsync("[data-testid='expediente-clinico-page']");
        await fixture.SaveScreenshotAsync(oscarPage, "04_odontologo_atencion_registrada.png");

        // =========================================================================
        // 4. COBROS Y PAGO PARCIAL BOB (CASO 10) CON SECRETARÍA
        // =========================================================================
        await secPage.GotoAsync("/recepcion/cobros", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await secPage.WaitForSelectorAsync("[data-testid='cobros-pagos-page']");

        await secPage.ClickAsync("[data-testid='btn-nueva-cuenta']");
        await secPage.WaitForSelectorAsync("[data-testid='crear-cuenta-panel']");

        await secPage.SelectOptionAsync("#new-acc-patient", MariaPacienteId);
        await secPage.FillAsync("#new-acc-obs", $"Cuenta defensa E2E ({codigoReserva})");

        ILocator firstServiceSelect = secPage.Locator("[data-testid='crear-cuenta-panel'] select").Nth(1);
        await firstServiceSelect.SelectOptionAsync(ServicioConsultaId);

        await secPage.ClickAsync("[data-testid='btn-guardar-cuenta']");
        await secPage.WaitForSelectorAsync("[data-testid='cuenta-detail-panel']");

        string saldoInicial = (await secPage.InnerTextAsync("[data-testid='cuenta-saldo-pendiente']")).Trim();
        Assert.Contains("100", saldoInicial, StringComparison.Ordinal);

        // Registrar abono parcial de Bs 40.00 en QR -> saldo debe bajar a Bs 60.00 (RN-11)
        await secPage.FillAsync("[data-testid='input-pago-monto']", "40");
        await secPage.SelectOptionAsync("[data-testid='select-pago-metodo']", "Qr");
        await secPage.FillAsync("#pago-ref", "QR-DEFENSA-E2E");
        await secPage.ClickAsync("[data-testid='btn-registrar-pago']");

        await secPage.WaitForFunctionAsync(
            "() => { const el = document.querySelector(\"[data-testid='cuenta-saldo-pendiente']\"); return el && el.textContent && el.textContent.includes('60'); }");

        string saldoTrasAbono = (await secPage.InnerTextAsync("[data-testid='cuenta-saldo-pendiente']")).Trim();
        Assert.Contains("60", saldoTrasAbono, StringComparison.Ordinal);
        await fixture.SaveScreenshotAsync(secPage, "05_cobros_pago_parcial_bob.png");

        // =========================================================================
        // 5. CAMBIO DE ROL DR. OSCAR CAVERO (ODONTOLOGO -> ADMINISTRADOR) + REPORTES + RN-08
        // =========================================================================
        ILocator roleSelect = oscarPage.Locator("[data-testid='active-role-switcher'] select[name='targetRole']");
        await roleSelect.WaitForAsync();

        await roleSelect.SelectOptionAsync("ADMINISTRADOR");
        await oscarPage.WaitForURLAsync("**/admin/dashboard**");
        await oscarPage.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.Contains("/admin/dashboard", oscarPage.Url, StringComparison.OrdinalIgnoreCase);
        await oscarPage.WaitForSelectorAsync("[data-testid='dashboard-kpi-grid']");
        await fixture.SaveScreenshotAsync(oscarPage, "06_admin_dashboard_oscar.png");

        // Reportes administrativos (Caso 13: Ingresos)
        await oscarPage.GotoAsync("/admin/reportes", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await oscarPage.WaitForSelectorAsync("[data-testid='admin-reportes-page']");
        await oscarPage.WaitForSelectorAsync("[data-testid='report09-rn08-notice']");
        await fixture.SaveScreenshotAsync(oscarPage, "07_admin_reportes_ingresos.png");

        // Intento de acceso clínico como ADMINISTRADOR -> HTTP 403 obligatorio (RN-08)
        IResponse? clinicoResponse = await oscarPage.GotoAsync(
            "/clinico/agenda",
            new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

        Assert.NotNull(clinicoResponse);
        Assert.Equal(403, clinicoResponse.Status);
        await fixture.SaveScreenshotAsync(oscarPage, "08_admin_rn08_bloqueo_403.png");
    }

    private static async Task<string> PickFirstAvailableSlotAsync(IPage page)
    {
        DateOnly candidate = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        for (int offset = 0; offset < 21; offset++)
        {
            DateOnly targetDate = candidate.AddDays(offset);
            if (targetDate.DayOfWeek == DayOfWeek.Sunday)
            {
                continue;
            }

            string iso = targetDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            await page.FillAsync("[data-testid='slot-picker-date']", iso);
            await page.DispatchEventAsync("[data-testid='slot-picker-date']", "change");

            // Esperar a que termine la carga de slots (aparece grid o mensaje vacío)
            await page.WaitForSelectorAsync("[data-testid='slot-picker-grid'], [data-testid='slot-picker-empty']");

            ILocator slotButtons = page.Locator("[data-testid='slot-picker-grid'] button");
            if (await slotButtons.CountAsync() > 0)
            {
                await slotButtons.First.ClickAsync();
                return iso;
            }
        }

        throw new InvalidOperationException("No se encontró ningún horario disponible en los próximos 21 días para el Dr. Oscar Cavero.");
    }
}
