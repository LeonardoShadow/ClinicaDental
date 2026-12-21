using ClinicaDental.Domain.Entities.Operacion;

namespace ClinicaDental.Application.Abstractions.Persistence;

public interface IPacienteRepository
{
    Task<Paciente?> GetByIdAsync(Guid pacienteId, CancellationToken cancellationToken = default);
    Task<Paciente?> GetByUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Paciente>> SearchAsync(
        string? termino = null,
        bool? soloMenores = null,
        int limite = 50,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Paciente>> GetDependientesPorTutorUsuarioIdAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default);
    Task<Tutor?> GetTutorByUsuarioIdAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task<Tutor?> GetTutorByDocumentoAsync(string documentoIdentidad, CancellationToken cancellationToken = default);
    Task<Paciente> AddPacienteAsync(Paciente paciente, CancellationToken cancellationToken = default);
    Task UpdatePacienteAsync(Paciente paciente, CancellationToken cancellationToken = default);
    Task<Tutor> AddTutorAsync(Tutor tutor, CancellationToken cancellationToken = default);
    Task AddPacienteTutorAsync(PacienteTutor vinculo, CancellationToken cancellationToken = default);
}
