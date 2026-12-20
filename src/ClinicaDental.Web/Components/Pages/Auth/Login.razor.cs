using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Pages.Auth;

public partial class Login : ComponentBase
{
    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "error")]
    public string? ErrorCode { get; set; }

    [SupplyParameterFromQuery(Name = "returnUrl")]
    public string? ReturnUrlQuery { get; set; }

    protected string? ReturnUrl => AuthEndpoints.IsSafeLocalUrl(ReturnUrlQuery) ? ReturnUrlQuery : null;

    protected string? ErrorMessage
    {
        get
        {
            if (string.IsNullOrWhiteSpace(ErrorCode))
            {
                return null;
            }

            LocalizedString localized = Localizer[$"Auth_Error_{ErrorCode.Trim()}"];
            return localized.ResourceNotFound ? Localizer["Auth_Error_Generic"] : localized.Value;
        }
    }
}
