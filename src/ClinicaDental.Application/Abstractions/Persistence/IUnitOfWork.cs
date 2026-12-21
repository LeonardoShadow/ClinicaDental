namespace ClinicaDental.Application.Abstractions.Persistence;

public interface IUnitOfWork : IAsyncDisposable
{
    ISeguridadRepository Seguridad { get; }
    IPacienteRepository Pacientes { get; }
    ICitaRepository Citas { get; }
    IClinicoRepository Clinico { get; }
    IPagoRepository Pagos { get; }
    IReporteRepository Reportes { get; }
    IAdminRepository Admin { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task ReloadAsync<TEntity>(TEntity entity, CancellationToken cancellationToken = default)
        where TEntity : class;

    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default);

    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default);
}

public interface IUnitOfWorkFactory
{
    Task<IUnitOfWork> CreateAsync(CancellationToken cancellationToken = default);
}
