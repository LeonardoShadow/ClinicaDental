using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Pages.Portal;

public partial class Odontopediatria : ComponentBase
{
    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IPortalPublicoService PortalPublicoService { get; set; } = default!;

    protected PortalResumenDto? Resumen { get; private set; }
    protected IReadOnlyList<ServicioOdontologico> PediatricServices { get; private set; } = [];
    protected IReadOnlyList<Profesional> PediatricProfessionals { get; private set; } = [];

    protected override async Task OnInitializedAsync()
    {
        Resumen = await PortalPublicoService.ObtenerResumenPortalAsync();
        PediatricServices = await PortalPublicoService.ObtenerServiciosPublicosAsync(AreaAtencion.Infantil);
        PediatricProfessionals = await PortalPublicoService.ObtenerProfesionalesPublicosAsync(area: AreaAtencion.Infantil);
    }
}
