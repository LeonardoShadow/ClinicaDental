using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Application.Patterns.State;
using ClinicaDental.Application.Services.Clinico;
using ClinicaDental.Domain.Entities.Clinico;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using NSubstitute;

namespace ClinicaDental.UnitTests.Application;

public sealed class ClinicoServiceTests
{
    private readonly CitaStateMachine _stateMachine = new();

    [Fact]
    public async Task ObtenerExpediente_ComoAdministrador_RechazaPorBarrera1_RN08()
    {
        var adminActor = new ActorContexto(Guid.NewGuid(), RolCodigo.Administrador.ToDbValue());
        var factory = Substitute.For<IUnitOfWorkFactory>();
        var uow = Substitute.For<IUnitOfWork>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();

        var service = new ClinicoService(factory, _stateMachine, audit, TimeProvider.System);

        var ex = await Assert.ThrowsAsync<AccesoClinicoDenegadoException>(() =>
            service.ObtenerExpedienteCompletoAsync(Guid.NewGuid(), adminActor));

        Assert.Contains("RN-08", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ObtenerExpediente_OdontologoSinAccesoAlPaciente_Caso12_RechazaPorBarrera2_RN08()
    {
        var usuarioOdontologo = Guid.NewGuid();
        var profesionalId = Guid.NewGuid();
        var pacienteAjenoId = Guid.NewGuid();
        var actor = new ActorContexto(usuarioOdontologo, RolCodigo.Odontologo.ToDbValue());

        var uow = Substitute.For<IUnitOfWork>();
        var citasRepo = Substitute.For<ICitaRepository>();
        var clinicoRepo = Substitute.For<IClinicoRepository>();
        uow.Citas.Returns(citasRepo);
        uow.Clinico.Returns(clinicoRepo);

        citasRepo.GetProfesionalesActivosAsync(false, Arg.Any<CancellationToken>())
            .Returns([new Profesional { Id = profesionalId, Activo = true, Empleado = new Empleado { UsuarioId = usuarioOdontologo } }]);
        clinicoRepo.ProfesionalTieneAccesoAsync(profesionalId, pacienteAjenoId, Arg.Any<CancellationToken>())
            .Returns(false);

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();

        var service = new ClinicoService(factory, _stateMachine, audit, TimeProvider.System);

        var ex = await Assert.ThrowsAsync<AccesoClinicoDenegadoException>(() =>
            service.ObtenerExpedienteCompletoAsync(pacienteAjenoId, actor));

        Assert.Contains("RN-08", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RegistrarAtencion_PiezaFdiInvalida_RechazaAntesDePersistir_RN14()
    {
        var actor = new ActorContexto(Guid.NewGuid(), RolCodigo.Odontologo.ToDbValue());
        var factory = Substitute.For<IUnitOfWorkFactory>();
        var audit = Substitute.For<IAuditService>();
        var service = new ClinicoService(factory, _stateMachine, audit, TimeProvider.System);

        var request = new RegistrarAtencionRequest(
            PacienteId: Guid.NewGuid(),
            MotivoConsulta: "Dolor molar",
            EvaluacionClinica: "Caries profunda",
            Diagnosticos: [new DiagnosticoInputDto("Caries", CodigoCie: "K02.1", PiezaDentalFdi: 99)]);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            service.RegistrarAtencionAsync(request, actor));

        Assert.Contains("FDI", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RegistrarAtencion_Autorizada_Caso9_PersisteYAuditaSinFugaClinica()
    {
        var usuarioOdontologo = Guid.NewGuid();
        var profesionalId = Guid.NewGuid();
        var pacienteId = Guid.NewGuid();
        var expedienteId = Guid.NewGuid();
        var actor = new ActorContexto(usuarioOdontologo, RolCodigo.Odontologo.ToDbValue());

        var uow = Substitute.For<IUnitOfWork>();
        var citasRepo = Substitute.For<ICitaRepository>();
        var clinicoRepo = Substitute.For<IClinicoRepository>();
        uow.Citas.Returns(citasRepo);
        uow.Clinico.Returns(clinicoRepo);
        uow.ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task<AtencionClinica>>>(), Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Func<CancellationToken, Task<AtencionClinica>>>()(CancellationToken.None));

        citasRepo.GetProfesionalesActivosAsync(false, Arg.Any<CancellationToken>())
            .Returns([new Profesional { Id = profesionalId, Activo = true, Empleado = new Empleado { UsuarioId = usuarioOdontologo } }]);
        clinicoRepo.ProfesionalTieneAccesoAsync(profesionalId, pacienteId, Arg.Any<CancellationToken>())
            .Returns(true);
        clinicoRepo.GetExpedienteByPacienteIdAsync(pacienteId, Arg.Any<CancellationToken>())
            .Returns(new ExpedienteClinico { Id = expedienteId, PacienteId = pacienteId });
        clinicoRepo.AddAtencionAsync(Arg.Any<AtencionClinica>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var a = ci.Arg<AtencionClinica>();
                a.Id = Guid.NewGuid();
                return a;
            });
        clinicoRepo.AddDiagnosticoAsync(Arg.Any<Diagnostico>(), Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Diagnostico>());

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();

        var service = new ClinicoService(factory, _stateMachine, audit, TimeProvider.System);
        var atencion = await service.RegistrarAtencionAsync(
            new RegistrarAtencionRequest(
                PacienteId: pacienteId,
                MotivoConsulta: "Sensibilidad al frío",
                EvaluacionClinica: "Caries oclusal pieza 16",
                Diagnosticos: [new DiagnosticoInputDto("Caries dental", CodigoCie: "K02.1", PiezaDentalFdi: 16)]),
            actor);

        Assert.NotEqual(Guid.Empty, atencion.Id);
        await clinicoRepo.Received(1).AddDiagnosticoAsync(
            Arg.Is<Diagnostico>(d => d.PiezaDentalFdi == 16 && d.CodigoCie == "K02.1"),
            Arg.Any<CancellationToken>());

        // RN-13: Cero fuga clínica en auditoría
        await audit.Received(1).LogAsync(
            Arg.Is<AuditEntryRequest>(e =>
                e.EsquemaOrigen == "clinico" &&
                e.ValoresAnteriores == null &&
                e.ValoresNuevos == null),
            Arg.Any<AuditContext>(),
            Arg.Any<CancellationToken>());
    }
}
