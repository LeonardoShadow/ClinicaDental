using ClinicaDental.Application.Security;
using ClinicaDental.Domain.Enums;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ClinicaDental.Web.Security;

public static class AuthServiceCollectionExtensions
{
    public const string AuthCookieName = ".ClinicaDental.Auth";

    public static IServiceCollection AddClinicaAuthenticationAndAuthorization(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = AuthCookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.Cookie.IsEssential = true;
                options.LoginPath = "/auth/login";
                options.LogoutPath = "/auth/logout";
                options.AccessDeniedPath = "/auth/acceso-denegado";
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;

                options.Events = new CookieAuthenticationEvents
                {
                    OnRedirectToAccessDenied = context =>
                    {
                        // Devuelve HTTP 403 real (UseStatusCodePagesWithReExecute renderiza /auth/acceso-denegado).
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.RequirePacienteActivo, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim(AuthClaimTypes.ActiveRole, RolCodigo.Paciente.ToDbValue()))
            .AddPolicy(AuthorizationPolicies.RequireSecretariaActiva, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim(AuthClaimTypes.ActiveRole, RolCodigo.Secretaria.ToDbValue()))
            .AddPolicy(AuthorizationPolicies.RequireOdontologoActivo, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim(AuthClaimTypes.ActiveRole, RolCodigo.Odontologo.ToDbValue()))
            .AddPolicy(AuthorizationPolicies.RequireAdminActivo, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim(AuthClaimTypes.ActiveRole, RolCodigo.Administrador.ToDbValue()))
            .AddPolicy(AuthorizationPolicies.RequireCajaActiva, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim(
                          AuthClaimTypes.ActiveRole,
                          RolCodigo.Secretaria.ToDbValue(),
                          RolCodigo.Administrador.ToDbValue()))
            .AddPolicy(AuthorizationPolicies.RequirePersonalInterno, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim(
                          AuthClaimTypes.ActiveRole,
                          RolCodigo.Secretaria.ToDbValue(),
                          RolCodigo.Odontologo.ToDbValue(),
                          RolCodigo.Administrador.ToDbValue()));

        services.AddCascadingAuthenticationState();

        return services;
    }
}
