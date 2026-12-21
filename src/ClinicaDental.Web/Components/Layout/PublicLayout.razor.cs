using ClinicaDental.Application.Security;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Layout;

public partial class PublicLayout : LayoutComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    protected string DashboardHref { get; private set; } = "/";

    protected override async Task OnParametersSetAsync()
    {
        if (AuthenticationStateTask is null)
        {
            DashboardHref = "/";
            return;
        }

        AuthenticationState state = await AuthenticationStateTask;
        RolCodigo? activeRole = state.User.GetActiveRole();
        DashboardHref = activeRole.HasValue
            ? SupportedCultures.GetDefaultHomeRoute(activeRole.Value)
            : "/";
    }
}
