using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Application.Patterns.State;

public sealed class CitaStateMachine : ICitaStateMachine
{
    private readonly Dictionary<EstadoCita, ICitaState> _states;

    public CitaStateMachine()
    {
        ICitaState[] allStates =
        [
            new PendienteCitaState(),
            new ConfirmadaCitaState(),
            new EnEsperaCitaState(),
            new EnAtencionCitaState(),
            new FinalizadaCitaState(),
            new CanceladaCitaState(),
            new NoAsistioCitaState()
        ];

        _states = allStates.ToDictionary(s => s.Estado);
    }

    public ICitaState ObtenerEstado(EstadoCita estado)
    {
        if (_states.TryGetValue(estado, out var state))
        {
            return state;
        }

        throw new ArgumentOutOfRangeException(nameof(estado), estado, "Estado de cita no soportado.");
    }

    public bool PuedeTransicionar(EstadoCita origen, EstadoCita destino, bool esReprogramacion = false)
        => ObtenerEstado(origen).PuedeTransicionarA(destino, esReprogramacion);

    public IReadOnlyCollection<EstadoCita> ObtenerTransicionesPermitidas(EstadoCita origen, bool esReprogramacion = false)
    {
        var state = ObtenerEstado(origen);
        if (origen == EstadoCita.Confirmada && esReprogramacion)
        {
            return [.. state.TransicionesPermitidas, EstadoCita.Pendiente];
        }

        return state.TransicionesPermitidas;
    }

    public void Transicionar(Cita cita, EstadoCita destino, CitaTransicionContexto contexto)
    {
        ArgumentNullException.ThrowIfNull(cita);
        ObtenerEstado(cita.Estado).AplicarTransicion(cita, destino, contexto);
    }
}
