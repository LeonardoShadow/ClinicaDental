using System.Runtime.ExceptionServices;
using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Infrastructure.Persistence.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ClinicaDental.Infrastructure.Persistence.Repositories;

internal sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private bool _disposed;

    public EfUnitOfWork(AppDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;

        Seguridad = new SeguridadRepository(_context);
        Pacientes = new PacienteRepository(_context);
        Citas = new CitaRepository(_context);
        Clinico = new ClinicoRepository(_context);
        Pagos = new PagoRepository(_context);
        Reportes = new ReporteRepository(_context);
        Admin = new AdminRepository(_context);
    }

    public ISeguridadRepository Seguridad { get; }
    public IPacienteRepository Pacientes { get; }
    public ICitaRepository Citas { get; }
    public IClinicoRepository Clinico { get; }
    public IPagoRepository Pagos { get; }
    public IReporteRepository Reportes { get; }
    public IAdminRepository Admin { get; }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            DomainException? translated = PostgresExceptionTranslator.TryTranslate(ex);
            if (translated is not null)
            {
                throw translated;
            }

            ExceptionDispatchInfo.Capture(ex).Throw();
            throw;
        }
    }

    public async Task ReloadAsync<TEntity>(TEntity entity, CancellationToken cancellationToken = default)
        where TEntity : class
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(entity);

        await _context.Entry(entity).ReloadAsync(cancellationToken);
    }

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(operation);

        IExecutionStrategy strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async ct =>
        {
            await using IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync(ct);
            try
            {
                await operation(ct);
                await transaction.CommitAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await TrySafeRollbackAsync(transaction);
                DomainException? translated = PostgresExceptionTranslator.TryTranslate(ex);
                if (translated is not null)
                {
                    throw translated;
                }

                ExceptionDispatchInfo.Capture(ex).Throw();
            }
        }, cancellationToken);
    }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(operation);

        IExecutionStrategy strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async ct =>
        {
            await using IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync(ct);
            try
            {
                TResult result = await operation(ct);
                await transaction.CommitAsync(ct);
                return result;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await TrySafeRollbackAsync(transaction);
                DomainException? translated = PostgresExceptionTranslator.TryTranslate(ex);
                if (translated is not null)
                {
                    throw translated;
                }

                ExceptionDispatchInfo.Capture(ex).Throw();
                throw;
            }
        }, cancellationToken);
    }

    private static async Task TrySafeRollbackAsync(IDbContextTransaction transaction)
    {
        try
        {
            await transaction.RollbackAsync(CancellationToken.None);
        }
        catch (ObjectDisposedException)
        {
            // La conexión/transacción ya fue cerrada por Npgsql al abortar el comando; se preserva la excepción original.
        }
        catch (InvalidOperationException)
        {
            // Transacción ya completada o cerrada; se preserva la excepción original.
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await _context.DisposeAsync();
    }
}

internal sealed class EfUnitOfWorkFactory(IDbContextFactory<AppDbContext> contextFactory) : IUnitOfWorkFactory
{
    public async Task<IUnitOfWork> CreateAsync(CancellationToken cancellationToken = default)
    {
        AppDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return new EfUnitOfWork(context);
    }
}
