using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Services.Security;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicaDental.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }
}
