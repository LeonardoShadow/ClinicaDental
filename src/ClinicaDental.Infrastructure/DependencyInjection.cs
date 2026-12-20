using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Infrastructure.Persistence;
using ClinicaDental.Infrastructure.Persistence.Repositories;
using ClinicaDental.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicaDental.Infrastructure;

public static class DependencyInjection
{
    public const string DefaultConnectionName = "DefaultConnection";

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        string? connectionString = configuration.GetConnectionString(DefaultConnectionName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"No se encontró la cadena de conexión 'ConnectionStrings:{DefaultConnectionName}'. Configure dotnet user-secrets o variables de entorno.");
        }

        return services.AddInfrastructure(connectionString);
    }

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("La cadena de conexión PostgreSQL no puede estar vacía.", nameof(connectionString));
        }

        // Uso obligatorio de IDbContextFactory<AppDbContext> para evitar conflictos de concurrencia sobre circuitos Blazor Server.
        // EnableRetryOnFailure reintenta únicamente errores transitorios de red/PostgreSQL (nunca 23P01, 23514, 23001 ni 23505).
        services.AddDbContextFactory<AppDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null);
                npgsql.CommandTimeout(30);
            });
        });

        services.AddSingleton<IPasswordHashingService>(_ => new Argon2idPasswordHasher());
        services.AddScoped<IDevSeedPasswordUpdater, DevSeedPasswordUpdater>();
        services.AddScoped<IUnitOfWorkFactory, EfUnitOfWorkFactory>();
        services.AddScoped<ISeguridadRepository, SeguridadRepository>();
        services.AddScoped<IPacienteRepository, PacienteRepository>();
        services.AddScoped<ICitaRepository, CitaRepository>();
        services.AddScoped<IClinicoRepository, ClinicoRepository>();
        services.AddScoped<IPagoRepository, PagoRepository>();
        services.AddScoped<IReporteRepository, ReporteRepository>();
        services.AddScoped<IAdminRepository, AdminRepository>();

        return services;
    }
}
