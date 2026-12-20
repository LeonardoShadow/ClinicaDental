using System.Globalization;
using System.Security.Claims;
using Bunit;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Web.Components.Layout;
using ClinicaDental.Web.Components.Common;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicaDental.UnitTests.Web;

public sealed class NavMenuAndUiComponentsBUnitTests : BunitContext
{
    private sealed class StubAntiforgeryStateProvider : AntiforgeryStateProvider
    {
        public override AntiforgeryRequestToken? GetAntiforgeryToken() =>
            new("test-token", "__RequestVerificationToken");
    }

    public NavMenuAndUiComponentsBUnitTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("es");
        CultureInfo.CurrentUICulture = new CultureInfo("es");
        Services.AddLogging();
        Services.AddLocalization();
        Services.AddScoped<ToastService>();
        Services.AddScoped<AntiforgeryStateProvider, StubAntiforgeryStateProvider>();
    }

    private static Task<AuthenticationState> CreateAuthState(RolCodigo activeRole, params RolCodigo[] assignedRoles)
    {
        var session = new AuthUserSession(
            UsuarioId: Guid.Parse("10000000-0000-4000-8000-000000000001"),
            Email: "oscar.cavero@clinicadental.bo",
            NombreMostrar: "Dr. Oscar Cavero",
            RolActivo: activeRole,
            RolesAsignados: assignedRoles,
            IdiomaPreferido: "es");

        ClaimsPrincipal principal = AuthClaimsPrincipalFactory.CreatePrincipal(session);
        return Task.FromResult(new AuthenticationState(principal));
    }

    [Fact]
    public void NavMenu_OscarCaveroEnRolAdministrador_OcultaCompletamenteRutasClinicasRn08()
    {
        Task<AuthenticationState> authState = CreateAuthState(
            RolCodigo.Administrador,
            RolCodigo.Odontologo,
            RolCodigo.Administrador);

        IRenderedComponent<NavMenu> cut = Render<NavMenu>(parameters =>
            parameters.AddCascadingValue(authState));

        Assert.NotEmpty(cut.FindAll("[data-testid='nav-admin-dashboard']"));
        Assert.NotEmpty(cut.FindAll("[data-testid='nav-admin-auditoria']"));
        Assert.NotEmpty(cut.FindAll("[data-testid='nav-admin-usuarios']"));

        // RN-08: cero enlaces del área clínica visibles cuando el rol activo es ADMINISTRADOR.
        Assert.Empty(cut.FindAll("[data-testid='nav-clinico-agenda']"));
        Assert.Empty(cut.FindAll("[data-testid='nav-clinico-pacientes']"));
        Assert.Empty(cut.FindAll("[data-testid='nav-clinico-reporte9']"));
        Assert.DoesNotContain("/clinico/", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void NavMenu_OscarCaveroEnRolOdontologo_MuestraRutasClinicasYOcultaAdmin()
    {
        Task<AuthenticationState> authState = CreateAuthState(
            RolCodigo.Odontologo,
            RolCodigo.Odontologo,
            RolCodigo.Administrador);

        IRenderedComponent<NavMenu> cut = Render<NavMenu>(parameters =>
            parameters.AddCascadingValue(authState));

        Assert.NotEmpty(cut.FindAll("[data-testid='nav-clinico-agenda']"));
        Assert.NotEmpty(cut.FindAll("[data-testid='nav-clinico-pacientes']"));
        Assert.NotEmpty(cut.FindAll("[data-testid='nav-clinico-reporte9']"));

        Assert.Empty(cut.FindAll("[data-testid='nav-admin-dashboard']"));
        Assert.Empty(cut.FindAll("[data-testid='nav-admin-auditoria']"));
        Assert.DoesNotContain("/admin/", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ActiveRoleSwitcher_MuestraSelectorSoloParaUsuariosConDobleRol()
    {
        Task<AuthenticationState> dualRoleState = CreateAuthState(
            RolCodigo.Odontologo,
            RolCodigo.Odontologo,
            RolCodigo.Administrador);

        IRenderedComponent<ActiveRoleSwitcher> dualCut = Render<ActiveRoleSwitcher>(parameters =>
            parameters.AddCascadingValue(dualRoleState));

        Assert.NotEmpty(dualCut.FindAll("[data-testid='active-role-switcher']"));
        Assert.Equal(2, dualCut.FindAll("select[name='targetRole'] option").Count);

        Task<AuthenticationState> singleRoleState = CreateAuthState(
            RolCodigo.Secretaria,
            RolCodigo.Secretaria);

        IRenderedComponent<ActiveRoleSwitcher> singleCut = Render<ActiveRoleSwitcher>(parameters =>
            parameters.AddCascadingValue(singleRoleState));

        Assert.Empty(singleCut.FindAll("[data-testid='active-role-switcher']"));
        Assert.NotEmpty(singleCut.FindAll("[data-testid='active-role-badge']"));
    }

    [Fact]
    public void StatusBadge_RenderizaClasesSemanticaYEtiquetaLocalizada()
    {
        IRenderedComponent<StatusBadge> citaCut = Render<StatusBadge>(p =>
            p.Add(x => x.EstadoCita, EstadoCita.Confirmada));
        Assert.Contains("cd-badge-success", citaCut.Markup, StringComparison.Ordinal);
        Assert.Contains("Confirmada", citaCut.Markup, StringComparison.Ordinal);

        IRenderedComponent<StatusBadge> pediatricCut = Render<StatusBadge>(p =>
            p.Add(x => x.AreaAtencion, AreaAtencion.Infantil));
        Assert.Contains("cd-badge-pediatric", pediatricCut.Markup, StringComparison.Ordinal);
        Assert.Contains("Odontopediatría", pediatricCut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfirmModal_InvocaCallbacksDeConfirmacionYCancelacion()
    {
        bool confirmed = false;
        bool cancelled = false;

        IRenderedComponent<ConfirmModal> cut = Render<ConfirmModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.Title, "Confirmar acción")
            .Add(x => x.Message, "¿Desea continuar?")
            .Add(x => x.OnConfirm, EventCallback.Factory.Create(this, () => confirmed = true))
            .Add(x => x.OnCancel, EventCallback.Factory.Create(this, () => cancelled = true)));

        cut.Find("[data-testid='confirm-modal-confirm']").Click();
        cut.Find("[data-testid='confirm-modal-cancel']").Click();

        Assert.True(confirmed);
        Assert.True(cancelled);
    }

    [Fact]
    public void ToastContainer_MuestraYDescartaNotificaciones()
    {
        ToastService toastService = Services.GetRequiredService<ToastService>();
        IRenderedComponent<ToastContainer> cut = Render<ToastContainer>();

        toastService.ShowSuccess("Guardado", "Cita confirmada correctamente.");
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-testid='toast-item']")));

        cut.Find("[data-testid='toast-item'] button").Click();
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-testid='toast-item']")));
    }

    [Fact]
    public void ThemeToggle_AlternaTemaInvocandoJsInterop()
    {
        JSInterop.Setup<string>("clinicaTheme.get").SetResult("light");
        JSInterop.Setup<string>("clinicaTheme.toggle").SetResult("dark");

        IRenderedComponent<ThemeToggle> cut = Render<ThemeToggle>();
        cut.Find("[data-testid='theme-toggle-btn']").Click();

        JSInterop.VerifyInvoke("clinicaTheme.toggle", 1);
        Assert.Contains("Claro", cut.Markup, StringComparison.Ordinal);
    }
}
