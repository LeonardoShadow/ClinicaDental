using ClinicaDental.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace ClinicaDental.Web.Components.Common;

public partial class ThemeToggle : ComponentBase
{
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    protected bool IsDark { get; private set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            string? theme = await JsRuntime.InvokeAsync<string>("clinicaTheme.get");
            bool nextIsDark = string.Equals(theme, "dark", StringComparison.OrdinalIgnoreCase);
            if (nextIsDark != IsDark)
            {
                IsDark = nextIsDark;
                StateHasChanged();
            }
        }
        catch (JSException)
        {
            // En SSR o entornos sin JS activo mantiene tema claro por defecto.
        }
        catch (InvalidOperationException)
        {
            // Interop no disponible durante prerender estático.
        }
    }

    protected async Task ToggleThemeAsync()
    {
        try
        {
            string? theme = await JsRuntime.InvokeAsync<string>("clinicaTheme.toggle");
            IsDark = string.Equals(theme, "dark", StringComparison.OrdinalIgnoreCase);
        }
        catch (JSException)
        {
            IsDark = !IsDark;
        }
        catch (InvalidOperationException)
        {
            IsDark = !IsDark;
        }
    }
}
