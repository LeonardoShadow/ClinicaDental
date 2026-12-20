using ClinicaDental.Application;
using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Infrastructure;
using ClinicaDental.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicaDental.IntegrationTests.Infrastructure;

public sealed class PostgresTestFixture : IAsyncLifetime
{
    private ServiceProvider? _serviceProvider;

    public IDbContextFactory<AppDbContext> ContextFactory =>
        ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();

    public IUnitOfWorkFactory UnitOfWorkFactory =>
        ServiceProvider.GetRequiredService<IUnitOfWorkFactory>();

    public ISeguridadRepository Seguridad =>
        ServiceProvider.GetRequiredService<ISeguridadRepository>();

    public IPacienteRepository Pacientes =>
        ServiceProvider.GetRequiredService<IPacienteRepository>();

    public ICitaRepository Citas =>
        ServiceProvider.GetRequiredService<ICitaRepository>();

    public IClinicoRepository Clinico =>
        ServiceProvider.GetRequiredService<IClinicoRepository>();

    public IPagoRepository Pagos =>
        ServiceProvider.GetRequiredService<IPagoRepository>();

    public IReporteRepository Reportes =>
        ServiceProvider.GetRequiredService<IReporteRepository>();

    public IPasswordHashingService PasswordHasher =>
        ServiceProvider.GetRequiredService<IPasswordHashingService>();

    public IDevSeedPasswordUpdater SeedPasswordUpdater =>
        ServiceProvider.GetRequiredService<IDevSeedPasswordUpdater>();

    public IPortalPublicoService PortalPublicoService =>
        ServiceProvider.GetRequiredService<IPortalPublicoService>();

    public IPacienteService PacienteService =>
        ServiceProvider.GetRequiredService<IPacienteService>();

    public ICitaService CitaService =>
        ServiceProvider.GetRequiredService<ICitaService>();

    public IClinicoService ClinicoService =>
        ServiceProvider.GetRequiredService<IClinicoService>();

    public IPagoService PagoService =>
        ServiceProvider.GetRequiredService<IPagoService>();

    public IAdminService AdminService =>
        ServiceProvider.GetRequiredService<IAdminService>();

    public IReporteService ReporteService =>
        ServiceProvider.GetRequiredService<IReporteService>();

    public string DevSeedPassword { get; private set; } = "Clinica2026!";

    private ServiceProvider ServiceProvider =>
        _serviceProvider ?? throw new InvalidOperationException("PostgresTestFixture no inicializado.");

    public async Task InitializeAsync()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddUserSecrets<PostgresTestFixture>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        string? connectionString =
            configuration.GetConnectionString(ClinicaDental.Infrastructure.DependencyInjection.DefaultConnectionName)
            ?? configuration["CLINICA_DENTAL_CONNECTION_STRING"];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Configure 'ConnectionStrings:DefaultConnection' con dotnet user-secrets en ClinicaDental.IntegrationTests " +
                "(o variable de entorno CLINICA_DENTAL_CONNECTION_STRING) apuntando a PostgreSQL 19 local (clinica_dental).");
        }

        string? configuredSeedPwd = configuration["Security:DevSeedPassword"];
        if (!string.IsNullOrWhiteSpace(configuredSeedPwd))
        {
            DevSeedPassword = configuredSeedPwd;
        }

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure(connectionString);
        _serviceProvider = services.BuildServiceProvider();

        await using AppDbContext context = await ContextFactory.CreateDbContextAsync();
        bool canConnect = await context.Database.CanConnectAsync();
        if (!canConnect)
        {
            throw new InvalidOperationException("No se pudo conectar a PostgreSQL 19 local (clinica_dental).");
        }
    }

    public async Task DisposeAsync()
    {
        if (_serviceProvider is not null)
        {
            await _serviceProvider.DisposeAsync();
        }
    }

    public async Task RunRolledBackAsync(Func<IUnitOfWork, CancellationToken, Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        await using IUnitOfWork uow = await UnitOfWorkFactory.CreateAsync();
        try
        {
            await uow.ExecuteInTransactionAsync(async ct =>
            {
                await action(uow, ct);
                throw new RollbackTestTransactionException();
            });
        }
        catch (RollbackTestTransactionException)
        {
            // Rollback intencional para mantener clinica_dental intacta tras cada prueba.
        }
    }

    private sealed class RollbackTestTransactionException : Exception;
}

[CollectionDefinition(Name)]
public sealed class PostgresFixtureDefinition : ICollectionFixture<PostgresTestFixture>
{
    public const string Name = "PostgreSQL19";
}
