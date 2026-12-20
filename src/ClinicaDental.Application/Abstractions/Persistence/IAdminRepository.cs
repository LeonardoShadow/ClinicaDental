using ClinicaDental.Domain.Entities.Operacion;

namespace ClinicaDental.Application.Abstractions.Persistence;

public interface IAdminRepository
{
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
