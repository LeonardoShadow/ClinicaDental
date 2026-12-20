using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Common;

public partial class ToastContainer : ComponentBase, IDisposable
{
    [Inject]
    private ToastService ToastService { get; set; } = default!;

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    protected IReadOnlyList<ToastMessage> Messages => ToastService.Messages;

    protected override void OnInitialized()
    {
        ToastService.OnChange += HandleToastChanged;
    }

    private void HandleToastChanged()
    {
        _ = InvokeAsync(StateHasChanged);
    }

    protected void Dismiss(Guid id)
    {
        ToastService.Dismiss(id);
    }

    protected static string GetToastCssClass(ToastLevel level) => level switch
    {
        ToastLevel.Success => "cd-toast-success",
        ToastLevel.Warning => "cd-toast-warning",
        ToastLevel.Danger => "cd-toast-danger",
        _ => "cd-toast-info"
    };

    public void Dispose()
    {
        ToastService.OnChange -= HandleToastChanged;
        GC.SuppressFinalize(this);
    }
}
