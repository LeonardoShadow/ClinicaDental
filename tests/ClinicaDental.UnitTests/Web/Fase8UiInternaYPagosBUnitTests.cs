using System.Globalization;
using Bunit;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Clinico;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;
using ClinicaDental.Web.Components.Pages.Odontologo;
using ClinicaDental.Web.Components.Pages.Secretaria;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ExpedienteClinicoEntity = ClinicaDental.Domain.Entities.Clinico.ExpedienteClinico;
using ExpedienteClinicoPage = ClinicaDental.Web.Components.Pages.Odontologo.ExpedienteClinico;
using PacienteEntity = ClinicaDental.Domain.Entities.Operacion.Paciente;

namespace ClinicaDental.UnitTests.Web;

public sealed class Fase8UiInternaYPagosBUnitTests : BunitContext
{
    private readonly ICitaService _citaService = Substitute.For<ICitaService>();
    private readonly IPacienteService _pacienteService = Substitute.For<IPacienteService>();
    private readonly IClinicoService _clinicoService = Substitute.For<IClinicoService>();
    private readonly IPagoService _pagoService = Substitute.For<IPagoService>();
    private readonly IPortalPublicoService _portalService = Substitute.For<IPortalPublicoService>();

    private readonly Guid _secretariaUserId = Guid.Parse("20000000-0000-4000-8000-000000000002");
    private readonly Guid _odontologoUserId = Guid.Parse("20000000-0000-4000-8000-000000000001");
    private readonly Guid _pacienteId = Guid.Parse("50000000-0000-4000-8000-000000000001");
    private readonly Guid _citaId = Guid.Parse("60000000-0000-4000-8000-000000000001");
    private readonly Guid _cuentaId = Guid.Parse("70000000-0000-4000-8000-000000000001");

    public Fase8UiInternaYPagosBUnitTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("es");
        CultureInfo.CurrentUICulture = new CultureInfo("es");

        Services.AddLogging();
        Services.AddLocalization();
        Services.AddScoped<ToastService>();
        Services.AddSingleton(_citaService);
        Services.AddSingleton(_pacienteService);
        Services.AddSingleton(_clinicoService);
        Services.AddSingleton(_pagoService);
        Services.AddSingleton(_portalService);

        _portalService.ObtenerServiciosPublicosAsync(Arg.Any<AreaAtencion?>(), Arg.Any<CancellationToken>())
            .Returns([
                new ServicioOdontologico
                {
                    Id = Guid.Parse("30000000-0000-4000-8000-000000000001"),
                    Codigo = "CONS-GEN",
                    Nombre = "Consulta General",
                    PrecioReferencial = 150m,
                    DuracionMinutos = 30,
                    Activo = true
                }
            ]);

        _portalService.ObtenerProfesionalesPublicosAsync(Arg.Any<Guid?>(), Arg.Any<AreaAtencion?>(), Arg.Any<CancellationToken>())
            .Returns([
                new Profesional
                {
                    Id = Guid.Parse("40000000-0000-4000-8000-000000000001"),
                    ColorAgenda = "#2563EB",
                    Empleado = new Empleado { Nombres = "Oscar", Apellidos = "Cavero" }
                },
                new Profesional
                {
                    Id = Guid.Parse("40000000-0000-4000-8000-000000000002"),
                    ColorAgenda = "#0D9488",
                    Empleado = new Empleado { Nombres = "Noemí", Apellidos = "Flores" }
                },
                new Profesional
                {
                    Id = Guid.Parse("40000000-0000-4000-8000-000000000003"),
                    ColorAgenda = "#EC4899",
                    Empleado = new Empleado { Nombres = "Gabriela", Apellidos = "Rojas" }
                }
            ]);
    }

    private static Task<AuthenticationState> CreateAuthState(Guid userId, RolCodigo role, string name)
    {
        var session = new AuthUserSession(userId, $"{role.ToDbValue().ToLowerInvariant()}@clinica.local", name, role, [role], "es");
        return Task.FromResult(new AuthenticationState(AuthClaimsPrincipalFactory.CreatePrincipal(session)));
    }

    [Fact]
    public async Task AgendaConsolidada_Caso7_ConfirmaCitaWebPendiente()
    {
        var citaPendiente = new Cita
        {
            Id = _citaId,
            CodigoReserva = "CIT-2026-0007",
            PacienteId = _pacienteId,
            ProfesionalId = Guid.Parse("40000000-0000-4000-8000-000000000001"),
            ServicioId = Guid.Parse("30000000-0000-4000-8000-000000000001"),
            FechaHoraInicio = DateTimeOffset.UtcNow.AddHours(2),
            FechaHoraFin = DateTimeOffset.UtcNow.AddHours(2.5),
            Estado = EstadoCita.Pendiente,
            CanalReserva = CanalReserva.Web,
            PrecioAcordado = 150m,
            Paciente = new PacienteEntity { Id = _pacienteId, Nombres = "Carlos", Apellidos = "Mendoza" },
            Profesional = new Profesional { ColorAgenda = "#2563EB", Empleado = new Empleado { Nombres = "Oscar", Apellidos = "Cavero" } },
            Servicio = new ServicioOdontologico { Nombre = "Consulta General" }
        };

        _citaService.ObtenerAgendaAsync(
                Arg.Any<DateTimeOffset>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<Guid?>(),
                Arg.Any<EstadoCita?>(),
                Arg.Any<ActorContexto>(),
                Arg.Any<CancellationToken>())
            .Returns([citaPendiente]);

        _citaService.CambiarEstadoCitaAsync(
                _citaId,
                EstadoCita.Confirmada,
                Arg.Any<string?>(),
                Arg.Any<ActorContexto>(),
                Arg.Any<CancellationToken>())
            .Returns(citaPendiente);

        IRenderedComponent<AgendaConsolidada> cut = Render<AgendaConsolidada>(p =>
            p.AddCascadingValue(CreateAuthState(_secretariaUserId, RolCodigo.Secretaria, "Secretaria Recepción")));

        Assert.Contains("#2563EB", cut.Markup);
        Assert.Contains("#0D9488", cut.Markup);
        Assert.Contains("#EC4899", cut.Markup);
        Assert.Contains("CIT-2026-0007", cut.Markup);

        await cut.Find("[data-testid='btn-confirmar-CIT-2026-0007']").ClickAsync();

        await _citaService.Received(1).CambiarEstadoCitaAsync(
            _citaId,
            EstadoCita.Confirmada,
            Arg.Any<string?>(),
            Arg.Is<ActorContexto>(a => a.UsuarioId == _secretariaUserId && a.EsSecretaria),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void PacientesTutores_RN06_MuestraSeccionTutorParaMenoresYCeroDatosClinicos()
    {
        _pacienteService.BuscarPacientesAsync(
                Arg.Any<string?>(),
                Arg.Any<bool?>(),
                Arg.Any<int>(),
                Arg.Any<ActorContexto>(),
                Arg.Any<CancellationToken>())
            .Returns([
                new PacienteEntity
                {
                    Id = _pacienteId,
                    CodigoPaciente = "PAC-001",
                    Nombres = "Mateo",
                    Apellidos = "Mendoza",
                    FechaNacimiento = DateOnly.FromDateTime(DateTime.Today.AddYears(-7)),
                    EsMenor = true
                }
            ]);

        IRenderedComponent<PacientesTutores> cut = Render<PacientesTutores>(p =>
            p.AddCascadingValue(CreateAuthState(_secretariaUserId, RolCodigo.Secretaria, "Secretaria Recepción")));

        Assert.Contains("PAC-001", cut.Markup);
        Assert.DoesNotContain("expediente", cut.Markup, StringComparison.OrdinalIgnoreCase);

        cut.Find("[data-testid='btn-nuevo-paciente']").Click();
        cut.Find("#pac-dob").Change(DateOnly.FromDateTime(DateTime.Today.AddYears(-8)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        Assert.NotNull(cut.Find("[data-testid='tutor-section-rn06']"));
    }

    [Fact]
    public void ExpedienteClinico_Caso12_BloqueaAccesoNoAutorizadoPorUrlDirecta()
    {
        _clinicoService.ObtenerExpedienteCompletoAsync(
                _pacienteId,
                Arg.Any<ActorContexto>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new AccesoClinicoDenegadoException("RN-08: Acceso clínico denegado para este odontólogo."));

        IRenderedComponent<ExpedienteClinicoPage> cut = Render<ExpedienteClinicoPage>(p => p
            .AddCascadingValue(CreateAuthState(_odontologoUserId, RolCodigo.Odontologo, "Dr. Oscar Cavero"))
            .Add(c => c.PacienteId, _pacienteId));

        Assert.NotNull(cut.Find("[data-testid='clinical-access-denied']"));
        Assert.DoesNotContain("expediente-timeline", cut.Markup);
    }

    [Fact]
    public void ExpedienteClinico_Autorizado_MuestraAlertaAlergiasYLineaDeTiempo()
    {
        var resumen = new ExpedienteResumenDto(
            Expediente: new ExpedienteClinicoEntity
            {
                Id = Guid.NewGuid(),
                PacienteId = _pacienteId,
                NumeroExpediente = "EXP-2026-0001",
                Alergias = "Penicilina"
            },
            Consentimientos: [],
            Atenciones: [],
            PlanesTratamiento: [],
            LineaTiempo: [
                new Reporte09HistorialAtencionRow
                {
                    AtencionId = Guid.NewGuid(),
                    NumeroExpediente = "EXP-2026-0001",
                    PacienteId = _pacienteId,
                    Paciente = "Carlos Mendoza",
                    Odontologo = "Dr. Oscar Cavero",
                    FechaAtencion = DateTimeOffset.UtcNow,
                    MotivoConsulta = "Dolor molar",
                    EvaluacionClinica = "Caries profunda en pieza 16",
                    DiagnosticosResumen = "K02.1 Caries de la dentina (FDI 16)"
                }
            ]);

        _clinicoService.ObtenerExpedienteCompletoAsync(_pacienteId, Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns(resumen);
        _pacienteService.ObtenerPacienteAutorizadoAsync(_pacienteId, Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns(new PacienteEntity { Id = _pacienteId, CodigoPaciente = "PAC-001", Nombres = "Carlos", Apellidos = "Mendoza", FechaNacimiento = new DateOnly(1990, 5, 1) });

        IRenderedComponent<ExpedienteClinicoPage> cut = Render<ExpedienteClinicoPage>(p => p
            .AddCascadingValue(CreateAuthState(_odontologoUserId, RolCodigo.Odontologo, "Dr. Oscar Cavero"))
            .Add(c => c.PacienteId, _pacienteId));

        Assert.Contains("Penicilina", cut.Find("[data-testid='alergias-banner']").TextContent);
        Assert.Contains("K02.1 Caries de la dentina", cut.Find("[data-testid='expediente-timeline']").TextContent);
    }

    [Fact]
    public async Task RegistrarAtencion_Caso9_ValidaPiezaFdiYFinalizaCita()
    {
        _citaService.ObtenerPorIdAsync(_citaId, Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns(new Cita
            {
                Id = _citaId,
                CodigoReserva = "CIT-2026-0009",
                PacienteId = _pacienteId,
                MotivoConsultaInicial = "Control y dolor molar"
            });

        _clinicoService.ObtenerExpedienteCompletoAsync(_pacienteId, Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns(new ExpedienteResumenDto(new ExpedienteClinicoEntity { PacienteId = _pacienteId, NumeroExpediente = "EXP-001" }, [], [], [], []));

        _pacienteService.ObtenerPacienteAutorizadoAsync(_pacienteId, Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns(new PacienteEntity { Id = _pacienteId, Nombres = "Carlos", Apellidos = "Mendoza", FechaNacimiento = new DateOnly(1990, 5, 1) });

        _clinicoService.RegistrarAtencionAsync(Arg.Any<RegistrarAtencionRequest>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns(new AtencionClinica { Id = Guid.NewGuid() });

        IRenderedComponent<RegistrarAtencion> cut = Render<RegistrarAtencion>(p => p
            .AddCascadingValue(CreateAuthState(_odontologoUserId, RolCodigo.Odontologo, "Dr. Oscar Cavero"))
            .Add(c => c.CitaId, _citaId));

        cut.Find("#at-eval").Change("Evaluación clínica completa con radiografía.");
        cut.Find("[data-testid='btn-add-diagnostico']").Click();

        // Primero probamos pieza FDI inválida (99)
        cut.Find("[data-testid='diagnosticos-list'] input[type='number']").Change("99");
        Assert.NotNull(cut.Find("[data-testid='fdi-invalid-warning']"));

        // Corregimos a pieza FDI válida (16) y guardamos finalizando la cita
        cut.Find("[data-testid='diagnosticos-list'] input[type='number']").Change("16");
        cut.FindAll("[data-testid='diagnosticos-list'] input[type='text']")[1].Change("Caries dental");

        await cut.Find("[data-testid='btn-guardar-atencion']").ClickAsync();

        await _clinicoService.Received(1).RegistrarAtencionAsync(
            Arg.Is<RegistrarAtencionRequest>(r =>
                r.PacienteId == _pacienteId
                && r.CitaId == _citaId
                && r.FinalizarCita
                && r.Diagnosticos != null
                && r.Diagnosticos.Count == 1
                && r.Diagnosticos[0].PiezaDentalFdi == 16),
            Arg.Any<ActorContexto>(),
            Arg.Any<CancellationToken>());

        NavigationManager nav = Services.GetRequiredService<NavigationManager>();
        Assert.EndsWith($"/clinico/expediente/{_pacienteId}", nav.Uri, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CobrosPagos_Caso10_RegistraPagoParcialBobYAbreComprobante()
    {
        var cuentaInicial = new CuentaCobro
        {
            Id = _cuentaId,
            NumeroCuenta = "CTA-2026-0010",
            PacienteId = _pacienteId,
            Subtotal = 530m,
            TotalNeto = 530m,
            TotalPagado = 0m,
            SaldoPendiente = 530m,
            Estado = EstadoCuentaCobro.Pendiente,
            Paciente = new PacienteEntity { Id = _pacienteId, Nombres = "Carlos", Apellidos = "Mendoza" }
        };

        var cuentaActualizada = new CuentaCobro
        {
            Id = _cuentaId,
            NumeroCuenta = "CTA-2026-0010",
            PacienteId = _pacienteId,
            Subtotal = 530m,
            TotalNeto = 530m,
            TotalPagado = 200m,
            SaldoPendiente = 330m,
            Estado = EstadoCuentaCobro.Parcial,
            Paciente = cuentaInicial.Paciente
        };

        var comprobante = new ComprobanteInternoDto(
            NumeroComprobante: "CMP-2026-0010",
            NumeroCuenta: "CTA-2026-0010",
            NombrePaciente: "Carlos Mendoza",
            MontoPagado: 200m,
            Moneda: "BOB",
            MetodoPago: MetodoPago.Qr,
            FechaPago: DateTimeOffset.UtcNow,
            TotalCuentaNeto: 530m,
            TotalPagadoAcumulado: 200m,
            SaldoPendienteActual: 330m,
            ReferenciaOperacion: "QR-9988");

        _pacienteService.BuscarPacientesAsync(Arg.Any<string?>(), Arg.Any<bool?>(), Arg.Any<int>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([cuentaInicial.Paciente]);

        _pagoService.ObtenerCuentasConSaldoPendienteAsync(Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([cuentaInicial]);

        _pagoService.ObtenerCuentaPorIdAsync(_cuentaId, Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns(cuentaInicial, cuentaActualizada);

        _pagoService.RegistrarPagoAsync(Arg.Any<RegistrarPagoRequest>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns(new PagoRegistradoDto(
                new Pago { Id = Guid.NewGuid(), NumeroComprobante = "CMP-2026-0010", Monto = 200m, MetodoPago = MetodoPago.Qr },
                cuentaActualizada,
                comprobante));

        IRenderedComponent<CobrosPagos> cut = Render<CobrosPagos>(p =>
            p.AddCascadingValue(CreateAuthState(_secretariaUserId, RolCodigo.Secretaria, "Secretaria Recepción")));

        await cut.Find("[data-testid='cuenta-card-CTA-2026-0010']").ClickAsync();
        cut.Find("[data-testid='input-pago-monto']").Change("200");
        cut.Find("[data-testid='select-pago-metodo']").Change(MetodoPago.Qr.ToString());

        await cut.Find("[data-testid='btn-registrar-pago']").ClickAsync();

        Assert.NotNull(cut.Find("[data-testid='comprobante-modal']"));
        Assert.Contains("CMP-2026-0010", cut.Find("[data-testid='receipt-number']").TextContent);
        Assert.Contains("200", cut.Find("[data-testid='receipt-amount']").TextContent);
        Assert.Contains("330", cut.Find("[data-testid='receipt-balance']").TextContent);
    }
}
