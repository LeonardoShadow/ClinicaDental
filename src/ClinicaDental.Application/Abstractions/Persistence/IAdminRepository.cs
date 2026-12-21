using ClinicaDental.Domain.Entities.Operacion;

namespace ClinicaDental.Application.Abstractions.Persistence;

public interface IAdminRepository
{
    Task<IReadOnlyList<Profesional>> GetProfesionalesAdminAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServicioOdontologico>> GetServiciosAdminAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HorarioLaboral>> GetHorariosLaboralesAdminAsync(
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BloqueoAgenda>> GetBloqueosAgendaAdminAsync(
        Guid? profesionalId = null,
        CancellationToken cancellationToken = default);

    Task<BloqueoAgenda> SetBloqueoEstadoAsync(
        Guid bloqueoId,
        bool activo,
        Guid? updatedBy,
        CancellationToken cancellationToken = default);

    Task<ConfiguracionClinica?> GetConfiguracionClinicaAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ContenidoPortal>> GetContenidosPortalAdminAsync(
        CancellationToken cancellationToken = default);

    Task<ServicioOdontologico> UpsertServicioAsync(
        ServicioOdontologico servicio,
        CancellationToken cancellationToken = default);

    Task<HorarioLaboral> UpsertHorarioLaboralAsync(
        HorarioLaboral horario,
        CancellationToken cancellationToken = default);

    Task<BloqueoAgenda> AddBloqueoAgendaAsync(
        BloqueoAgenda bloqueo,
        CancellationToken cancellationToken = default);

    Task<ConfiguracionClinica> UpdateConfiguracionClinicaAsync(
        ConfiguracionClinica configuracion,
        CancellationToken cancellationToken = default);

    Task<ContenidoPortal> UpsertContenidoPortalAsync(
        ContenidoPortal contenido,
        CancellationToken cancellationToken = default);

    Task UpsertProfesionalServicioAsync(
        ProfesionalServicio profesionalServicio,
        CancellationToken cancellationToken = default);
}
