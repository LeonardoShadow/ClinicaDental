using System.ComponentModel.DataAnnotations;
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

namespace ClinicaDental.Web.Components.Pages.Secretaria;

public partial class PacientesTutores : ComponentBase
{
    protected sealed class PacienteFormModel
    {
        [Required]
        [StringLength(120)]
        public string Nombres { get; set; } = string.Empty;

        [Required]
        [StringLength(120)]
        public string Apellidos { get; set; } = string.Empty;

        public DateOnly FechaNacimiento { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-25));

        [StringLength(40)]
        public string? DocumentoIdentidad { get; set; }

        public SexoPaciente? Sexo { get; set; }

        [StringLength(30)]
        public string? Telefono { get; set; }

        [StringLength(180)]
        public string? Email { get; set; }

        [StringLength(250)]
        public string? Direccion { get; set; }

        [StringLength(160)]
        public string? ContactoEmergenciaNombre { get; set; }

        [StringLength(30)]
        public string? ContactoEmergenciaTelefono { get; set; }

        [StringLength(120)]
        public string? TutorNombres { get; set; }

        [StringLength(120)]
        public string? TutorApellidos { get; set; }

        [StringLength(40)]
        public string? TutorDocumento { get; set; }

        [StringLength(30)]
        public string? TutorTelefono { get; set; }

        [StringLength(180)]
        public string? TutorEmail { get; set; }

        public ParentescoTutor TutorParentesco { get; set; } = ParentescoTutor.Padre;
    }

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
    protected string SearchTerm { get; set; } = string.Empty;
    protected bool? SoloMenoresFilter { get; private set; }

    protected IReadOnlyList<PacienteEntity> Pacientes { get; private set; } = [];
    protected bool IsFormVisible { get; private set; }
    protected Guid? EditingPacienteId { get; private set; }
    protected PacienteFormModel FormModel { get; private set; } = new();

    private ActorContexto? _actor;

    protected bool IsFormMinor => CalcularEdad(FormModel.FechaNacimiento) < 18;

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState authState = await AuthenticationStateTask;
            _actor = authState.User.ToActorContexto();
        }

        await SearchAsync();
    }

    protected async Task SearchAsync()
    {
        if (_actor is null)
        {
            Pacientes = [];
            IsLoading = false;
            return;
        }

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            Pacientes = await PacienteService.BuscarPacientesAsync(
                string.IsNullOrWhiteSpace(SearchTerm) ? null : SearchTerm.Trim(),
                SoloMenoresFilter,
                limite: 50,
                _actor);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            Pacientes = [];
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected Task SetMinorFilterAsync(bool? soloMenores)
    {
        SoloMenoresFilter = soloMenores;
        return SearchAsync();
    }

    protected void StartCreate()
    {
        ErrorMessage = null;
        EditingPacienteId = null;
        FormModel = new PacienteFormModel();
        IsFormVisible = true;
    }

    protected async Task StartEditAsync(Guid pacienteId)
    {
        if (_actor is null)
        {
            return;
        }

        ErrorMessage = null;
        try
        {
            PacienteEntity entity = await PacienteService.ObtenerPacienteAutorizadoAsync(pacienteId, _actor);
            EditingPacienteId = entity.Id;
            FormModel = new PacienteFormModel
            {
                Nombres = entity.Nombres,
                Apellidos = entity.Apellidos,
                FechaNacimiento = entity.FechaNacimiento,
                DocumentoIdentidad = entity.DocumentoIdentidad,
                Sexo = entity.Sexo,
                Telefono = entity.Telefono,
                Email = entity.Email,
                Direccion = entity.Direccion,
                ContactoEmergenciaNombre = entity.ContactoEmergenciaNombre,
                ContactoEmergenciaTelefono = entity.ContactoEmergenciaTelefono
            };
            IsFormVisible = true;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    protected void CloseForm()
    {
        IsFormVisible = false;
        EditingPacienteId = null;
    }

    protected async Task SaveAsync()
    {
        if (_actor is null)
        {
            return;
        }

        IsSaving = true;
        ErrorMessage = null;

        try
        {
            if (EditingPacienteId.HasValue)
            {
                await PacienteService.ActualizarPacienteAsync(
                    EditingPacienteId.Value,
                    new ActualizarPacienteRequest(
                        Nombres: FormModel.Nombres.Trim(),
                        Apellidos: FormModel.Apellidos.Trim(),
                        FechaNacimiento: FormModel.FechaNacimiento,
                        DocumentoIdentidad: FormModel.DocumentoIdentidad,
                        Sexo: FormModel.Sexo,
                        Telefono: FormModel.Telefono,
                        Email: FormModel.Email,
                        Direccion: FormModel.Direccion,
                        ContactoEmergenciaNombre: FormModel.ContactoEmergenciaNombre,
                        ContactoEmergenciaTelefono: FormModel.ContactoEmergenciaTelefono),
                    _actor);

                ToastService.ShowSuccess(Localizer["Sec_Patients_Title"], Localizer["Sec_Patients_UpdatedSuccess"]);
            }
            else
            {
                TutorInputDto? tutor = null;
                if (IsFormMinor)
                {
                    if (string.IsNullOrWhiteSpace(FormModel.TutorNombres)
                        || string.IsNullOrWhiteSpace(FormModel.TutorApellidos)
                        || string.IsNullOrWhiteSpace(FormModel.TutorDocumento)
                        || string.IsNullOrWhiteSpace(FormModel.TutorTelefono))
                    {
                        ErrorMessage = Localizer["Sec_Patients_TutorRequiredError"];
                        return;
                    }

                    tutor = new TutorInputDto(
                        Nombres: FormModel.TutorNombres.Trim(),
                        Apellidos: FormModel.TutorApellidos.Trim(),
                        DocumentoIdentidad: FormModel.TutorDocumento.Trim(),
                        Telefono: FormModel.TutorTelefono.Trim(),
                        Email: FormModel.TutorEmail,
                        Parentesco: FormModel.TutorParentesco);
                }

                await PacienteService.RegistrarPacienteAsync(
                    new RegistrarPacienteRequest(
                        Nombres: FormModel.Nombres.Trim(),
                        Apellidos: FormModel.Apellidos.Trim(),
                        FechaNacimiento: FormModel.FechaNacimiento,
                        DocumentoIdentidad: FormModel.DocumentoIdentidad,
                        Sexo: FormModel.Sexo,
                        Telefono: FormModel.Telefono,
                        Email: FormModel.Email,
                        Direccion: FormModel.Direccion,
                        ContactoEmergenciaNombre: FormModel.ContactoEmergenciaNombre,
                        ContactoEmergenciaTelefono: FormModel.ContactoEmergenciaTelefono,
                        Tutor: tutor),
                    _actor);

                ToastService.ShowSuccess(Localizer["Sec_Patients_Title"], Localizer["Sec_Patients_CreatedSuccess"]);
            }

            IsFormVisible = false;
            EditingPacienteId = null;
            await SearchAsync();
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

    protected string GetFilterCss(bool? filterValue) =>
        SoloMenoresFilter == filterValue ? "btn-cd-primary btn-sm" : "btn-cd-outline btn-sm";

    private static int CalcularEdad(DateOnly fechaNacimiento)
    {
        DateOnly hoy = DateOnly.FromDateTime(DateTime.Today);
        int edad = hoy.Year - fechaNacimiento.Year;
        if (fechaNacimiento > hoy.AddYears(-edad))
        {
            edad--;
        }

        return edad;
    }
}
