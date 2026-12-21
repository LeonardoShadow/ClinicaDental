using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace ClinicaDental.Web.Components.Pages.Secretaria;

public partial class ComprobanteModal : ComponentBase
{
    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter]
    public ComprobanteInternoDto? Comprobante { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    protected async Task PrintAsync()
    {
        await JsRuntime.InvokeVoidAsync("window.print");
    }

    protected Task HandleCloseAsync() => OnClose.InvokeAsync();
}
