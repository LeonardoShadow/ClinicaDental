using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Application.Abstractions.Services;

public sealed record TutorInputDto(
    string Nombres,
    string Apellidos,
    string DocumentoIdentidad,
    string Telefono,
    string? Email = null,
    string? Direccion = null,
    ParentescoTutor Parentesco = ParentescoTutor.Padre);

public sealed record RegistrarPacienteRequest(
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string? DocumentoIdentidad = null,
    SexoPaciente? Sexo = null,
    string? Telefono = null,
    string? Email = null,
    string? Direccion = null,
    string? ContactoEmergenciaNombre = null,
    string? ContactoEmergenciaTelefono = null,
    Guid? UsuarioId = null,
    TutorInputDto? Tutor = null);

public sealed record RegistrarDependienteRequest(
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    ParentescoTutor Parentesco,
    string? DocumentoIdentidad = null,
    SexoPaciente? Sexo = null,
    TutorInputDto? DatosTutorSiNoExiste = null);

public sealed record ActualizarPacienteRequest(
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string? DocumentoIdentidad = null,
    SexoPaciente? Sexo = null,
    string? Telefono = null,
    string? Email = null,
    string? Direccion = null,
    string? ContactoEmergenciaNombre = null,
    string? ContactoEmergenciaTelefono = null);

public interface IPacienteService
{
    Task<Paciente?> ObtenerPerfilPropioAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Paciente>> ObtenerDependientesAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    Task<Paciente> ObtenerPacienteAutorizadoAsync(
        Guid pacienteId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Paciente>> BuscarPacientesAsync(
        string? termino,
        bool? soloMenores,
        int limite,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<Paciente> RegistrarPacienteAsync(
        RegistrarPacienteRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<Paciente> RegistrarDependienteMenorAsync(
        RegistrarDependienteRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<Paciente> ActualizarPacienteAsync(
        Guid pacienteId,
        ActualizarPacienteRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);
}
