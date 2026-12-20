using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Pages.Portal;

public partial class Servicios : ComponentBase
{
    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IPortalPublicoService PortalPublicoService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected AreaAtencion? SelectedArea { get; private set; }
    protected string SearchTerm { get; private set; } = string.Empty;

    private IReadOnlyList<ServicioOdontologico> _allServices = [];

    protected IReadOnlyList<ServicioOdontologico> FilteredServices
    {
        get
        {
            IEnumerable<ServicioOdontologico> query = _allServices;

            if (SelectedArea.HasValue)
            {
                query = query.Where(s => s.AreaAtencion == SelectedArea.Value);
            }

            if (!string.IsNullOrWhiteSpace(SearchTerm))
            {
                string term = SearchTerm.Trim();
                query = query.Where(s =>
                    s.Nombre.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || CatalogLocalizationHelper.ServiceName(s, Localizer).Contains(term, StringComparison.OrdinalIgnoreCase)
                    || s.Codigo.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || (s.Descripcion is not null && s.Descripcion.Contains(term, StringComparison.OrdinalIgnoreCase))
                    || (CatalogLocalizationHelper.ServiceDescription(s, Localizer) is { } locDesc
                        && locDesc.Contains(term, StringComparison.OrdinalIgnoreCase)));
            }

            return query.ToList();
        }
    }

    protected override async Task OnInitializedAsync()
    {
        IsLoading = true;
        try
        {
            _allServices = await PortalPublicoService.ObtenerServiciosPublicosAsync();
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected void SelectArea(AreaAtencion? area)
    {
        SelectedArea = area;
    }

    protected void HandleSearchInput(ChangeEventArgs args)
    {
        SearchTerm = args.Value?.ToString() ?? string.Empty;
    }

    protected string GetAreaButtonCss(AreaAtencion? area) =>
        SelectedArea == area ? "btn-cd-primary btn-sm" : "btn-cd-outline btn-sm";
}
