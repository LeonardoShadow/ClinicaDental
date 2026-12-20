using System.Globalization;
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

public partial class MisDependientes : ComponentBase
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
    protected bool IsSubmitting { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected IReadOnlyList<PacienteEntity> Dependientes { get; private set; } = [];

    protected string Nombres { get; set; } = string.Empty;
    protected string Apellidos { get; set; } = string.Empty;
    protected DateOnly FechaNacimiento { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-7));
    protected ParentescoTutor Parentesco { get; set; } = ParentescoTutor.Padre;
    protected string DocumentoIdentidad { get; set; } = string.Empty;
    protected string SelectedSexoValue { get; set; } = string.Empty;
    protected string TutorDocumento { get; set; } = string.Empty;
    protected string TutorTelefono { get; set; } = string.Empty;

    private ActorContexto? _actor;
    private PacienteEntity? _perfilPropio;

    protected string MinMinorBirthDate =>
        DateOnly.FromDateTime(DateTime.Today.AddYears(-18).AddDays(1)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    protected string MaxTodayDate =>
        DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    protected override async Task OnInitializedAsync()
    {
        await LoadDataAsync();
    }

    protected async Task HandleRegisterDependentAsync()
    {
        if (_actor is null)
        {
            return;
        }

        IsSubmitting = true;
        ErrorMessage = null;

        try
        {
            SexoPaciente? sexo = string.IsNullOrWhiteSpace(SelectedSexoValue)
                ? null
                : DomainEnumExtensions.ParseSexoPaciente(SelectedSexoValue);

            TutorInputDto? tutorDto = null;
            if (Dependientes.Count == 0)
            {
                tutorDto = new TutorInputDto(
                    Nombres: _perfilPropio?.Nombres ?? string.Empty,
                    Apellidos: _perfilPropio?.Apellidos ?? string.Empty,
                    DocumentoIdentidad: TutorDocumento.Trim(),
                    Telefono: TutorTelefono.Trim(),
                    Email: _perfilPropio?.Email,
                    Direccion: _perfilPropio?.Direccion,
                    Parentesco: Parentesco);
            }

            await PacienteService.RegistrarDependienteMenorAsync(
                new RegistrarDependienteRequest(
                    Nombres: Nombres,
                    Apellidos: Apellidos,
                    FechaNacimiento: FechaNacimiento,
                    Parentesco: Parentesco,
                    DocumentoIdentidad: string.IsNullOrWhiteSpace(DocumentoIdentidad) ? null : DocumentoIdentidad.Trim(),
                    Sexo: sexo,
                    DatosTutorSiNoExiste: tutorDto),
                _actor);

            Nombres = string.Empty;
            Apellidos = string.Empty;
            DocumentoIdentidad = string.Empty;
            SelectedSexoValue = string.Empty;

            ToastService.ShowSuccess(
                Localizer["Patient_RegisterDependentTitle"],
                Localizer["Patient_RegisterDependentSuccess"]);

            await LoadDataAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    private async Task LoadDataAsync()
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

            _perfilPropio = await PacienteService.ObtenerPerfilPropioAsync(_actor.UsuarioId);
            Dependientes = await PacienteService.ObtenerDependientesAsync(_actor.UsuarioId);

            if (_perfilPropio is not null)
            {
                if (string.IsNullOrWhiteSpace(TutorDocumento))
                {
                    TutorDocumento = _perfilPropio.DocumentoIdentidad ?? string.Empty;
                }

                if (string.IsNullOrWhiteSpace(TutorTelefono))
                {
                    TutorTelefono = _perfilPropio.Telefono ?? string.Empty;
                }
            }
        }
        finally
        {
            IsLoading = false;
        }
    }
}
