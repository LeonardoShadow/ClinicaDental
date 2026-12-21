using System.Globalization;
using ClinicaDental.Application.Security;
using ClinicaDental.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Common;

public partial class LanguageSelector : ComponentBase
{
    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    protected string SelectId { get; } = $"lang-{Guid.NewGuid():N}";

    protected string CurrentCulture =>
        SupportedCultures.NormalizeOrDefault(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

    protected string CurrentReturnUrl
    {
        get
        {
            string relative = Navigation.ToBaseRelativePath(Navigation.Uri);
            return string.IsNullOrEmpty(relative) ? "/" : "/" + relative.TrimStart('/');
        }
    }
}
