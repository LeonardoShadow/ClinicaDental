using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Application.Patterns.State;
using ClinicaDental.Application.Patterns.Strategy;
using ClinicaDental.Application.Services.Citas;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using NSubstitute;

namespace ClinicaDental.UnitTests.Application;

public sealed class CitaServiceTests
{
    private readonly CitaStateMachine _stateMachine = new();
    private readonly SlotAvailabilityStrategyResolver _slotResolver = new(
    [
        new EstandarSlotStrategy(),
        new OdontopediatriaSlotStrategy()
    ]);

    [Fact]
    public async Task CrearCita_PacienteWeb_Caso2_SiempreIniciaPendienteYCanalWeb()
    {
        var usuarioId = Guid.NewGuid();
        var pacienteId = Guid.NewGuid();
        var profId = Guid.NewGuid();
        var servId = Guid.NewGuid();
        var actor = new ActorContexto(usuarioId, RolCodigo.Paciente.ToDbValue());

        var paciente = new Paciente { Id = pacienteId, UsuarioId = usuarioId, Activo = true, EsMenor = false };
        var servicio = new ServicioOdontologico
        {
            Id = servId,
            AreaAtencion = AreaAtencion.General,
            DuracionMinutos = 30,
            PrecioReferencial = 150m,
            Activo = true
        };
        var profesional = new Profesional
        {
            Id = profId,
            Activo = true,
            EspecialidadPrincipal = new Especialidad { Id = 1, EsPediatrica = false, Activo = true }
        };
        profesional.ProfesionalServicios.Add(new ProfesionalServicio { ProfesionalId = profId, ServicioId = servId, Habilitado = true });

        var uow = Substitute.For<IUnitOfWork>();
        var pacRepo = Substitute.For<IPacienteRepository>();
        var citaRepo = Substitute.For<ICitaRepository>();
        uow.Pacientes.Returns(pacRepo);
        uow.Citas.Returns(citaRepo);

        pacRepo.GetByIdAsync(pacienteId, Arg.Any<CancellationToken>()).Returns(paciente);
        citaRepo.GetProfesionalesActivosAsync(false, Arg.Any<CancellationToken>()).Returns([profesional]);
        citaRepo.GetServiciosActivosAsync(null, false, Arg.Any<CancellationToken>()).Returns([servicio]);
        citaRepo.AddCitaAsync(Arg.Any<Cita>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var c = ci.Arg<Cita>();
                c.Id = Guid.NewGuid();
                return c;
            });

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();

        var service = new CitaService(factory, _stateMachine, _slotResolver, audit, TimeProvider.System);
        var inicio = DateTimeOffset.UtcNow.AddDays(2);

        // Aunque el cliente intente forzar ConfirmarInmediatamente o Presencial, rol PACIENTE se fuerza a Web + Pendiente
        var cita = await service.CrearCitaAsync(
            new CrearCitaRequest(
                pacienteId,
                profId,
                servId,
                inicio,
                CanalReserva: CanalReserva.Presencial,
                ConfirmarInmediatamente: true),
            actor);

        Assert.Equal(EstadoCita.Pendiente, cita.Estado);
        Assert.Equal(CanalReserva.Web, cita.CanalReserva);
        Assert.Equal(30, cita.DuracionMinutos);
        Assert.Equal(inicio.ToUniversalTime().AddMinutes(30), cita.FechaHoraFin);
        Assert.Equal(150m, cita.PrecioAcordado);
    }

    [Fact]
    public async Task CancelarCita_PacienteDentroDeVentanaBloqueada_RechazaPorPoliticaCancelacion()
    {
        var usuarioId = Guid.NewGuid();
        var pacienteId = Guid.NewGuid();
        var citaId = Guid.NewGuid();
        var actor = new ActorContexto(usuarioId, RolCodigo.Paciente.ToDbValue());

        var cita = new Cita
        {
            Id = citaId,
            PacienteId = pacienteId,
            Estado = EstadoCita.Confirmada,
            FechaHoraInicio = DateTimeOffset.UtcNow.AddHours(3) // Menos de 12h
        };

        var uow = Substitute.For<IUnitOfWork>();
        var pacRepo = Substitute.For<IPacienteRepository>();
        var citaRepo = Substitute.For<ICitaRepository>();
        uow.Pacientes.Returns(pacRepo);
        uow.Citas.Returns(citaRepo);

        citaRepo.GetByIdAsync(citaId, Arg.Any<CancellationToken>()).Returns(cita);
        citaRepo.GetConfiguracionClinicaAsync(Arg.Any<CancellationToken>())
            .Returns(new ConfiguracionClinica { Id = 1, PoliticaCancelacionHoras = 12 });
        pacRepo.GetByIdAsync(pacienteId, Arg.Any<CancellationToken>())
            .Returns(new Paciente { Id = pacienteId, UsuarioId = usuarioId, Activo = true });

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();

        var service = new CitaService(factory, _stateMachine, _slotResolver, audit, TimeProvider.System);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            service.CambiarEstadoCitaAsync(citaId, EstadoCita.Cancelada, "No puedo ir", actor));

        Assert.Contains("12 horas", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConfirmarCita_Secretaria_Caso7_ActualizaEstadoYAudita()
    {
        var secretariaId = Guid.NewGuid();
        var citaId = Guid.NewGuid();
        var actor = new ActorContexto(secretariaId, RolCodigo.Secretaria.ToDbValue());

        var cita = new Cita
        {
            Id = citaId,
            PacienteId = Guid.NewGuid(),
            Estado = EstadoCita.Pendiente,
            FechaHoraInicio = DateTimeOffset.UtcNow.AddDays(1)
        };

        var uow = Substitute.For<IUnitOfWork>();
        var citaRepo = Substitute.For<ICitaRepository>();
        uow.Citas.Returns(citaRepo);

        citaRepo.GetByIdAsync(citaId, Arg.Any<CancellationToken>()).Returns(cita);
        citaRepo.UpdateCitaAsync(Arg.Any<Cita>(), Arg.Any<CancellationToken>())
            .Returns(ci => ci.Arg<Cita>());

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();

        var service = new CitaService(factory, _stateMachine, _slotResolver, audit, TimeProvider.System);

        var confirmada = await service.CambiarEstadoCitaAsync(citaId, EstadoCita.Confirmada, "Confirmado por teléfono", actor);

        Assert.Equal(EstadoCita.Confirmada, confirmada.Estado);
        Assert.Equal(secretariaId, confirmada.ConfirmadaPor);
        Assert.NotNull(confirmada.ConfirmadaEn);
    }
}
