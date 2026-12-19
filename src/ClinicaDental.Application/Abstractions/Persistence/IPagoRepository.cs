using ClinicaDental.Domain.Entities.Operacion;

namespace ClinicaDental.Application.Abstractions.Persistence;

public interface IPagoRepository
{
    Task<CuentaCobro?> GetCuentaByIdAsync(Guid cuentaCobroId, CancellationToken cancellationToken = default);
    Task<CuentaCobro?> GetCuentaByNumeroAsync(string numeroCuenta, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CuentaCobro>> GetCuentasPorPacienteAsync(
        Guid pacienteId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CuentaCobro>> GetCuentasConSaldoPendienteAsync(CancellationToken cancellationToken = default);
    Task<CuentaCobro> AddCuentaCobroAsync(CuentaCobro cuenta, CancellationToken cancellationToken = default);
    Task<CuentaCobro> UpdateCuentaCobroAsync(CuentaCobro cuenta, CancellationToken cancellationToken = default);
    Task<CuentaCobroDetalle> AddDetalleAsync(CuentaCobroDetalle detalle, CancellationToken cancellationToken = default);
    Task<Pago> AddPagoAsync(Pago pago, CancellationToken cancellationToken = default);
    Task<Pago> UpdatePagoAsync(Pago pago, CancellationToken cancellationToken = default);
}
