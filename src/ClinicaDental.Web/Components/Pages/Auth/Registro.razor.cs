using System.Globalization;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Pages.Auth;

public partial class Registro : ComponentBase
{
    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "error")]
    public string? ErrorCode { get; set; }

    [SupplyParameterFromQuery(Name = "returnUrl")]
    public string? ReturnUrlQuery { get; set; }

    protected string? ReturnUrl => AuthEndpoints.IsSafeLocalUrl(ReturnUrlQuery) ? ReturnUrlQuery : null;

    protected string MaxAdultBirthDate =>
        DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-18).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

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
