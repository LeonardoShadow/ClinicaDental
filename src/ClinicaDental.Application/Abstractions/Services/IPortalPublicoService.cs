using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Application.Abstractions.Services;

public sealed record PortalResumenDto(
    ConfiguracionClinica? Configuracion,
    IReadOnlyList<ContenidoPortal> Contenidos,
    IReadOnlyList<ServicioOdontologico> Servicios,
    IReadOnlyList<Profesional> Profesionales);

public interface IPortalPublicoService
{
    Task<PortalResumenDto> ObtenerResumenPortalAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServicioOdontologico>> ObtenerServiciosPublicosAsync(
        AreaAtencion? area = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Profesional>> ObtenerProfesionalesPublicosAsync(
        Guid? servicioId = null,
        AreaAtencion? area = null,
        CancellationToken cancellationToken = default);
}
