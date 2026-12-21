using ClinicaDental.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Pages;

public partial class NotFound : ComponentBase
{
    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;
}
