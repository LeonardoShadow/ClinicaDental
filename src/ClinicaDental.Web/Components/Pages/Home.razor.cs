using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Pages;

public partial class Home : ComponentBase
{
    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IPortalPublicoService PortalPublicoService { get; set; } = default!;

    protected PortalResumenDto? Resumen { get; private set; }

    protected IReadOnlyList<ServicioOdontologico> FeaturedServices =>
        Resumen?.Servicios.Take(6).ToList() ?? [];

    protected IReadOnlyList<Profesional> FeaturedProfessionals =>
        Resumen?.Profesionales.Take(3).ToList() ?? [];

    protected override async Task OnInitializedAsync()
    {
        Resumen = await PortalPublicoService.ObtenerResumenPortalAsync();
    }
}
