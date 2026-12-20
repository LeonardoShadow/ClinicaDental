using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using PacienteEntity = ClinicaDental.Domain.Entities.Operacion.Paciente;

namespace ClinicaDental.Web.Components.Pages.Odontologo;

public partial class ExpedientesClinicos : ComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IClinicoService ClinicoService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected string? ErrorMessage { get; private set; }
    protected string SearchTerm { get; set; } = string.Empty;
    protected IReadOnlyList<PacienteEntity> AuthorizedPatients { get; private set; } = [];

    private ActorContexto? _actor;

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState state = await AuthenticationStateTask;
            _actor = state.User.ToActorContexto();
        }

        await LoadAuthorizedPatientsAsync();
    }

    protected async Task LoadAuthorizedPatientsAsync()
    {
        if (_actor is null)
        {
            IsLoading = false;
            return;
        }

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            AuthorizedPatients = await ClinicoService.ObtenerPacientesAutorizadosAsync(
                string.IsNullOrWhiteSpace(SearchTerm) ? null : SearchTerm.Trim(),
                _actor);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            AuthorizedPatients = [];
        }
        finally
        {
            IsLoading = false;
        }
    }
}
