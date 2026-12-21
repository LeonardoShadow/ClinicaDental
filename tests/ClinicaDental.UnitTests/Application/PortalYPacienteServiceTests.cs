using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Application.Security;
using ClinicaDental.Application.Services.Pacientes;
using ClinicaDental.Application.Services.Portal;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using NSubstitute;

namespace ClinicaDental.UnitTests.Application;

public sealed class PortalYPacienteServiceTests
{
    [Fact]
    public async Task PortalPublico_ServicioInfantil_FiltraSoloOdontopediatrasHabilitados_Caso5_RN04_RN05()
    {
        var servicioInfantilId = Guid.NewGuid();
        var servicioInfantil = new ServicioOdontologico
        {
            Id = servicioInfantilId,
            Codigo = "ODP-01",
            Nombre = "Consulta Odontopediátrica",
            AreaAtencion = AreaAtencion.Infantil,
            Activo = true,
            VisiblePortal = true
        };

        var drGeneral = new Profesional
        {
            Id = Guid.NewGuid(),
            Activo = true,
            VisiblePortal = true,
            EspecialidadPrincipal = new Especialidad { Id = 1, Codigo = "GEN", Nombre = "General", EsPediatrica = false, Activo = true }
        };
        drGeneral.ProfesionalServicios.Add(new ProfesionalServicio
        {
            ProfesionalId = drGeneral.Id,
            ServicioId = servicioInfantilId,
            Habilitado = true
        });

        var draPediatra = new Profesional
        {
            Id = Guid.NewGuid(),
            Activo = true,
            VisiblePortal = true,
            EspecialidadPrincipal = new Especialidad { Id = 2, Codigo = "PED", Nombre = "Odontopediatría", EsPediatrica = true, Activo = true }
        };
        draPediatra.ProfesionalServicios.Add(new ProfesionalServicio
        {
            ProfesionalId = draPediatra.Id,
            ServicioId = servicioInfantilId,
            Habilitado = true
        });

        var uow = Substitute.For<IUnitOfWork>();
        var citasRepo = Substitute.For<ICitaRepository>();
        uow.Citas.Returns(citasRepo);

        citasRepo.GetProfesionalesActivosAsync(true, Arg.Any<CancellationToken>())
            .Returns([drGeneral, draPediatra]);
        citasRepo.GetServiciosActivosAsync(null, false, Arg.Any<CancellationToken>())
            .Returns([servicioInfantil]);

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);

        var service = new PortalPublicoService(factory);
        var resultado = await service.ObtenerProfesionalesPublicosAsync(servicioId: servicioInfantilId);

        Assert.Single(resultado);
        Assert.Equal(draPediatra.Id, resultado[0].Id);
    }

    [Fact]
    public async Task PacienteService_RegistrarPacienteNuevo_Caso1_AuditaYRetornaPaciente()
    {
        var secretaria = new ActorContexto(Guid.NewGuid(), RolCodigo.Secretaria.ToDbValue());
        var uow = Substitute.For<IUnitOfWork>();
        var pacRepo = Substitute.For<IPacienteRepository>();
        uow.Pacientes.Returns(pacRepo);

        uow.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Paciente>>>(), Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Func<CancellationToken, Task<Paciente>>>()(CancellationToken.None));

        pacRepo.AddPacienteAsync(Arg.Any<Paciente>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var p = ci.Arg<Paciente>();
                p.Id = Guid.NewGuid();
                p.CodigoPaciente = "PAC-0001";
                return p;
            });

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();

        var service = new PacienteService(factory, audit, TimeProvider.System);
        var creado = await service.RegistrarPacienteAsync(
            new RegistrarPacienteRequest(
                Nombres: "Carlos",
                Apellidos: "Mendoza",
                FechaNacimiento: new DateOnly(1995, 5, 10),
                DocumentoIdentidad: "7894561",
                Telefono: "70012345"),
            secretaria);

        Assert.NotEqual(Guid.Empty, creado.Id);
        Assert.False(creado.EsMenor);
        await audit.Received(1).LogAsync(
            Arg.Is<AuditEntryRequest>(e => e.Accion == AccionAuditoria.Insert && e.Entidad == "pacientes"),
            Arg.Any<AuditContext>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PacienteService_ConsultarOtroPacienteSinVinculo_BloqueaBOLA_RN09()
    {
        var usuarioPaciente = Guid.NewGuid();
        var otroPacienteId = Guid.NewGuid();
        var actor = new ActorContexto(usuarioPaciente, RolCodigo.Paciente.ToDbValue());

        var uow = Substitute.For<IUnitOfWork>();
        var pacRepo = Substitute.For<IPacienteRepository>();
        uow.Pacientes.Returns(pacRepo);

        pacRepo.GetByIdAsync(otroPacienteId, Arg.Any<CancellationToken>())
            .Returns(new Paciente { Id = otroPacienteId, UsuarioId = Guid.NewGuid(), Nombres = "Otro", Apellidos = "Paciente" });
        pacRepo.GetDependientesPorTutorUsuarioIdAsync(usuarioPaciente, Arg.Any<CancellationToken>())
            .Returns([]);

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();

        var service = new PacienteService(factory, audit, TimeProvider.System);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            service.ObtenerPacienteAutorizadoAsync(otroPacienteId, actor));

        Assert.Equal("ACCESO_DENEGADO", ex.CodigoError);
        Assert.Contains("RN-09", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PacienteService_RegistrarDependienteMenor_CreaVinculoTutor_RN06()
    {
        var usuarioPadre = Guid.NewGuid();
        var actor = new ActorContexto(usuarioPadre, RolCodigo.Paciente.ToDbValue());
        var tutorExistente = new Tutor
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioPadre,
            Nombres = "Jorge",
            Apellidos = "Quispe",
            DocumentoIdentidad = "4567890",
            Telefono = "70112233"
        };

        var uow = Substitute.For<IUnitOfWork>();
        var pacRepo = Substitute.For<IPacienteRepository>();
        uow.Pacientes.Returns(pacRepo);

        uow.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<Paciente>>>(), Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Func<CancellationToken, Task<Paciente>>>()(CancellationToken.None));

        pacRepo.GetTutorByUsuarioIdAsync(usuarioPadre, Arg.Any<CancellationToken>()).Returns(tutorExistente);
        pacRepo.AddPacienteAsync(Arg.Any<Paciente>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var p = ci.Arg<Paciente>();
                p.Id = Guid.NewGuid();
                return p;
            });

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();

        var service = new PacienteService(factory, audit, TimeProvider.System);
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var menor = await service.RegistrarDependienteMenorAsync(
            new RegistrarDependienteRequest("Mateo", "Quispe", hoy.AddYears(-7), ParentescoTutor.Padre),
            actor);

        Assert.True(menor.EsMenor);
        await pacRepo.Received(1).AddPacienteTutorAsync(
            Arg.Is<PacienteTutor>(pt =>
                pt.PacienteId == menor.Id &&
                pt.TutorId == tutorExistente.Id &&
                pt.AutorizadoReservas &&
                pt.AutorizadoConsentimiento),
            Arg.Any<CancellationToken>());
    }
}
