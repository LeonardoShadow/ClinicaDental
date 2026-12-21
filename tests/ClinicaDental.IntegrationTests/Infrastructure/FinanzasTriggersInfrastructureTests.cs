using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;

namespace ClinicaDental.IntegrationTests.Infrastructure;

[Collection(PostgresFixtureDefinition.Name)]
public sealed class FinanzasTriggersInfrastructureTests(PostgresTestFixture fixture)
{
    private static readonly Guid MariaPacienteId = Guid.Parse("50000000-0000-4000-8000-000000000001");
    private static readonly Guid ServicioLimpiezaId = Guid.Parse("40000000-0000-4000-8000-000000000002");

    [Fact]
    public async Task CuentaSemilla_Cta20260001_ReflejaColumnasCalculadasYEstadoParcial()
    {
        CuentaCobro? cuenta = await fixture.Pagos.GetCuentaByNumeroAsync("CTA-2026-0001");

        Assert.NotNull(cuenta);
        Assert.Equal(530.00m, cuenta.Subtotal);
        Assert.Equal(530.00m, cuenta.TotalNeto);
        Assert.Equal(200.00m, cuenta.TotalPagado);
        Assert.Equal(330.00m, cuenta.SaldoPendiente);
        Assert.Equal(EstadoCuentaCobro.Parcial, cuenta.Estado);
    }

    [Fact]
    public async Task TriggersFinancierosYColumnasStored_RecalculanSubtotalNetoPagadoYSaldoConReload()
    {
        await fixture.RunRolledBackAsync(async (uow, ct) =>
        {
            CuentaCobro cuenta = await uow.Pagos.AddCuentaCobroAsync(new CuentaCobro
            {
                PacienteId = MariaPacienteId,
                Observaciones = "Cuenta de prueba integración Fase 4"
            }, ct);

            Assert.StartsWith("CTA-", cuenta.NumeroCuenta, StringComparison.Ordinal);
            Assert.Equal(0.00m, cuenta.Subtotal);
            Assert.Equal(EstadoCuentaCobro.Pendiente, cuenta.Estado);

            // Detalle: 2 * 150 - 20 = 280.00 (subtotal_linea GENERATED ALWAYS STORED)
            CuentaCobroDetalle detalle = await uow.Pagos.AddDetalleAsync(new CuentaCobroDetalle
            {
                CuentaCobroId = cuenta.Id,
                ServicioId = ServicioLimpiezaId,
                DescripcionItem = "Limpieza dental + pulido",
                Cantidad = 2,
                PrecioUnitario = 150.00m,
                DescuentoLinea = 20.00m
            }, ct);

            Assert.Equal(280.00m, detalle.SubtotalLinea);

            // Reload obligatorio tras trigger AFTER INSERT en cuenta_cobro_detalles
            await uow.ReloadAsync(cuenta, ct);
            Assert.Equal(280.00m, cuenta.Subtotal);
            Assert.Equal(280.00m, cuenta.TotalNeto);
            Assert.Equal(280.00m, cuenta.SaldoPendiente);
            Assert.Equal(EstadoCuentaCobro.Pendiente, cuenta.Estado);

            // Pago parcial de Bs 100.00 -> saldo 180.00, estado PARCIAL
            Pago pago1 = await uow.Pagos.AddPagoAsync(new Pago
            {
                CuentaCobroId = cuenta.Id,
                PacienteId = MariaPacienteId,
                Monto = 100.00m,
                Moneda = "BOB",
                MetodoPago = MetodoPago.Qr,
                ReferenciaOperacion = "QR-TEST-001"
            }, ct);

            Assert.StartsWith("REC-", pago1.NumeroComprobante, StringComparison.Ordinal);

            await uow.ReloadAsync(cuenta, ct);
            Assert.Equal(100.00m, cuenta.TotalPagado);
            Assert.Equal(180.00m, cuenta.SaldoPendiente);
            Assert.Equal(EstadoCuentaCobro.Parcial, cuenta.Estado);

            // Pago complementario de Bs 180.00 -> saldo 0.00, estado PAGADA
            await uow.Pagos.AddPagoAsync(new Pago
            {
                CuentaCobroId = cuenta.Id,
                PacienteId = MariaPacienteId,
                Monto = 180.00m,
                Moneda = "BOB",
                MetodoPago = MetodoPago.Efectivo
            }, ct);

            await uow.ReloadAsync(cuenta, ct);
            Assert.Equal(280.00m, cuenta.TotalPagado);
            Assert.Equal(0.00m, cuenta.SaldoPendiente);
            Assert.Equal(EstadoCuentaCobro.Pagada, cuenta.Estado);
        });
    }

    [Fact]
    public async Task Rn10YRn11_Sobrepago_EsRechazadoPorTriggerYTraducidoAReglaNegocio()
    {
        ReglaNegocioException ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            fixture.RunRolledBackAsync(async (uow, ct) =>
            {
                CuentaCobro cuenta = await uow.Pagos.AddCuentaCobroAsync(new CuentaCobro
                {
                    PacienteId = MariaPacienteId
                }, ct);

                await uow.Pagos.AddDetalleAsync(new CuentaCobroDetalle
                {
                    CuentaCobroId = cuenta.Id,
                    ServicioId = ServicioLimpiezaId,
                    DescripcionItem = "Servicio de prueba",
                    Cantidad = 1,
                    PrecioUnitario = 100.00m
                }, ct);

                // Sobrepago de 150 sobre 100 -> RN-10/RN-11
                await uow.Pagos.AddPagoAsync(new Pago
                {
                    CuentaCobroId = cuenta.Id,
                    PacienteId = MariaPacienteId,
                    Monto = 150.00m,
                    Moneda = "BOB",
                    MetodoPago = MetodoPago.Transferencia
                }, ct);
            }));

        Assert.Contains("RN-10", ex.CodigoError, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Rn11_AnularCuentaConPagosActivos_EsBloqueadoPorTrigger()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            fixture.RunRolledBackAsync(async (uow, ct) =>
            {
                CuentaCobro cuenta = await uow.Pagos.AddCuentaCobroAsync(new CuentaCobro
                {
                    PacienteId = MariaPacienteId
                }, ct);

                await uow.Pagos.AddDetalleAsync(new CuentaCobroDetalle
                {
                    CuentaCobroId = cuenta.Id,
                    ServicioId = ServicioLimpiezaId,
                    DescripcionItem = "Servicio de prueba",
                    Cantidad = 1,
                    PrecioUnitario = 120.00m
                }, ct);

                await uow.Pagos.AddPagoAsync(new Pago
                {
                    CuentaCobroId = cuenta.Id,
                    PacienteId = MariaPacienteId,
                    Monto = 50.00m,
                    Moneda = "BOB",
                    MetodoPago = MetodoPago.Efectivo
                }, ct);

                await uow.ReloadAsync(cuenta, ct);
                cuenta.Estado = EstadoCuentaCobro.Anulada;
                cuenta.MotivoAnulacion = "Intento de anular con pago activo";

                await uow.Pagos.UpdateCuentaCobroAsync(cuenta, ct);
            }));
    }
}
