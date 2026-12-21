using ClinicaDental.Domain.Enums;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Layout;

public partial class NavMenu : ComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    protected RolCodigo? ActiveRole { get; private set; }

    protected override async Task OnParametersSetAsync()
    {
        if (AuthenticationStateTask is null)
        {
            ActiveRole = null;
            return;
        }

        AuthenticationState state = await AuthenticationStateTask;
        ActiveRole = state.User.Identity?.IsAuthenticated == true
            ? state.User.GetActiveRole()
            : null;
    }
}
