using ClinicaDental.Application.Patterns.Strategy;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;

namespace ClinicaDental.UnitTests.Application;

public sealed class StrategyPatternsTests
{
    private readonly SlotAvailabilityStrategyResolver _slotResolver = new(
    [
        new EstandarSlotStrategy(),
        new OdontopediatriaSlotStrategy()
    ]);

    private readonly DescuentoStrategyResolver _descuentoResolver = new(
    [
        new SinDescuentoStrategy(),
        new PorcentajeDescuentoStrategy(),
        new MontoFijoDescuentoStrategy()
    ]);

    [Fact]
    public void SlotResolver_EligeEstrategiaCorrectaSegunArea()
    {
        var general = new ServicioOdontologico { Id = Guid.NewGuid(), AreaAtencion = AreaAtencion.General, Activo = true };
        var infantil = new ServicioOdontologico { Id = Guid.NewGuid(), AreaAtencion = AreaAtencion.Infantil, Activo = true };

        Assert.IsType<EstandarSlotStrategy>(_slotResolver.Resolver(general));
        Assert.IsType<OdontopediatriaSlotStrategy>(_slotResolver.Resolver(infantil));
    }

    [Fact]
    public void OdontopediatriaSlotStrategy_RechazaProfesionalSinEspecialidadPediatrica_RN05()
    {
        var servicio = new ServicioOdontologico { Id = Guid.NewGuid(), AreaAtencion = AreaAtencion.Infantil, Activo = true };
        var profesionalGeneral = new Profesional { Id = Guid.NewGuid(), Activo = true };
        profesionalGeneral.EspecialidadPrincipal = new Especialidad
        {
            Id = 1,
            Codigo = "OD_GEN",
            Nombre = "General",
            EsPediatrica = false,
            Activo = true
        };

        var strategy = _slotResolver.Resolver(servicio);
        var ctx = new SlotQueryContext(profesionalGeneral, servicio, new DateOnly(2026, 12, 22));

        var ex = Assert.Throws<ReglaNegocioException>(() => strategy.ValidarElegibilidad(ctx));
        Assert.Contains("RN-05", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OdontopediatriaSlotStrategy_AplicaAnticipacionMinimaDe30Minutos()
    {
        var servicio = new ServicioOdontologico { Id = Guid.NewGuid(), AreaAtencion = AreaAtencion.Infantil, Activo = true };
        var odontopediatra = new Profesional { Id = Guid.NewGuid(), Activo = true };
        odontopediatra.EspecialidadesSecundarias.Add(new ProfesionalEspecialidad
        {
            ProfesionalId = odontopediatra.Id,
            EspecialidadId = 2,
            Especialidad = new Especialidad { Id = 2, Codigo = "OD_PED", Nombre = "Odontopediatría", EsPediatrica = true, Activo = true }
        });

        var strategy = _slotResolver.Resolver(servicio);
        var ctx = new SlotQueryContext(odontopediatra, servicio, new DateOnly(2026, 12, 22));
        strategy.ValidarElegibilidad(ctx);

        var ahora = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        HorarioDisponibleRow[] slots =
        [
            new() { FechaHoraInicio = ahora.AddMinutes(10), FechaHoraFin = ahora.AddMinutes(40) },
            new() { FechaHoraInicio = ahora.AddMinutes(30), FechaHoraFin = ahora.AddMinutes(60) },
            new() { FechaHoraInicio = ahora.AddMinutes(90), FechaHoraFin = ahora.AddMinutes(120) }
        ];

        var filtrados = strategy.FiltrarSlots(slots, ctx, ahora);

        Assert.Equal(2, filtrados.Count);
        Assert.Equal(ahora.AddMinutes(30), filtrados[0].FechaHoraInicio);
    }

    [Theory]
    [InlineData(530, 0, 0, 0, 530)]
    [InlineData(530, 10, 10, 53, 477)]
    [InlineData(530, 100, 100, 530, 0)]
    public void PorcentajeDescuentoStrategy_CalculaExactamente(
        decimal subtotal,
        decimal porcentajeInput,
        decimal porcentajeEsperado,
        decimal montoEsperado,
        decimal netoEsperado)
    {
        var strategy = _descuentoResolver.Resolver(TipoDescuento.Porcentaje);
        var result = strategy.Calcular(subtotal, porcentajeInput);

        Assert.Equal(porcentajeEsperado, result.PorcentajeAplicado);
        Assert.Equal(montoEsperado, result.MontoDescuento);
        Assert.Equal(netoEsperado, result.TotalNeto);
    }

    [Fact]
    public void MontoFijoDescuentoStrategy_RechazaMontoMayorQueSubtotalONegativo()
    {
        var strategy = _descuentoResolver.Resolver(TipoDescuento.MontoFijo);

        Assert.Throws<ReglaNegocioException>(() => strategy.Calcular(530m, -10m));
        Assert.Throws<ReglaNegocioException>(() => strategy.Calcular(530m, 530.01m));

        var ok = strategy.Calcular(500m, 50m);
        Assert.Equal(10m, ok.PorcentajeAplicado);
        Assert.Equal(50m, ok.MontoDescuento);
        Assert.Equal(450m, ok.TotalNeto);
    }

    [Fact]
    public void SinDescuentoStrategy_RechazaValorDistintoDeCeroOSubtotalNegativo()
    {
        var strategy = _descuentoResolver.Resolver(TipoDescuento.Ninguno);

        Assert.Throws<ReglaNegocioException>(() => strategy.Calcular(530m, 5m));
        Assert.Throws<ReglaNegocioException>(() => strategy.Calcular(-1m, 0m));

        var ok = strategy.Calcular(530m, 0m);
        Assert.Equal(0m, ok.PorcentajeAplicado);
        Assert.Equal(0m, ok.MontoDescuento);
        Assert.Equal(530m, ok.TotalNeto);
    }
}
