using ClinicaDental.Application.Common;
using ClinicaDental.Application.Patterns.Strategy;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Application.Abstractions.Services;

public sealed record CuentaDetalleInputDto(
    Guid ServicioId,
    string DescripcionItem,
    int Cantidad,
    decimal PrecioUnitario,
    decimal DescuentoLinea = 0m,
    Guid? ProcedimientoClinicoId = null);

public sealed record CrearCuentaCobroRequest(
    Guid PacienteId,
    IReadOnlyList<CuentaDetalleInputDto> Detalles,
    Guid? CitaId = null,
    TipoDescuento TipoDescuento = TipoDescuento.Ninguno,
    decimal ValorDescuento = 0m,
    string? MotivoDescuento = null,
    string? Observaciones = null);

public sealed record RegistrarPagoRequest(
    Guid CuentaCobroId,
    decimal Monto,
    MetodoPago MetodoPago,
    string? ReferenciaOperacion = null,
    string? Observaciones = null);

public sealed record ComprobanteInternoDto(
    string NumeroComprobante,
    string NumeroCuenta,
    string NombrePaciente,
    decimal MontoPagado,
    string Moneda,
    MetodoPago MetodoPago,
    DateTimeOffset FechaPago,
    decimal TotalCuentaNeto,
    decimal TotalPagadoAcumulado,
    decimal SaldoPendienteActual,
    string? ReferenciaOperacion);

public sealed record PagoRegistradoDto(
    Pago Pago,
    CuentaCobro CuentaActualizada,
    ComprobanteInternoDto Comprobante);

public interface IPagoService
{
    Task<CuentaCobro> ObtenerCuentaPorIdAsync(
        Guid cuentaCobroId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CuentaCobro>> ObtenerCuentasPorPacienteAsync(
        Guid pacienteId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CuentaCobro>> ObtenerCuentasConSaldoPendienteAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<CuentaCobro> CrearCuentaCobroAsync(
        CrearCuentaCobroRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<CuentaCobro> AplicarDescuentoAsync(
        Guid cuentaCobroId,
        TipoDescuento tipoDescuento,
        decimal valorDescuento,
        string motivoDescuento,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<PagoRegistradoDto> RegistrarPagoAsync(
        RegistrarPagoRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<CuentaCobro> AnularPagoAsync(
        Guid cuentaCobroId,
        Guid pagoId,
        string motivoAnulacion,
        ActorContexto actor,
        CancellationToken cancellationToken = default);
}
