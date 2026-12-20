using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;

namespace ClinicaDental.Web.Components;

public partial class App : ComponentBase
{
    [CascadingParameter]
    private HttpContext? HttpContext { get; set; }

    protected string InitialTheme
    {
        get
        {
            string? cookieTheme = HttpContext?.Request.Cookies["clinica-theme"];
            return string.Equals(cookieTheme, "dark", StringComparison.OrdinalIgnoreCase)
                ? "dark"
                : "light";
        }
    }
}
