using ClinicaDental.Application.Patterns.State;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;

namespace ClinicaDental.UnitTests.Application;

public sealed class CitaStateMachineTests
{
    private readonly CitaStateMachine _stateMachine = new();

    public static IEnumerable<object[]> Matriz7Por7SinReprogramacion()
    {
        var estados = Enum.GetValues<EstadoCita>();
        foreach (var origen in estados)
        {
            foreach (var destino in estados)
            {
                var esperada = origen == destino || (origen, destino) switch
                {
                    (EstadoCita.Pendiente, EstadoCita.Confirmada) => true,
                    (EstadoCita.Pendiente, EstadoCita.Cancelada) => true,
                    (EstadoCita.Confirmada, EstadoCita.EnEspera) => true,
                    (EstadoCita.Confirmada, EstadoCita.Cancelada) => true,
                    (EstadoCita.Confirmada, EstadoCita.NoAsistio) => true,
                    (EstadoCita.EnEspera, EstadoCita.EnAtencion) => true,
                    (EstadoCita.EnEspera, EstadoCita.Cancelada) => true,
                    (EstadoCita.EnEspera, EstadoCita.NoAsistio) => true,
                    (EstadoCita.EnAtencion, EstadoCita.Finalizada) => true,
                    _ => false
                };

                yield return [origen, destino, esperada];
            }
        }
    }

    [Theory]
    [MemberData(nameof(Matriz7Por7SinReprogramacion))]
    public void Matriz7Por7_SinReprogramacion_CoincideConPostgreSql(
        EstadoCita origen,
        EstadoCita destino,
        bool permitida)
    {
        Assert.Equal(permitida, _stateMachine.PuedeTransicionar(origen, destino, esReprogramacion: false));

        var cita = new Cita { Id = Guid.NewGuid(), Estado = origen };
        var ctx = new CitaTransicionContexto(Guid.NewGuid(), DateTimeOffset.UtcNow, EsReprogramacion: false, Observacion: "Prueba");

        if (permitida)
        {
            _stateMachine.Transicionar(cita, destino, ctx);
            Assert.Equal(destino, cita.Estado);
        }
        else
        {
            Assert.Throws<TransicionCitaInvalidaException>(() => _stateMachine.Transicionar(cita, destino, ctx));
            Assert.Equal(origen, cita.Estado);
        }
    }

    [Fact]
    public void Confirmada_A_Pendiente_SoloPermitidaEnReprogramacion_YLimpiaConfirmacion()
    {
        var actorId = Guid.NewGuid();
        var ahora = DateTimeOffset.UtcNow;
        var cita = new Cita
        {
            Id = Guid.NewGuid(),
            Estado = EstadoCita.Confirmada,
            ConfirmadaEn = ahora.AddHours(-2),
            ConfirmadaPor = Guid.NewGuid()
        };

        Assert.False(_stateMachine.PuedeTransicionar(EstadoCita.Confirmada, EstadoCita.Pendiente, esReprogramacion: false));
        Assert.True(_stateMachine.PuedeTransicionar(EstadoCita.Confirmada, EstadoCita.Pendiente, esReprogramacion: true));

        _stateMachine.Transicionar(
            cita,
            EstadoCita.Pendiente,
            new CitaTransicionContexto(actorId, ahora, EsReprogramacion: true, Observacion: "Reprogramada por paciente"));

        Assert.Equal(EstadoCita.Pendiente, cita.Estado);
        Assert.Null(cita.ConfirmadaEn);
        Assert.Null(cita.ConfirmadaPor);
        Assert.Equal(actorId, cita.UpdatedBy);
        Assert.Equal("Reprogramada por paciente", cita.ObservacionesRecepcion);
    }

    [Fact]
    public void Transiciones_EstablecenTimestampsYMetadatosCorrectos()
    {
        var secretariaId = Guid.NewGuid();
        var odontologoId = Guid.NewGuid();
        var t1 = new DateTimeOffset(2026, 12, 20, 14, 0, 0, TimeSpan.Zero);
        var t2 = t1.AddMinutes(30);
        var t3 = t2.AddMinutes(10);
        var t4 = t3.AddMinutes(45);

        var cita = new Cita { Id = Guid.NewGuid(), Estado = EstadoCita.Pendiente };

        _stateMachine.Transicionar(cita, EstadoCita.Confirmada, new CitaTransicionContexto(secretariaId, t1));
        Assert.Equal(secretariaId, cita.ConfirmadaPor);
        Assert.Equal(t1, cita.ConfirmadaEn);

        _stateMachine.Transicionar(cita, EstadoCita.EnEspera, new CitaTransicionContexto(secretariaId, t2));
        Assert.Equal(t2, cita.LlegadaEn);

        _stateMachine.Transicionar(cita, EstadoCita.EnAtencion, new CitaTransicionContexto(odontologoId, t3));
        Assert.Equal(EstadoCita.EnAtencion, cita.Estado);

        _stateMachine.Transicionar(cita, EstadoCita.Finalizada, new CitaTransicionContexto(odontologoId, t4));
        Assert.Equal(EstadoCita.Finalizada, cita.Estado);
        Assert.True(_stateMachine.ObtenerEstado(EstadoCita.Finalizada).EsTerminal);
    }

    [Fact]
    public void Cancelar_RegistraCanceladaEnYMotivo()
    {
        var pacienteUsuarioId = Guid.NewGuid();
        var ahora = DateTimeOffset.UtcNow;
        var cita = new Cita { Id = Guid.NewGuid(), Estado = EstadoCita.Pendiente };

        _stateMachine.Transicionar(
            cita,
            EstadoCita.Cancelada,
            new CitaTransicionContexto(pacienteUsuarioId, ahora, Observacion: "Viaje imprevisto"));

        Assert.Equal(EstadoCita.Cancelada, cita.Estado);
        Assert.Equal(ahora, cita.CanceladaEn);
        Assert.Equal("Viaje imprevisto", cita.MotivoCancelacion);
    }
}
