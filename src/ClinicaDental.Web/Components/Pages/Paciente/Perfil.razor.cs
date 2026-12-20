using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using PacienteEntity = ClinicaDental.Domain.Entities.Operacion.Paciente;

namespace ClinicaDental.Web.Components.Pages.Paciente;

public partial class Perfil : ComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IPacienteService PacienteService { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected bool IsSaving { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected PacienteEntity? PerfilPaciente { get; private set; }

    protected string Nombres { get; set; } = string.Empty;
    protected string Apellidos { get; set; } = string.Empty;
    protected DateOnly FechaNacimiento { get; set; }
    protected string DocumentoIdentidad { get; set; } = string.Empty;
    protected string SelectedSexoValue { get; set; } = string.Empty;
    protected string Telefono { get; set; } = string.Empty;
    protected string Email { get; set; } = string.Empty;
    protected string Direccion { get; set; } = string.Empty;
    protected string ContactoEmergenciaNombre { get; set; } = string.Empty;
    protected string ContactoEmergenciaTelefono { get; set; } = string.Empty;

    private ActorContexto? _actor;

    protected override async Task OnInitializedAsync()
    {
        IsLoading = true;
        try
        {
            if (AuthenticationStateTask is null)
            {
                return;
            }

            AuthenticationState authState = await AuthenticationStateTask;
            _actor = authState.User.ToActorContexto();
            if (_actor is null)
            {
                return;
            }

            PerfilPaciente = await PacienteService.ObtenerPerfilPropioAsync(_actor.UsuarioId);
            if (PerfilPaciente is not null)
            {
                HydrateForm(PerfilPaciente);
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected async Task HandleSaveAsync()
    {
        if (PerfilPaciente is null || _actor is null)
        {
            return;
        }

        IsSaving = true;
        ErrorMessage = null;

        try
        {
            SexoPaciente? sexo = string.IsNullOrWhiteSpace(SelectedSexoValue)
                ? null
                : DomainEnumExtensions.ParseSexoPaciente(SelectedSexoValue);

            PerfilPaciente = await PacienteService.ActualizarPacienteAsync(
                PerfilPaciente.Id,
                new ActualizarPacienteRequest(
                    Nombres: Nombres,
                    Apellidos: Apellidos,
                    FechaNacimiento: FechaNacimiento,
                    DocumentoIdentidad: string.IsNullOrWhiteSpace(DocumentoIdentidad) ? null : DocumentoIdentidad.Trim(),
                    Sexo: sexo,
                    Telefono: string.IsNullOrWhiteSpace(Telefono) ? null : Telefono.Trim(),
                    Email: string.IsNullOrWhiteSpace(Email) ? null : Email.Trim(),
                    Direccion: string.IsNullOrWhiteSpace(Direccion) ? null : Direccion.Trim(),
                    ContactoEmergenciaNombre: string.IsNullOrWhiteSpace(ContactoEmergenciaNombre) ? null : ContactoEmergenciaNombre.Trim(),
                    ContactoEmergenciaTelefono: string.IsNullOrWhiteSpace(ContactoEmergenciaTelefono) ? null : ContactoEmergenciaTelefono.Trim()),
                _actor);

            HydrateForm(PerfilPaciente);
            ToastService.ShowSuccess(Localizer["Patient_ProfileTitle"], Localizer["Patient_ProfileSaved"]);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsSaving = false;
        }
    }

    private void HydrateForm(PacienteEntity paciente)
    {
        Nombres = paciente.Nombres;
        Apellidos = paciente.Apellidos;
        FechaNacimiento = paciente.FechaNacimiento;
        DocumentoIdentidad = paciente.DocumentoIdentidad ?? string.Empty;
        SelectedSexoValue = paciente.Sexo.HasValue ? paciente.Sexo.Value.ToDbValue() : string.Empty;
        Telefono = paciente.Telefono ?? string.Empty;
        Email = paciente.Email ?? string.Empty;
        Direccion = paciente.Direccion ?? string.Empty;
        ContactoEmergenciaNombre = paciente.ContactoEmergenciaNombre ?? string.Empty;
        ContactoEmergenciaTelefono = paciente.ContactoEmergenciaTelefono ?? string.Empty;
    }
}
