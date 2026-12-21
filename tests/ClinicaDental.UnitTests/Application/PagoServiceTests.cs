using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Application.Patterns.Strategy;
using ClinicaDental.Application.Services.Pagos;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using NSubstitute;

namespace ClinicaDental.UnitTests.Application;

public sealed class PagoServiceTests
{
    private readonly DescuentoStrategyResolver _descuentoResolver = new(
    [
        new SinDescuentoStrategy(),
        new PorcentajeDescuentoStrategy(),
        new MontoFijoDescuentoStrategy()
    ]);

    [Fact]
    public async Task RegistrarPago_Caso10_Bs530MenosBs200IgualBs330_EmiteComprobante()
    {
        var secretaria = new ActorContexto(Guid.NewGuid(), RolCodigo.Secretaria.ToDbValue());
        var cuentaId = Guid.NewGuid();
        var pacienteId = Guid.NewGuid();

        var cuentaAntes = new CuentaCobro
        {
            Id = cuentaId,
            NumeroCuenta = "CTA-0010",
            PacienteId = pacienteId,
            Paciente = new Paciente { Id = pacienteId, Nombres = "Ana", Apellidos = "Vargas" },
            Subtotal = 530m,
            TotalNeto = 530m,
            TotalPagado = 0m,
            SaldoPendiente = 530m,
            Estado = EstadoCuentaCobro.Pendiente
        };

        var cuentaDespues = new CuentaCobro
        {
            Id = cuentaId,
            NumeroCuenta = "CTA-0010",
            PacienteId = pacienteId,
            Paciente = cuentaAntes.Paciente,
            Subtotal = 530m,
            TotalNeto = 530m,
            TotalPagado = 200m,
            SaldoPendiente = 330m,
            Estado = EstadoCuentaCobro.Parcial
        };

        var uow = Substitute.For<IUnitOfWork>();
        var pagosRepo = Substitute.For<IPagoRepository>();
        uow.Pagos.Returns(pagosRepo);

        pagosRepo.GetCuentaByIdAsync(cuentaId, Arg.Any<CancellationToken>())
            .Returns(cuentaAntes, cuentaDespues);

        pagosRepo.AddPagoAsync(Arg.Any<Pago>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                var p = ci.Arg<Pago>();
                p.Id = Guid.NewGuid();
                p.NumeroComprobante = "REC-0010";
                return p;
            });

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();

        var service = new PagoService(factory, _descuentoResolver, audit, TimeProvider.System);
        var resultado = await service.RegistrarPagoAsync(
            new RegistrarPagoRequest(cuentaId, 200m, MetodoPago.Qr, "QR-2026-01"),
            secretaria);

        Assert.Equal("REC-0010", resultado.Comprobante.NumeroComprobante);
        Assert.Equal("BOB", resultado.Comprobante.Moneda);
        Assert.Equal(200m, resultado.Comprobante.MontoPagado);
        Assert.Equal(330m, resultado.Comprobante.SaldoPendienteActual);
        Assert.Equal(EstadoCuentaCobro.Parcial, resultado.CuentaActualizada.Estado);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public async Task RegistrarPago_MontoCeroONegativo_Rechaza_RN10(decimal montoInvalido)
    {
        var secretaria = new ActorContexto(Guid.NewGuid(), RolCodigo.Secretaria.ToDbValue());
        var factory = Substitute.For<IUnitOfWorkFactory>();
        var audit = Substitute.For<IAuditService>();
        var service = new PagoService(factory, _descuentoResolver, audit, TimeProvider.System);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            service.RegistrarPagoAsync(new RegistrarPagoRequest(Guid.NewGuid(), montoInvalido, MetodoPago.Efectivo), secretaria));

        Assert.Contains("RN-10", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RegistrarPago_SobrepagoMayorAlSaldo_Rechaza_RN10()
    {
        var secretaria = new ActorContexto(Guid.NewGuid(), RolCodigo.Secretaria.ToDbValue());
        var cuentaId = Guid.NewGuid();

        var uow = Substitute.For<IUnitOfWork>();
        var pagosRepo = Substitute.For<IPagoRepository>();
        uow.Pagos.Returns(pagosRepo);
        pagosRepo.GetCuentaByIdAsync(cuentaId, Arg.Any<CancellationToken>())
            .Returns(new CuentaCobro { Id = cuentaId, TotalNeto = 330m, SaldoPendiente = 330m, Estado = EstadoCuentaCobro.Parcial });

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();
        var service = new PagoService(factory, _descuentoResolver, audit, TimeProvider.System);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            service.RegistrarPagoAsync(new RegistrarPagoRequest(cuentaId, 400m, MetodoPago.Tarjeta), secretaria));

        Assert.Contains("RN-10", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RegistrarPago_ComoOdontologoOPaciente_RechazaAcceso()
    {
        var paciente = new ActorContexto(Guid.NewGuid(), RolCodigo.Paciente.ToDbValue());
        var factory = Substitute.For<IUnitOfWorkFactory>();
        var audit = Substitute.For<IAuditService>();
        var service = new PagoService(factory, _descuentoResolver, audit, TimeProvider.System);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            service.RegistrarPagoAsync(new RegistrarPagoRequest(Guid.NewGuid(), 100m, MetodoPago.Efectivo), paciente));

        Assert.Equal("ACCESO_DENEGADO", ex.CodigoError);
    }
}
