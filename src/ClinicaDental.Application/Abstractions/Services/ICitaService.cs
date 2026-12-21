using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.ReadModels;

namespace ClinicaDental.Application.Abstractions.Services;

public sealed record CrearCitaRequest(
    Guid PacienteId,
    Guid ProfesionalId,
    Guid ServicioId,
    DateTimeOffset FechaHoraInicio,
    CanalReserva CanalReserva = CanalReserva.Web,
    Guid? TutorId = null,
    string? MotivoConsultaInicial = null,
    string? ObservacionesRecepcion = null,
    bool ConfirmarInmediatamente = false);

public sealed record ReprogramarCitaRequest(
    DateTimeOffset NuevaFechaHoraInicio,
    Guid? NuevoProfesionalId = null,
    string? Motivo = null);

public interface ICitaService
{
    Task<IReadOnlyList<HorarioDisponibleRow>> ObtenerHorariosDisponiblesAsync(
        Guid profesionalId,
        Guid servicioId,
        DateOnly fecha,
        int? pasoMinutos = null,
        CancellationToken cancellationToken = default);

    Task<Cita> ObtenerPorIdAsync(
        Guid citaId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Cita>> ObtenerAgendaAsync(
        DateTimeOffset desde,
        DateTimeOffset hasta,
        Guid? profesionalId,
        EstadoCita? estado,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Cita>> ObtenerCitasPacienteAsync(
        Guid pacienteId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<Cita> CrearCitaAsync(
        CrearCitaRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<Cita> CambiarEstadoCitaAsync(
        Guid citaId,
        EstadoCita nuevoEstado,
        string? observacion,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<Cita> ReprogramarCitaAsync(
        Guid citaId,
        ReprogramarCitaRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);
}
