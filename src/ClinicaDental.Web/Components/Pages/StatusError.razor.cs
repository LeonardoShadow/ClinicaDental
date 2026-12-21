using Microsoft.AspNetCore.Components;

namespace ClinicaDental.Web.Components.Pages;

public partial class StatusError : ComponentBase
{
    [Parameter]
    public int Code { get; set; }
}
