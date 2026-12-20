using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Pages.Portal;

public partial class Profesionales : ComponentBase
{
    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IPortalPublicoService PortalPublicoService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected IReadOnlyList<Profesional> ProfesionalesList { get; private set; } = [];

    protected override async Task OnInitializedAsync()
    {
        IsLoading = true;
        try
        {
            ProfesionalesList = await PortalPublicoService.ObtenerProfesionalesPublicosAsync();
        }
        finally
        {
            IsLoading = false;
        }
    }
}
