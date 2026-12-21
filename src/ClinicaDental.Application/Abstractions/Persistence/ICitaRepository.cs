using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.ReadModels;

namespace ClinicaDental.Application.Abstractions.Persistence;

public interface ICitaRepository
{
    Task<Cita?> GetByIdAsync(Guid citaId, CancellationToken cancellationToken = default);
    Task<Cita?> GetByCodigoReservaAsync(string codigoReserva, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Cita>> GetAgendaPorRangoAsync(
        DateTimeOffset desde,
        DateTimeOffset hasta,
        Guid? profesionalId = null,
        EstadoCita? estado = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Cita>> GetCitasPorPacienteAsync(
        Guid pacienteId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HorarioDisponibleRow>> GetHorariosDisponiblesAsync(
        Guid profesionalId,
        Guid servicioId,
        DateOnly fecha,
        int? pasoMinutos = null,
        CancellationToken cancellationToken = default);
    Task<ConfiguracionClinica?> GetConfiguracionClinicaAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ContenidoPortal>> GetContenidosPortalActivosAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Profesional>> GetProfesionalesActivosAsync(
        bool soloVisiblesPortal = false,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ServicioOdontologico>> GetServiciosActivosAsync(
        AreaAtencion? area = null,
        bool soloVisiblesPortal = false,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HorarioLaboral>> GetHorariosLaboralesAsync(
        Guid profesionalId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BloqueoAgenda>> GetBloqueosAgendaAsync(
        DateTimeOffset desde,
        DateTimeOffset hasta,
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default);
    Task<Cita> AddCitaAsync(Cita cita, CancellationToken cancellationToken = default);
    Task<Cita> UpdateCitaAsync(Cita cita, CancellationToken cancellationToken = default);
}
