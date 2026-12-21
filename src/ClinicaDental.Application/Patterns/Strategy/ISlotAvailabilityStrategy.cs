using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.ReadModels;

namespace ClinicaDental.Application.Patterns.Strategy;

public sealed record SlotQueryContext(
    Profesional Profesional,
    ServicioOdontologico Servicio,
    DateOnly Fecha,
    int? PasoMinutos = null);

public interface ISlotAvailabilityStrategy
{
    AreaAtencion AreaObjetivo { get; }
    bool AplicaA(ServicioOdontologico servicio);
    void ValidarElegibilidad(SlotQueryContext context);
    int ResolverPasoMinutos(SlotQueryContext context, int intervaloClinicaMinutos);
    IReadOnlyList<HorarioDisponibleRow> FiltrarSlots(
        IReadOnlyList<HorarioDisponibleRow> slotsBase,
        SlotQueryContext context,
        DateTimeOffset ahoraUtc);
}

public interface ISlotAvailabilityStrategyResolver
{
    ISlotAvailabilityStrategy Resolver(ServicioOdontologico servicio);
}
