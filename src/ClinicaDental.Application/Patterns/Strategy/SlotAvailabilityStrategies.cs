using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;

namespace ClinicaDental.Application.Patterns.Strategy;

public sealed class EstandarSlotStrategy : ISlotAvailabilityStrategy
{
    public AreaAtencion AreaObjetivo => AreaAtencion.General;

    public bool AplicaA(ServicioOdontologico servicio)
    {
        ArgumentNullException.ThrowIfNull(servicio);
        return servicio.AreaAtencion != AreaAtencion.Infantil;
    }

    public void ValidarElegibilidad(SlotQueryContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(context.Profesional);
        ArgumentNullException.ThrowIfNull(context.Servicio);

        if (!context.Profesional.Activo)
        {
            throw new ReglaNegocioException("El profesional seleccionado no se encuentra activo.");
        }

        if (!context.Servicio.Activo)
        {
            throw new ReglaNegocioException("El servicio odontológico seleccionado no se encuentra activo.");
        }

        if (context.Profesional.ProfesionalServicios.Count > 0 &&
            !context.Profesional.ProfesionalServicios.Any(ps => ps.ServicioId == context.Servicio.Id && ps.Habilitado))
        {
            throw new ReglaNegocioException("RN-04: El profesional seleccionado no está habilitado para este servicio.");
        }
    }

    public int ResolverPasoMinutos(SlotQueryContext context, int intervaloClinicaMinutos)
    {
        ArgumentNullException.ThrowIfNull(context);
        var paso = context.PasoMinutos ?? intervaloClinicaMinutos;
        return paso is 5 or 10 or 15 or 20 or 30 or 60 ? paso : 15;
    }

    public IReadOnlyList<HorarioDisponibleRow> FiltrarSlots(
        IReadOnlyList<HorarioDisponibleRow> slotsBase,
        SlotQueryContext context,
        DateTimeOffset ahoraUtc)
    {
        ArgumentNullException.ThrowIfNull(slotsBase);
        ArgumentNullException.ThrowIfNull(context);

        return slotsBase
            .Where(s => s.FechaHoraInicio > ahoraUtc && s.FechaHoraFin > s.FechaHoraInicio)
            .OrderBy(s => s.FechaHoraInicio)
            .ToList();
    }
}

public sealed class OdontopediatriaSlotStrategy : ISlotAvailabilityStrategy
{
    private const int AnticipacionMinimaInfantilMinutos = 30;

    public AreaAtencion AreaObjetivo => AreaAtencion.Infantil;

    public bool AplicaA(ServicioOdontologico servicio)
    {
        ArgumentNullException.ThrowIfNull(servicio);
        return servicio.AreaAtencion == AreaAtencion.Infantil;
    }

    public void ValidarElegibilidad(SlotQueryContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(context.Profesional);
        ArgumentNullException.ThrowIfNull(context.Servicio);

        if (!context.Profesional.Activo)
        {
            throw new ReglaNegocioException("El profesional seleccionado no se encuentra activo.");
        }

        if (!context.Servicio.Activo)
        {
            throw new ReglaNegocioException("El servicio odontológico infantil seleccionado no se encuentra activo.");
        }

        var esOdontopediatra =
            (context.Profesional.EspecialidadPrincipal is { EsPediatrica: true, Activo: true }) ||
            context.Profesional.EspecialidadesSecundarias
                .Any(pe => pe.Especialidad is { EsPediatrica: true, Activo: true });

        if (!esOdontopediatra)
        {
            throw new ReglaNegocioException(
                "RN-05: Los servicios de odontopediatría solo pueden ser atendidos por un profesional con especialidad pediátrica.");
        }

        if (context.Profesional.ProfesionalServicios.Count > 0 &&
            !context.Profesional.ProfesionalServicios.Any(ps => ps.ServicioId == context.Servicio.Id && ps.Habilitado))
        {
            throw new ReglaNegocioException("RN-04: El profesional pediátrico no está habilitado para este servicio.");
        }
    }

    public int ResolverPasoMinutos(SlotQueryContext context, int intervaloClinicaMinutos)
    {
        ArgumentNullException.ThrowIfNull(context);
        var paso = context.PasoMinutos ?? Math.Max(intervaloClinicaMinutos, 15);
        return paso is 15 or 20 or 30 or 60 ? paso : 15;
    }

    public IReadOnlyList<HorarioDisponibleRow> FiltrarSlots(
        IReadOnlyList<HorarioDisponibleRow> slotsBase,
        SlotQueryContext context,
        DateTimeOffset ahoraUtc)
    {
        ArgumentNullException.ThrowIfNull(slotsBase);
        ArgumentNullException.ThrowIfNull(context);

        var limiteMinimo = ahoraUtc.AddMinutes(AnticipacionMinimaInfantilMinutos);
        return slotsBase
            .Where(s => s.FechaHoraInicio >= limiteMinimo && s.FechaHoraFin > s.FechaHoraInicio)
            .OrderBy(s => s.FechaHoraInicio)
            .ToList();
    }
}

public sealed class SlotAvailabilityStrategyResolver : ISlotAvailabilityStrategyResolver
{
    private readonly List<ISlotAvailabilityStrategy> _strategies;

    public SlotAvailabilityStrategyResolver(IEnumerable<ISlotAvailabilityStrategy> strategies)
    {
        ArgumentNullException.ThrowIfNull(strategies);
        _strategies = strategies.ToList();
    }

    public ISlotAvailabilityStrategy Resolver(ServicioOdontologico servicio)
    {
        ArgumentNullException.ThrowIfNull(servicio);

        var match = _strategies.FirstOrDefault(s => s.AplicaA(servicio));
        if (match is null)
        {
            throw new ReglaNegocioException($"No existe estrategia de disponibilidad configurada para el área {servicio.AreaAtencion}.");
        }

        return match;
    }
}
