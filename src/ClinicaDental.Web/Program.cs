using System.Globalization;
using ApexCharts;
using ClinicaDental.Application;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Security;
using ClinicaDental.Infrastructure;
using ClinicaDental.Web.Components;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Localization;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddClinicaAuthenticationAndAuthorization();
builder.Services.AddLocalization();
builder.Services.AddApexCharts();
builder.Services.AddScoped<ToastService>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

WebApplication app = builder.Build();

// Actualización explícita de hashes semilla en Development solo si está habilitada en configuración/user-secrets.
if (app.Environment.IsDevelopment()
    && app.Configuration.GetValue<bool>("Security:AutoUpdateSeedPasswords"))
{
    string? devSeedPassword = app.Configuration["Security:DevSeedPassword"];
    if (!string.IsNullOrWhiteSpace(devSeedPassword))
    {
        await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
        IDevSeedPasswordUpdater updater = scope.ServiceProvider.GetRequiredService<IDevSeedPasswordUpdater>();
        await updater.UpdatePlaceholderHashesAsync(devSeedPassword);
    }
}

CultureInfo[] supportedCultures = SupportedCultures.All
    .Select(code => new CultureInfo(code))
    .ToArray();

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(SupportedCultures.Spanish),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures,
    RequestCultureProviders =
    [
        new CookieRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    ]
};

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseRequestLocalization(localizationOptions);
app.UseStatusCodePagesWithReExecute("/status/{0}", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAuthAndCultureEndpoints();
app.MapClinicaApiEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public partial class Program;
