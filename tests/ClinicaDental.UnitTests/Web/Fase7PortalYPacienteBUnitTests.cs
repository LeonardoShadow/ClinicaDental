using System.Globalization;
using System.Security.Claims;
using Bunit;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;
using ClinicaDental.Web.Components.Common;
using ClinicaDental.Web.Components.Pages;
using ClinicaDental.Web.Components.Pages.Paciente;
using ClinicaDental.Web.Components.Pages.Portal;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using PacienteEntity = ClinicaDental.Domain.Entities.Operacion.Paciente;

namespace ClinicaDental.UnitTests.Web;

public sealed class Fase7PortalYPacienteBUnitTests : BunitContext
{
    private sealed class StubAntiforgeryStateProvider : AntiforgeryStateProvider
    {
        public override AntiforgeryRequestToken? GetAntiforgeryToken() =>
            new("test-token", "__RequestVerificationToken");
    }

    private readonly IPortalPublicoService _portalService = Substitute.For<IPortalPublicoService>();
    private readonly ICitaService _citaService = Substitute.For<ICitaService>();
    private readonly IPacienteService _pacienteService = Substitute.For<IPacienteService>();

    private readonly ServicioOdontologico _servicioGeneral;
    private readonly ServicioOdontologico _servicioInfantil;
    private readonly Profesional _drOscar;
    private readonly Profesional _draGabriela;
    private readonly HorarioDisponibleRow _slot0900;
    private readonly PacienteEntity _pacientePropio;
    private readonly PacienteEntity _dependienteMenor;
    private readonly Guid _usuarioPacienteId = Guid.Parse("20000000-0000-4000-8000-000000000010");

    public Fase7PortalYPacienteBUnitTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("es");
        CultureInfo.CurrentUICulture = new CultureInfo("es");

        Services.AddLogging();
        Services.AddLocalization();
        Services.AddScoped<ToastService>();
        Services.AddScoped<AntiforgeryStateProvider, StubAntiforgeryStateProvider>();
        Services.AddSingleton(_portalService);
        Services.AddSingleton(_citaService);
        Services.AddSingleton(_pacienteService);

        _servicioGeneral = new ServicioOdontologico
        {
            Id = Guid.Parse("30000000-0000-4000-8000-000000000001"),
            Codigo = "CONS-GEN",
            Nombre = "Consulta Odontológica General",
            Descripcion = "Evaluación integral y diagnóstico.",
            AreaAtencion = AreaAtencion.General,
            DuracionMinutos = 30,
            PrecioReferencial = 150m,
            VisiblePortal = true,
            Activo = true
        };

        _servicioInfantil = new ServicioOdontologico
        {
            Id = Guid.Parse("30000000-0000-4000-8000-000000000002"),
            Codigo = "PED-CTRL",
            Nombre = "Control Odontopediátrico",
            Descripcion = "Revisión preventiva infantil sin miedo.",
            AreaAtencion = AreaAtencion.Infantil,
            DuracionMinutos = 30,
            PrecioReferencial = 180m,
            RequiereConsentimiento = true,
            VisiblePortal = true,
            Activo = true
        };

        _drOscar = new Profesional
        {
            Id = Guid.Parse("40000000-0000-4000-8000-000000000001"),
            MatriculaProfesional = "MP-1001",
            ColorAgenda = "#2563EB",
            Biografia = "Director clínico con experiencia en odontología general.",
            VisiblePortal = true,
            Activo = true,
            Empleado = new Empleado { Nombres = "Oscar", Apellidos = "Cavero" },
            EspecialidadPrincipal = new Especialidad { Nombre = "Odontología General", EsPediatrica = false, Activo = true }
        };
        _drOscar.ProfesionalServicios.Add(new ProfesionalServicio
        {
            ProfesionalId = _drOscar.Id,
            ServicioId = _servicioGeneral.Id,
            Servicio = _servicioGeneral,
            Habilitado = true
        });

        _draGabriela = new Profesional
        {
            Id = Guid.Parse("40000000-0000-4000-8000-000000000002"),
            MatriculaProfesional = "MP-2002",
            ColorAgenda = "#EC4899",
            Biografia = "Especialista en odontopediatría y prevención infantil.",
            VisiblePortal = true,
            Activo = true,
            Empleado = new Empleado { Nombres = "Gabriela", Apellidos = "Rojas" },
            EspecialidadPrincipal = new Especialidad { Nombre = "Odontopediatría", EsPediatrica = true, Activo = true }
        };
        _draGabriela.ProfesionalServicios.Add(new ProfesionalServicio
        {
            ProfesionalId = _draGabriela.Id,
            ServicioId = _servicioInfantil.Id,
            Servicio = _servicioInfantil,
            Habilitado = true
        });

        DateTimeOffset startUtc = new(2026, 12, 22, 13, 0, 0, TimeSpan.Zero);
        _slot0900 = new HorarioDisponibleRow
        {
            HoraInicioLocal = new TimeOnly(9, 0),
            HoraFinLocal = new TimeOnly(9, 30),
            FechaHoraInicio = startUtc,
            FechaHoraFin = startUtc.AddMinutes(30)
        };

        _pacientePropio = new PacienteEntity
        {
            Id = Guid.Parse("50000000-0000-4000-8000-000000000001"),
            UsuarioId = _usuarioPacienteId,
            CodigoPaciente = "PAC-0001",
            Nombres = "Carlos",
            Apellidos = "Mendoza",
            DocumentoIdentidad = "7654321",
            FechaNacimiento = new DateOnly(1990, 5, 10),
            Telefono = "70012345",
            Email = "carlos@ejemplo.bo",
            EsMenor = false
        };

        var tutorId = Guid.Parse("50000000-0000-4000-8000-000000000099");
        _dependienteMenor = new PacienteEntity
        {
            Id = Guid.Parse("50000000-0000-4000-8000-000000000002"),
            CodigoPaciente = "PAC-0002",
            Nombres = "Mateo",
            Apellidos = "Mendoza",
            FechaNacimiento = new DateOnly(2019, 8, 15),
            EsMenor = true
        };
        _dependienteMenor.PacienteTutores.Add(new PacienteTutor
        {
            PacienteId = _dependienteMenor.Id,
            TutorId = tutorId,
            Parentesco = ParentescoTutor.Padre,
            EsPrincipal = true
        });

        ConfigureDefaultMocks();
    }

    private void ConfigureDefaultMocks()
    {
        var config = new ConfiguracionClinica
        {
            NombreClinica = "Clínica Dental Cavero",
            DescripcionInstitucional = "Atención odontológica integral.",
            SeccionOdontopediatria = "Cuidado especializado para niños.",
            Direccion = "Av. Arce 123, La Paz",
            TelefonoContacto = "22445566",
            EmailContacto = "contacto@clinicadental.bo",
            HorarioAtencionTexto = "Lun-Sáb 08:30 - 19:00"
        };

        _portalService.ObtenerResumenPortalAsync(Arg.Any<CancellationToken>())
            .Returns(new PortalResumenDto(
                config,
                [new ContenidoPortal { Titulo = "Bioseguridad", Contenido = "Protocolos certificados." }],
                [_servicioGeneral, _servicioInfantil],
                [_drOscar, _draGabriela]));

        _portalService.ObtenerServiciosPublicosAsync(null, Arg.Any<CancellationToken>())
            .Returns([_servicioGeneral, _servicioInfantil]);

        _portalService.ObtenerServiciosPublicosAsync(AreaAtencion.Infantil, Arg.Any<CancellationToken>())
            .Returns([_servicioInfantil]);

        _portalService.ObtenerProfesionalesPublicosAsync(null, null, Arg.Any<CancellationToken>())
            .Returns([_drOscar, _draGabriela]);

        _portalService.ObtenerProfesionalesPublicosAsync(null, AreaAtencion.Infantil, Arg.Any<CancellationToken>())
            .Returns([_draGabriela]);

        _portalService.ObtenerProfesionalesPublicosAsync(_servicioGeneral.Id, null, Arg.Any<CancellationToken>())
            .Returns([_drOscar]);

        _portalService.ObtenerProfesionalesPublicosAsync(_servicioInfantil.Id, null, Arg.Any<CancellationToken>())
            .Returns([_draGabriela]);

        _citaService.ObtenerHorariosDisponiblesAsync(
                Arg.Any<Guid>(),
                Arg.Any<Guid>(),
                Arg.Any<DateOnly>(),
                Arg.Any<int?>(),
                Arg.Any<CancellationToken>())
            .Returns([_slot0900]);

        _pacienteService.ObtenerPerfilPropioAsync(_usuarioPacienteId, Arg.Any<CancellationToken>())
            .Returns(_pacientePropio);

        _pacienteService.ObtenerDependientesAsync(_usuarioPacienteId, Arg.Any<CancellationToken>())
            .Returns([_dependienteMenor]);
    }

    private Task<AuthenticationState> CreatePatientAuthState()
    {
        var session = new AuthUserSession(
            UsuarioId: _usuarioPacienteId,
            Email: "carlos@ejemplo.bo",
            NombreMostrar: "Carlos Mendoza",
            RolActivo: RolCodigo.Paciente,
            RolesAsignados: [RolCodigo.Paciente],
            IdiomaPreferido: "es");

        return Task.FromResult(new AuthenticationState(AuthClaimsPrincipalFactory.CreatePrincipal(session)));
    }

    private static Task<AuthenticationState> CreateAnonymousAuthState() =>
        Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));

    [Fact]
    public void Home_RenderizaServiciosProfesionalesBannerInfantilYContactoDesdeBd()
    {
        IRenderedComponent<Home> cut = Render<Home>();

        Assert.Contains("Consulta Odontológica General", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Oscar Cavero", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("images/dr_oscar_cavero.jpg", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("images/odontopediatria.jpg", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("Av. Arce 123, La Paz", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Servicios_FiltraCorrectamentePorAreaGeneralEInfantil()
    {
        IRenderedComponent<Servicios> cut = Render<Servicios>();

        Assert.Equal(2, cut.FindAll("[data-testid='servicio-card']").Count);

        cut.Find("[data-testid='filter-area-infantil']").Click();
        Assert.Single(cut.FindAll("[data-testid='servicio-card']"));
        Assert.Contains("Control Odontopediátrico", cut.Markup, StringComparison.Ordinal);

        cut.Find("[data-testid='filter-area-general']").Click();
        Assert.Single(cut.FindAll("[data-testid='servicio-card']"));
        Assert.Contains("Consulta Odontológica General", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void ProfesionalesYOdontopediatria_RenderizanRetratosYGuiaRn06()
    {
        IRenderedComponent<Profesionales> profCut = Render<Profesionales>();
        Assert.Equal(2, profCut.FindAll("[data-testid='profesional-card']").Count);
        Assert.Contains("MP-1001", profCut.Markup, StringComparison.Ordinal);
        Assert.Contains("images/dra_gabriela_rojas.jpg", profCut.Markup, StringComparison.Ordinal);

        IRenderedComponent<Odontopediatria> pedCut = Render<Odontopediatria>();
        Assert.NotEmpty(pedCut.FindAll("[data-testid='pediatric-rn06-info']"));
        Assert.Contains("Control Odontopediátrico", pedCut.Markup, StringComparison.Ordinal);
        Assert.Contains("Gabriela Rojas", pedCut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void SlotPicker_CargaSlotsYEmiteSeleccion()
    {
        HorarioDisponibleRow? selected = null;

        IRenderedComponent<SlotPicker> cut = Render<SlotPicker>(p => p
            .Add(x => x.ProfesionalId, _drOscar.Id)
            .Add(x => x.ServicioId, _servicioGeneral.Id)
            .Add(x => x.SelectedDate, new DateOnly(2026, 12, 22))
            .Add(x => x.SelectedSlotChanged, EventCallback.Factory.Create<HorarioDisponibleRow?>(this, s => selected = s)));

        cut.Find("[data-testid='slot-btn-0900']").Click();

        Assert.NotNull(selected);
        Assert.Equal(new TimeOnly(9, 0), selected!.HoraInicioLocal);
    }

    [Fact]
    public void ReservarCita_UsuarioAnonimoExplora3PasosYVeLoginIntegradoConservandoSlot()
    {
        IRenderedComponent<ReservarCita> cut = Render<ReservarCita>(p =>
            p.AddCascadingValue(CreateAnonymousAuthState()));

        // Paso 1 -> seleccionar servicio general
        cut.Find("[data-testid='booking-service-CONS-GEN']").Click();

        // Paso 2 -> seleccionar Dr. Oscar Cavero
        cut.Find($"[data-testid='booking-prof-{_drOscar.Id}']").Click();

        // Paso 3 -> seleccionar slot 09:00 y continuar
        cut.Find("[data-testid='slot-btn-0900']").Click();
        cut.Find("[data-testid='booking-continue-step4']").Click();

        // Paso 4 -> muestra gate de Login/Registro con returnUrl preservando servicio, profesional y slot
        Assert.NotEmpty(cut.FindAll("[data-testid='booking-auth-gate']"));
        string returnUrl = cut.Find("form[data-testid='booking-inline-login'] input[name='returnUrl']").GetAttribute("value") ?? string.Empty;
        Assert.Contains($"servicioId={_servicioGeneral.Id}", returnUrl, StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"profesionalId={_drOscar.Id}", returnUrl, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("step=4", returnUrl, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReservarCita_Caso5_PacienteAutenticadoReservaParaDependienteMenor()
    {
        _citaService.CrearCitaAsync(Arg.Any<CrearCitaRequest>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns(new Cita
            {
                Id = Guid.NewGuid(),
                CodigoReserva = "CIT-2026-0055",
                PacienteId = _dependienteMenor.Id,
                ProfesionalId = _draGabriela.Id,
                ServicioId = _servicioInfantil.Id,
                FechaHoraInicio = _slot0900.FechaHoraInicio,
                FechaHoraFin = _slot0900.FechaHoraFin,
                Estado = EstadoCita.Pendiente
            });

        IRenderedComponent<ReservarCita> cut = Render<ReservarCita>(p =>
            p.AddCascadingValue(CreatePatientAuthState()));

        // Paso 1: servicio infantil -> Paso 2: Dra. Gabriela -> Paso 3: slot 09:00 -> Paso 4
        cut.Find("[data-testid='booking-service-PED-CTRL']").Click();
        cut.Find($"[data-testid='booking-prof-{_draGabriela.Id}']").Click();
        cut.Find("[data-testid='slot-btn-0900']").Click();
        cut.Find("[data-testid='booking-continue-step4']").Click();

        // Confirmar cita para el dependiente menor preseleccionado
        cut.Find("[data-testid='booking-confirm-btn']").Click();

        Assert.NotEmpty(cut.FindAll("[data-testid='booking-success']"));
        Assert.Contains("CIT-2026-0055", cut.Markup, StringComparison.Ordinal);

        _citaService.Received(1).CrearCitaAsync(
            Arg.Is<CrearCitaRequest>(r =>
                r.PacienteId == _dependienteMenor.Id
                && r.ProfesionalId == _draGabriela.Id
                && r.ServicioId == _servicioInfantil.Id
                && r.CanalReserva == CanalReserva.Web),
            Arg.Is<ActorContexto>(a => a.UsuarioId == _usuarioPacienteId && a.EsPaciente),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void ReservarCita_Conflicto23P01_MuestraErrorYRegresaAlPaso3ConSlotsActualizados()
    {
        _citaService.CrearCitaAsync(Arg.Any<CrearCitaRequest>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HorarioOcupadoException("Slot ocupado concurrentemente (23P01)."));

        IRenderedComponent<ReservarCita> cut = Render<ReservarCita>(p =>
            p.AddCascadingValue(CreatePatientAuthState()));

        cut.Find("[data-testid='booking-service-CONS-GEN']").Click();
        cut.Find($"[data-testid='booking-prof-{_drOscar.Id}']").Click();
        cut.Find("[data-testid='slot-btn-0900']").Click();
        cut.Find("[data-testid='booking-continue-step4']").Click();
        cut.Find("[data-testid='booking-confirm-btn']").Click();

        Assert.NotEmpty(cut.FindAll("[data-testid='booking-error']"));
        Assert.Contains("RN-15", cut.Markup, StringComparison.Ordinal);
        Assert.NotEmpty(cut.FindAll("[data-testid='booking-step-3']"));
    }

    [Fact]
    public void MisCitas_MuestraCitasPropiasYDependientesYPermiteCancelar()
    {
        var citaPropia = new Cita
        {
            Id = Guid.NewGuid(),
            CodigoReserva = "CIT-OWN-01",
            PacienteId = _pacientePropio.Id,
            ProfesionalId = _drOscar.Id,
            ServicioId = _servicioGeneral.Id,
            Servicio = _servicioGeneral,
            Profesional = _drOscar,
            FechaHoraInicio = _slot0900.FechaHoraInicio,
            FechaHoraFin = _slot0900.FechaHoraFin,
            PrecioAcordado = 150m,
            Estado = EstadoCita.Confirmada
        };

        var citaMenor = new Cita
        {
            Id = Guid.NewGuid(),
            CodigoReserva = "CIT-DEP-02",
            PacienteId = _dependienteMenor.Id,
            ProfesionalId = _draGabriela.Id,
            ServicioId = _servicioInfantil.Id,
            Servicio = _servicioInfantil,
            Profesional = _draGabriela,
            FechaHoraInicio = _slot0900.FechaHoraInicio.AddDays(1),
            FechaHoraFin = _slot0900.FechaHoraFin.AddDays(1),
            PrecioAcordado = 180m,
            Estado = EstadoCita.Pendiente
        };

        _citaService.ObtenerCitasPacienteAsync(_pacientePropio.Id, Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([citaPropia]);
        _citaService.ObtenerCitasPacienteAsync(_dependienteMenor.Id, Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns([citaMenor]);
        _citaService.CambiarEstadoCitaAsync(citaPropia.Id, EstadoCita.Cancelada, Arg.Any<string?>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns(citaPropia);

        IRenderedComponent<MisCitas> cut = Render<MisCitas>(p =>
            p.AddCascadingValue(CreatePatientAuthState()));

        Assert.Contains("CIT-OWN-01", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("CIT-DEP-02", cut.Markup, StringComparison.Ordinal);

        cut.Find("[data-testid='citas-filter-dependents']").Click();
        Assert.DoesNotContain("CIT-OWN-01", cut.Markup, StringComparison.Ordinal);
        Assert.Contains("CIT-DEP-02", cut.Markup, StringComparison.Ordinal);

        cut.Find("[data-testid='citas-filter-all']").Click();
        cut.Find("[data-testid='cita-cancel-CIT-OWN-01']").Click();
        cut.Find("[data-testid='confirm-modal-confirm']").Click();

        _citaService.Received(1).CambiarEstadoCitaAsync(
            citaPropia.Id,
            EstadoCita.Cancelada,
            Arg.Any<string?>(),
            Arg.Is<ActorContexto>(a => a.UsuarioId == _usuarioPacienteId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void MisDependientesYPerfil_RenderizanYGuardanCambios()
    {
        _pacienteService.RegistrarDependienteMenorAsync(Arg.Any<RegistrarDependienteRequest>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns(_dependienteMenor);

        IRenderedComponent<MisDependientes> depCut = Render<MisDependientes>(p =>
            p.AddCascadingValue(CreatePatientAuthState()));

        Assert.Contains("Mateo Mendoza", depCut.Markup, StringComparison.Ordinal);
        depCut.Find("[data-testid='dep-nombres']").Change("Sofía");
        depCut.Find("[data-testid='dep-apellidos']").Change("Mendoza");
        depCut.Find("[data-testid='dependiente-form']").Submit();

        _pacienteService.Received(1).RegistrarDependienteMenorAsync(
            Arg.Is<RegistrarDependienteRequest>(r => r.Nombres == "Sofía" && r.Apellidos == "Mendoza"),
            Arg.Is<ActorContexto>(a => a.UsuarioId == _usuarioPacienteId),
            Arg.Any<CancellationToken>());

        _pacienteService.ActualizarPacienteAsync(_pacientePropio.Id, Arg.Any<ActualizarPacienteRequest>(), Arg.Any<ActorContexto>(), Arg.Any<CancellationToken>())
            .Returns(_pacientePropio);

        IRenderedComponent<Perfil> perfilCut = Render<Perfil>(p =>
            p.AddCascadingValue(CreatePatientAuthState()));

        Assert.Contains("PAC-0001", perfilCut.Markup, StringComparison.Ordinal);
        perfilCut.Find("[data-testid='perf-telefono']").Change("77788899");
        perfilCut.Find("[data-testid='perfil-form']").Submit();

        _pacienteService.Received(1).ActualizarPacienteAsync(
            _pacientePropio.Id,
            Arg.Is<ActualizarPacienteRequest>(r => r.Telefono == "77788899"),
            Arg.Is<ActorContexto>(a => a.UsuarioId == _usuarioPacienteId),
            Arg.Any<CancellationToken>());
    }
}
