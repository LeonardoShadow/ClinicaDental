using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infrastructure.Persistence.Repositories;

internal sealed class PagoRepository : RepositoryBase, IPagoRepository
{
    public PagoRepository(IDbContextFactory<AppDbContext> contextFactory)
        : base(contextFactory)
    {
    }

    internal PagoRepository(AppDbContext sharedContext)
        : base(sharedContext)
    {
    }

    public Task<CuentaCobro?> GetCuentaByIdAsync(Guid cuentaCobroId, CancellationToken cancellationToken = default) =>
        ExecuteAsync(async context =>
            await context.CuentasCobro
                .AsNoTracking()
                .Include(c => c.Paciente)
                .Include(c => c.Cita)
                .Include(c => c.Detalles.Where(d => d.DeletedAt == null))
                    .ThenInclude(d => d.Servicio)
                .Include(c => c.Pagos.Where(p => p.DeletedAt == null).OrderByDescending(p => p.FechaPago))
                .FirstOrDefaultAsync(
                    c => c.Id == cuentaCobroId && c.DeletedAt == null,
                    cancellationToken), cancellationToken);

    public Task<CuentaCobro?> GetCuentaByNumeroAsync(string numeroCuenta, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(numeroCuenta);
        string num = numeroCuenta.Trim();

        return ExecuteAsync(async context =>
            await context.CuentasCobro
                .AsNoTracking()
                .Include(c => c.Paciente)
                .Include(c => c.Cita)
                .Include(c => c.Detalles.Where(d => d.DeletedAt == null))
                    .ThenInclude(d => d.Servicio)
                .Include(c => c.Pagos.Where(p => p.DeletedAt == null).OrderByDescending(p => p.FechaPago))
                .FirstOrDefaultAsync(
                    c => c.NumeroCuenta == num && c.DeletedAt == null,
                    cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyList<CuentaCobro>> GetCuentasPorPacienteAsync(
        Guid pacienteId,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<CuentaCobro>>(async context =>
            await context.CuentasCobro
                .AsNoTracking()
                .Include(c => c.Detalles.Where(d => d.DeletedAt == null))
                .Include(c => c.Pagos.Where(p => p.DeletedAt == null))
                .Where(c => c.PacienteId == pacienteId && c.DeletedAt == null)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<CuentaCobro>> GetCuentasConSaldoPendienteAsync(CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<CuentaCobro>>(async context =>
            await context.CuentasCobro
                .AsNoTracking()
                .Include(c => c.Paciente)
                .Where(c =>
                    c.DeletedAt == null
                    && c.Estado != EstadoCuentaCobro.Anulada
                    && c.SaldoPendiente > 0m)
                .OrderByDescending(c => c.SaldoPendiente)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<CuentaCobro> AddCuentaCobroAsync(CuentaCobro cuenta, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cuenta);

        return ExecuteAsync(async context =>
        {
            context.CuentasCobro.Add(cuenta);
            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(cuenta).ReloadAsync(cancellationToken);
            return cuenta;
        }, cancellationToken);
    }

    public Task<CuentaCobro> UpdateCuentaCobroAsync(CuentaCobro cuenta, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cuenta);

        return ExecuteAsync(async context =>
        {
            context.CuentasCobro.Update(cuenta);
            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(cuenta).ReloadAsync(cancellationToken);
            return cuenta;
        }, cancellationToken);
    }

    public Task<CuentaCobroDetalle> AddDetalleAsync(
        CuentaCobroDetalle detalle,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(detalle);

        return ExecuteAsync(async context =>
        {
            context.CuentaCobroDetalles.Add(detalle);
            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(detalle).ReloadAsync(cancellationToken);
            return detalle;
        }, cancellationToken);
    }

    public Task<Pago> AddPagoAsync(Pago pago, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pago);

        return ExecuteAsync(async context =>
        {
            context.Pagos.Add(pago);
            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(pago).ReloadAsync(cancellationToken);
            return pago;
        }, cancellationToken);
    }

    public Task<Pago> UpdatePagoAsync(Pago pago, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pago);

        return ExecuteAsync(async context =>
        {
            context.Pagos.Update(pago);
            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(pago).ReloadAsync(cancellationToken);
            return pago;
        }, cancellationToken);
    }
}
