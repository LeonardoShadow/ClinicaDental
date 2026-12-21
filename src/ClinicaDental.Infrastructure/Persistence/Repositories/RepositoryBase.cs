using System.Runtime.ExceptionServices;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Infrastructure.Persistence.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infrastructure.Persistence.Repositories;

internal abstract class RepositoryBase
{
    private readonly IDbContextFactory<AppDbContext>? _contextFactory;
    private readonly AppDbContext? _sharedContext;

    protected RepositoryBase(IDbContextFactory<AppDbContext> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        _contextFactory = contextFactory;
    }

    protected RepositoryBase(AppDbContext sharedContext)
    {
        ArgumentNullException.ThrowIfNull(sharedContext);
        _sharedContext = sharedContext;
    }

    protected async Task<TResult> ExecuteAsync<TResult>(
        Func<AppDbContext, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);

        try
        {
            if (_sharedContext is not null)
            {
                return await operation(_sharedContext);
            }

            await using AppDbContext context = await _contextFactory!.CreateDbContextAsync(cancellationToken);
            return await operation(context);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            RethrowTranslated(ex);
            throw;
        }
    }

    protected async Task ExecuteAsync(
        Func<AppDbContext, Task> operation,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);

        try
        {
            if (_sharedContext is not null)
            {
                await operation(_sharedContext);
                return;
            }

            await using AppDbContext context = await _contextFactory!.CreateDbContextAsync(cancellationToken);
            await operation(context);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            RethrowTranslated(ex);
            throw;
        }
    }

    protected static void RethrowTranslated(Exception exception)
    {
        DomainException? translated = PostgresExceptionTranslator.TryTranslate(exception);
        if (translated is not null)
        {
            throw translated;
        }

        ExceptionDispatchInfo.Capture(exception).Throw();
    }
}
