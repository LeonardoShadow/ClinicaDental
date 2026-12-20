using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Patterns.State;
using ClinicaDental.Application.Patterns.Strategy;
using ClinicaDental.Application.Services.Admin;
using ClinicaDental.Application.Services.Citas;
using ClinicaDental.Application.Services.Clinico;
using ClinicaDental.Application.Services.Pacientes;
using ClinicaDental.Application.Services.Pagos;
using ClinicaDental.Application.Services.Portal;
using ClinicaDental.Application.Services.Reportes;
using ClinicaDental.Application.Services.Security;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicaDental.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton(TimeProvider.System);

        // Patrón State (Máquina de estados de Cita sincronizada con PostgreSQL)
        services.AddSingleton<ICitaStateMachine, CitaStateMachine>();

        // Patrón Strategy (Disponibilidad de slots y cálculo de descuentos)
        services.AddSingleton<ISlotAvailabilityStrategy, EstandarSlotStrategy>();
        services.AddSingleton<ISlotAvailabilityStrategy, OdontopediatriaSlotStrategy>();
        services.AddSingleton<ISlotAvailabilityStrategyResolver, SlotAvailabilityStrategyResolver>();

        services.AddSingleton<IDescuentoStrategy, SinDescuentoStrategy>();
        services.AddSingleton<IDescuentoStrategy, PorcentajeDescuentoStrategy>();
        services.AddSingleton<IDescuentoStrategy, MontoFijoDescuentoStrategy>();
        services.AddSingleton<IDescuentoStrategyResolver, DescuentoStrategyResolver>();

        // Servicios de seguridad y negocio
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPortalPublicoService, PortalPublicoService>();
        services.AddScoped<IPacienteService, PacienteService>();
        services.AddScoped<ICitaService, CitaService>();
        services.AddScoped<IClinicoService, ClinicoService>();
        services.AddScoped<IPagoService, PagoService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IReporteService, ReporteService>();

        return services;
    }
}
