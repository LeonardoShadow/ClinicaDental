using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Application.Patterns.State;

public sealed record CitaTransicionContexto(
    Guid? ActorUsuarioId,
    DateTimeOffset AhoraUtc,
    bool EsReprogramacion = false,
    string? Observacion = null);

public interface ICitaState
{
    EstadoCita Estado { get; }
    bool EsTerminal { get; }
    IReadOnlyCollection<EstadoCita> TransicionesPermitidas { get; }

    bool PuedeTransicionarA(EstadoCita destino, bool esReprogramacion = false);

    void AplicarTransicion(Cita cita, EstadoCita destino, CitaTransicionContexto contexto);
}

public interface ICitaStateMachine
{
    ICitaState ObtenerEstado(EstadoCita estado);
    bool PuedeTransicionar(EstadoCita origen, EstadoCita destino, bool esReprogramacion = false);
    IReadOnlyCollection<EstadoCita> ObtenerTransicionesPermitidas(EstadoCita origen, bool esReprogramacion = false);
    void Transicionar(Cita cita, EstadoCita destino, CitaTransicionContexto contexto);
}
