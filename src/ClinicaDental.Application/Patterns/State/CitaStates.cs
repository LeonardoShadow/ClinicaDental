using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;

namespace ClinicaDental.Application.Patterns.State;

public abstract class CitaStateBase : ICitaState
{
    public abstract EstadoCita Estado { get; }
    public virtual bool EsTerminal => false;
    public abstract IReadOnlyCollection<EstadoCita> TransicionesPermitidas { get; }

    public virtual bool PuedeTransicionarA(EstadoCita destino, bool esReprogramacion = false)
    {
        if (destino == Estado)
        {
            return true;
        }

        if (EsTerminal)
        {
            return false;
        }

        return TransicionesPermitidas.Contains(destino);
    }

    public virtual void AplicarTransicion(Cita cita, EstadoCita destino, CitaTransicionContexto contexto)
    {
        ArgumentNullException.ThrowIfNull(cita);
        ArgumentNullException.ThrowIfNull(contexto);

        if (cita.Estado != Estado)
        {
            throw new TransicionCitaInvalidaException(
                $"El estado actual de la cita ({cita.Estado.ToDbValue()}) no coincide con el estado manejador ({Estado.ToDbValue()}).");
        }

        if (destino == Estado)
        {
            return;
        }

        if (EsTerminal)
        {
            throw new TransicionCitaInvalidaException(
                $"Transición inválida: no se puede modificar el estado de una cita en estado terminal {Estado.ToDbValue()}.");
        }

        if (!PuedeTransicionarA(destino, contexto.EsReprogramacion))
        {
            throw new TransicionCitaInvalidaException(
                $"Transición de estado no permitida: {Estado.ToDbValue()} -> {destino.ToDbValue()}.");
        }

        EjecutarEfectosDeTransicion(cita, destino, contexto);
        cita.Estado = destino;
        cita.UpdatedBy = contexto.ActorUsuarioId;
        cita.UpdatedAt = contexto.AhoraUtc;
    }

    protected virtual void EjecutarEfectosDeTransicion(Cita cita, EstadoCita destino, CitaTransicionContexto contexto)
    {
        switch (destino)
        {
            case EstadoCita.Confirmada:
                cita.ConfirmadaPor = contexto.ActorUsuarioId;
                cita.ConfirmadaEn ??= contexto.AhoraUtc;
                if (!string.IsNullOrWhiteSpace(contexto.Observacion))
                {
                    cita.ObservacionesRecepcion = contexto.Observacion.Trim();
                }
                break;

            case EstadoCita.EnEspera:
                cita.LlegadaEn ??= contexto.AhoraUtc;
                if (!string.IsNullOrWhiteSpace(contexto.Observacion))
                {
                    cita.ObservacionesRecepcion = contexto.Observacion.Trim();
                }
                break;

            case EstadoCita.Cancelada:
                cita.CanceladaEn ??= contexto.AhoraUtc;
                if (!string.IsNullOrWhiteSpace(contexto.Observacion))
                {
                    cita.MotivoCancelacion = contexto.Observacion.Trim();
                }
                break;

            case EstadoCita.NoAsistio:
                if (!string.IsNullOrWhiteSpace(contexto.Observacion))
                {
                    cita.ObservacionesRecepcion = contexto.Observacion.Trim();
                }
                break;
        }
    }
}

public sealed class PendienteCitaState : CitaStateBase
{
    private static readonly EstadoCita[] Permitidas = [EstadoCita.Confirmada, EstadoCita.Cancelada];

    public override EstadoCita Estado => EstadoCita.Pendiente;
    public override IReadOnlyCollection<EstadoCita> TransicionesPermitidas => Permitidas;
}

public sealed class ConfirmadaCitaState : CitaStateBase
{
    private static readonly EstadoCita[] Permitidas = [EstadoCita.EnEspera, EstadoCita.Cancelada, EstadoCita.NoAsistio];

    public override EstadoCita Estado => EstadoCita.Confirmada;
    public override IReadOnlyCollection<EstadoCita> TransicionesPermitidas => Permitidas;

    public override bool PuedeTransicionarA(EstadoCita destino, bool esReprogramacion = false)
    {
        if (destino == EstadoCita.Pendiente && esReprogramacion)
        {
            return true;
        }

        return base.PuedeTransicionarA(destino, esReprogramacion);
    }

    protected override void EjecutarEfectosDeTransicion(Cita cita, EstadoCita destino, CitaTransicionContexto contexto)
    {
        if (destino == EstadoCita.Pendiente && contexto.EsReprogramacion)
        {
            cita.ConfirmadaEn = null;
            cita.ConfirmadaPor = null;
            if (!string.IsNullOrWhiteSpace(contexto.Observacion))
            {
                cita.ObservacionesRecepcion = contexto.Observacion.Trim();
            }
            return;
        }

        base.EjecutarEfectosDeTransicion(cita, destino, contexto);
    }
}

public sealed class EnEsperaCitaState : CitaStateBase
{
    private static readonly EstadoCita[] Permitidas = [EstadoCita.EnAtencion, EstadoCita.Cancelada, EstadoCita.NoAsistio];

    public override EstadoCita Estado => EstadoCita.EnEspera;
    public override IReadOnlyCollection<EstadoCita> TransicionesPermitidas => Permitidas;
}

public sealed class EnAtencionCitaState : CitaStateBase
{
    private static readonly EstadoCita[] Permitidas = [EstadoCita.Finalizada];

    public override EstadoCita Estado => EstadoCita.EnAtencion;
    public override IReadOnlyCollection<EstadoCita> TransicionesPermitidas => Permitidas;
}

public sealed class FinalizadaCitaState : CitaStateBase
{
    public override EstadoCita Estado => EstadoCita.Finalizada;
    public override bool EsTerminal => true;
    public override IReadOnlyCollection<EstadoCita> TransicionesPermitidas => [];
}

public sealed class CanceladaCitaState : CitaStateBase
{
    public override EstadoCita Estado => EstadoCita.Cancelada;
    public override bool EsTerminal => true;
    public override IReadOnlyCollection<EstadoCita> TransicionesPermitidas => [];
}

public sealed class NoAsistioCitaState : CitaStateBase
{
    public override EstadoCita Estado => EstadoCita.NoAsistio;
    public override bool EsTerminal => true;
    public override IReadOnlyCollection<EstadoCita> TransicionesPermitidas => [];
}
