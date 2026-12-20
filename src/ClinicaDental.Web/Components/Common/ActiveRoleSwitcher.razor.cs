using System.Security.Claims;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Common;

public partial class ActiveRoleSwitcher : ComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    protected string SelectId { get; } = $"role-{Guid.NewGuid():N}";
    protected RolCodigo? ActiveRole { get; private set; }
    protected IReadOnlyList<RolCodigo> AssignedRoles { get; private set; } = [];

    protected override async Task OnParametersSetAsync()
    {
        if (AuthenticationStateTask is null)
        {
            ActiveRole = null;
            AssignedRoles = [];
            return;
        }

        AuthenticationState state = await AuthenticationStateTask;
        ClaimsPrincipal user = state.User;

        if (user.Identity?.IsAuthenticated == true)
        {
            ActiveRole = user.GetActiveRole();
            AssignedRoles = user.GetAssignedRoles();
        }
        else
        {
            ActiveRole = null;
            AssignedRoles = [];
        }
    }
}
