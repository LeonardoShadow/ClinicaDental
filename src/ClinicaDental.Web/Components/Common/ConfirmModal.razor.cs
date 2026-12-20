using ClinicaDental.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Common;

public partial class ConfirmModal : ComponentBase
{
    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter]
    public string Title { get; set; } = string.Empty;

    [Parameter]
    public string Message { get; set; } = string.Empty;

    [Parameter]
    public string? ConfirmText { get; set; }

    [Parameter]
    public string? CancelText { get; set; }

    [Parameter]
    public bool IsDestructive { get; set; }

    [Parameter]
    public EventCallback OnConfirm { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    protected string TitleId { get; } = $"modal-title-{Guid.NewGuid():N}";

    protected string ConfirmButtonCss => IsDestructive ? "btn btn-danger" : "btn-cd-primary";

    protected Task HandleConfirmAsync() => OnConfirm.InvokeAsync();

    protected Task HandleCancelAsync() => OnCancel.InvokeAsync();
}
