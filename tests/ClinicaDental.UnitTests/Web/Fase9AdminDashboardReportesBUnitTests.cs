using System.Globalization;
using ApexCharts;
using Bunit;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;
using ClinicaDental.Web.Components.Pages.Admin;
using ClinicaDental.Web.Components.Pages.Odontologo;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using PacienteEntity = ClinicaDental.Domain.Entities.Operacion.Paciente;

namespace ClinicaDental.UnitTests.Web;

public sealed class Fase9AdminDashboardReportesBUnitTests : BunitContext
{
    private readonly IAdminService _adminService = Substitute.For<IAdminService>();
    private readonly IReporteService _reporteService = Substitute.For<IReporteService>();
    private readonly IPortalPublicoService _portalService = Substitute.For<IPortalPublicoService>();
    private readonly IPacienteService _pacienteService = Substitute.For<IPacienteService>();
    private readonly IClinicoService _clinicoService = Substitute.For<IClinicoService>();

    private readonly Guid _adminUserId = Guid.Parse("20000000-0000-4000-8000-000000000001");
    private readonly Guid _odontologoUserId = Guid.Parse("20000000-0000-4000-8000-000000000003");
    private readonly Guid _pacienteId = Guid.Parse("50000000-0000-4000-8000-000000000001");

    public Fase9AdminDashboardReportesBUnitTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("es");
        CultureInfo.CurrentUICulture = new CultureInfo("es");

        JSInterop.Mode = JSRuntimeMode.Loose;

        Services.AddLogging();
        Services.AddLocalization();
        Services.AddApexCharts();
        Services.AddScoped<ToastService>();
        Services.AddSingleton(_adminService);
        Services.AddSingleton(_reporteService);
        Services.AddSingleton(_portalService);
        Services.AddSingleton(_pacienteService);
        Services.AddSingleton(_clinicoService);

        _portalService.ObtenerProfesionalesPublicosAsync(Arg.Any<Guid?>(), Arg.Any<AreaAtencion?>(), Arg.Any<CancellationToken>())
            .Returns([
                new Profesional
                {
                    Id = Guid.Parse("40000000-0000-4000-8000-000000000001"),
                    ColorAgenda = "#2563EB",
                    Empleado = new Empleado { Nombres = "Oscar", Apellidos = "Cavero" }
                }
            ]);
    }

    private static Task<AuthenticationState> CreateAuthState(Guid userId, RolCodigo role, string name)
    {
        var session = new AuthUserSession(userId, $"{role.ToDbValue().ToLowerInvariant()}@clinica.local", name, role, [role], "es");
        return Task.FromResult(new AuthenticationState(AuthClaimsPrincipalFactory.CreatePrincipal(session)));
    }

    [Fact]
    public void CsvExportHelper_MitigaFormulaInjectionYEscapaComasYComillas()
    {
        string csv = CsvExportHelper.BuildCsv(
            ["ColA", "ColB", "ColC"],
            [
                ["=SUM(A1:A5)", "Paciente, \"Ana\"", "+cmd|'/C calc'!A0"],
                ["-100", "@evil", 530.50m]
            ]);

        Assert.Contains("'=SUM(A1:A5)", csv, StringComparison.Ordinal);
        Assert.Contains("\"Paciente, \"\"Ana\"\"\"", csv, StringComparison.Ordinal);
        Assert.Contains("'+cmd|'/C calc'!A0", csv, StringComparison.Ordinal);
        Assert.Contains("'-100", csv, StringComparison.Ordinal);
        Assert.Contains("'@evil", csv, StringComparison.Ordinal);
        Assert.Contains("530.50", csv, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UsuariosRoles_BloqueaAsignacionPermisoClinicoAAdmin_RN08()
    {
        var rolAdmin = new Rol { Id = 1, Codigo = RolCodigo.Administrador, Nombre = "Administrador", Activo = true };
        var permClinico = new Permiso { Id = 10, Codigo = "CLINICO_VER", Modulo = ModuloPermiso.Clinico, Descripcion = "Ver historia clínica", Activo = true };

        _adminService.ObtenerUsuariosAsync(Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([
                new CuentaUsuario
                {
                    Id = _adminUserId,
                    Email = "oscar.cavero@clinicadental.bo",
                    NombreMostrar = "Dr. Oscar Cavero",
                    Activo = true,
                    IdiomaPreferido = "es"
                }
            ]);
        _adminService.ObtenerRolesAsync(Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([rolAdmin]);
        _adminService.ObtenerPermisosAsync(Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([permClinico]);
        _adminService.ObtenerPermisosPorRolAsync(1, Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([]);
        _adminService.AsignarPermisoARolAsync(1, 10, Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new AccesoClinicoDenegadoException("RN-08: El rol ADMINISTRADOR jamás puede recibir permisos del módulo CLINICO."));

        var cut = Render<UsuariosRoles>(p => p
            .AddCascadingValue(CreateAuthState(_adminUserId, RolCodigo.Administrador, "Dr. Oscar Cavero")));

        cut.WaitForState(() => cut.FindAll("[data-testid='admin-users-table']").Count > 0);
        Assert.Contains("RN-08", cut.Markup, StringComparison.Ordinal);

        cut.Find("[data-testid='rbac-perm-select']").Change("10");
        await cut.InvokeAsync(() => cut.Find("[data-testid='rbac-assign-perm-btn']").Click());

        string errorText = cut.Find("[data-testid='admin-users-error']").TextContent;
        Assert.Contains("RN-08", errorText, StringComparison.Ordinal);
    }

    [Fact]
    public void Auditoria_MuestraMetadatosClinicosSinFuga_RN13()
    {
        _adminService.ObtenerBitacoraAuditoriaAsync(Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([
                new BitacoraAuditoria
                {
                    Id = 101,
                    RolActivo = "ODONTOLOGO",
                    Accion = AccionAuditoria.AccesoClinico,
                    EsquemaOrigen = "clinico",
                    Entidad = "expedientes_clinicos",
                    RegistroId = _pacienteId.ToString(),
                    Descripcion = "Consulta autorizada de expediente.",
                    ValoresAnteriores = null,
                    ValoresNuevos = null,
                    OcurridoEn = DateTimeOffset.UtcNow
                }
            ]);

        var cut = Render<Auditoria>(p => p
            .AddCascadingValue(CreateAuthState(_adminUserId, RolCodigo.Administrador, "Dr. Oscar Cavero")));

        cut.WaitForState(() => cut.FindAll("[data-testid='admin-audit-table']").Count > 0);
        Assert.NotEmpty(cut.FindAll("[data-testid='audit-clinical-redacted']"));
        Assert.Contains("RN-13", cut.Find("[data-testid='audit-rn13-notice']").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Dashboard_RenderizaKpisYCuatroGraficasApexCharts()
    {
        _reporteService.ObtenerDashboardMensualAsync(Arg.Any<DateOnly?>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([
                new DashboardResumenMensualRow
                {
                    PeriodoMes = new DateOnly(2026, 12, 1),
                    PacientesRegistradosActivos = 18,
                    CitasProgramadas = 42,
                    AtencionesRealizadas = 35,
                    IngresosBob = 6450m,
                    SaldoPendienteTotalBob = 890m
                }
            ]);

        _reporteService.ObtenerReporte04IngresosAsync(Arg.Any<DateOnly?>(), Arg.Any<DateOnly?>(), Arg.Any<MetodoPago?>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([
                new Reporte04IngresosPeriodoRow { FechaLocal = new DateOnly(2026, 12, 19), PeriodoMes = new DateOnly(2026, 12, 1), MetodoPago = "QR", Moneda = "BOB", CantidadPagos = 5, TotalIngresos = 3450m },
                new Reporte04IngresosPeriodoRow { FechaLocal = new DateOnly(2026, 12, 19), PeriodoMes = new DateOnly(2026, 12, 1), MetodoPago = "EFECTIVO", Moneda = "BOB", CantidadPagos = 6, TotalIngresos = 3000m }
            ]);

        _reporteService.ObtenerReporte08CanalAsync(Arg.Any<DateOnly?>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([
                new Reporte08CitasCanalRow { PeriodoMes = new DateOnly(2026, 12, 1), CanalReserva = "WEB", TotalCitas = 24, CitasFinalizadas = 20, CitasCanceladas = 2 }
            ]);

        _reporteService.ObtenerReporte03Async(Arg.Any<AreaAtencion?>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([
                new Reporte03ServiciosSolicitadosRow { ServicioId = Guid.NewGuid(), Codigo = "LIMP", Servicio = "Limpieza Dental", AreaAtencion = "GENERAL", PrecioReferencial = 180m, TotalSolicitudes = 15, TotalFinalizadas = 14 }
            ]);

        _reporteService.ObtenerReporte10OcupacionAsync(Arg.Any<DateOnly>(), Arg.Any<DateOnly>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([
                new Reporte10OcupacionAgendaRow { ProfesionalId = Guid.NewGuid(), Odontologo = "Dr. Oscar Cavero", Fecha = new DateOnly(2026, 12, 19), MinutosDisponibles = 480m, MinutosReservados = 360m, PorcentajeOcupacion = 75m }
            ]);

        var cut = Render<Dashboard>(p => p
            .AddCascadingValue(CreateAuthState(_adminUserId, RolCodigo.Administrador, "Dr. Oscar Cavero")));

        cut.WaitForState(() => cut.FindAll("[data-testid='dashboard-kpi-grid']").Count > 0);

        Assert.Equal("18", cut.Find("[data-testid='kpi-patients']").TextContent.Trim());
        Assert.Equal("42", cut.Find("[data-testid='kpi-scheduled']").TextContent.Trim());
        Assert.Equal("35", cut.Find("[data-testid='kpi-completed']").TextContent.Trim());
        Assert.Contains("6", cut.Find("[data-testid='kpi-income']").TextContent, StringComparison.Ordinal);
        Assert.Contains("890", cut.Find("[data-testid='kpi-pending']").TextContent, StringComparison.Ordinal);
        Assert.NotEmpty(cut.FindAll("[data-testid='chart-income-by-method']"));
        Assert.NotEmpty(cut.FindAll("[data-testid='chart-appointments-channel']"));
        Assert.NotEmpty(cut.FindAll("[data-testid='chart-top-services']"));
        Assert.NotEmpty(cut.FindAll("[data-testid='chart-occupancy']"));
    }

    [Fact]
    public async Task Reportes_Caso13_MuestraIngresosBobYCambiaAReporte10ConAvisoRN08()
    {
        _reporteService.ObtenerReporte04IngresosAsync(Arg.Any<DateOnly?>(), Arg.Any<DateOnly?>(), Arg.Any<MetodoPago?>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([
                new Reporte04IngresosPeriodoRow
                {
                    FechaLocal = new DateOnly(2026, 12, 19),
                    PeriodoMes = new DateOnly(2026, 12, 1),
                    MetodoPago = "QR",
                    Moneda = "BOB",
                    CantidadPagos = 2,
                    TotalIngresos = 530m
                }
            ]);

        _reporteService.ObtenerReporte10OcupacionAsync(Arg.Any<DateOnly>(), Arg.Any<DateOnly>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([
                new Reporte10OcupacionAgendaRow
                {
                    ProfesionalId = Guid.NewGuid(),
                    Odontologo = "Dra. Gabriela Rojas",
                    Fecha = new DateOnly(2026, 12, 19),
                    MinutosDisponibles = 300m,
                    MinutosReservados = 180m,
                    PorcentajeOcupacion = 60m
                }
            ]);

        var cut = Render<Reportes>(p => p
            .AddCascadingValue(CreateAuthState(_adminUserId, RolCodigo.Administrador, "Dr. Oscar Cavero")));

        cut.WaitForState(() => cut.FindAll("[data-testid='table-R04']").Count > 0);
        Assert.Contains("530", cut.Find("[data-testid='report-summary-badge']").TextContent, StringComparison.Ordinal);
        Assert.Contains("RN-08", cut.Find("[data-testid='report09-rn08-notice']").TextContent, StringComparison.Ordinal);

        await cut.InvokeAsync(() => cut.Find("[data-testid='tab-R10']").Click());
        cut.WaitForState(() => cut.FindAll("[data-testid='table-R10']").Count > 0);
        Assert.Contains("Dra. Gabriela Rojas", cut.Find("[data-testid='table-R10']").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReporteHistorialClinico_BloqueaPacienteSinAutorizacionClinica_RN08()
    {
        _clinicoService.ObtenerPacientesAutorizadosAsync(Arg.Any<string?>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([
                new PacienteEntity
                {
                    Id = _pacienteId,
                    CodigoPaciente = "PAC-0001",
                    Nombres = "Luis",
                    Apellidos = "Vargas"
                }
            ]);

        _reporteService.ObtenerReporte09HistorialClinicoAsync(_pacienteId, Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new AccesoClinicoDenegadoException("RN-08: No tiene autorización clínica vigente para consultar el historial de este paciente."));

        var cut = Render<ReporteHistorialClinico>(p => p
            .AddCascadingValue(CreateAuthState(_odontologoUserId, RolCodigo.Odontologo, "Dra. Noemí Flores")));

        cut.WaitForState(() => cut.FindAll("[data-testid='report09-patient-select']").Count > 0);
        cut.Find("[data-testid='report09-patient-select']").Change(_pacienteId.ToString());
        await cut.InvokeAsync(() => cut.Find("[data-testid='report09-load-btn']").Click());

        string deniedText = cut.Find("[data-testid='report09-access-denied']").TextContent;
        Assert.Contains("RN-08", deniedText, StringComparison.Ordinal);
    }
}
