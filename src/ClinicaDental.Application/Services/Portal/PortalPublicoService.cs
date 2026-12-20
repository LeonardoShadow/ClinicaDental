using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Application.Services.Portal;

public sealed class PortalPublicoService : IPortalPublicoService
{
    private readonly IUnitOfWorkFactory _uowFactory;

    public PortalPublicoService(IUnitOfWorkFactory uowFactory)
    {
        ArgumentNullException.ThrowIfNull(uowFactory);
        _uowFactory = uowFactory;
    }

    public async Task<PortalResumenDto> ObtenerResumenPortalAsync(CancellationToken cancellationToken = default)
    {
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);

        var config = await uow.Citas.GetConfiguracionClinicaAsync(cancellationToken);
        var contenidos = await uow.Citas.GetContenidosPortalActivosAsync(cancellationToken);
        var servicios = await uow.Citas.GetServiciosActivosAsync(area: null, soloVisiblesPortal: true, cancellationToken);
        var profesionales = await uow.Citas.GetProfesionalesActivosAsync(soloVisiblesPortal: true, cancellationToken);

        return new PortalResumenDto(config, contenidos, servicios, profesionales);
    }

    public async Task<IReadOnlyList<ServicioOdontologico>> ObtenerServiciosPublicosAsync(
        AreaAtencion? area = null,
        CancellationToken cancellationToken = default)
    {
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Citas.GetServiciosActivosAsync(area, soloVisiblesPortal: true, cancellationToken);
    }

    public async Task<IReadOnlyList<Profesional>> ObtenerProfesionalesPublicosAsync(
        Guid? servicioId = null,
        AreaAtencion? area = null,
        CancellationToken cancellationToken = default)
    {
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var profesionales = await uow.Citas.GetProfesionalesActivosAsync(soloVisiblesPortal: true, cancellationToken);

        var requierePediatria = area == AreaAtencion.Infantil;

        if (servicioId.HasValue)
        {
            var servicios = await uow.Citas.GetServiciosActivosAsync(area: null, soloVisiblesPortal: false, cancellationToken);
            var servicio = servicios.FirstOrDefault(s => s.Id == servicioId.Value);
            if (servicio is null)
            {
                return [];
            }

            if (servicio.AreaAtencion == AreaAtencion.Infantil)
            {
                requierePediatria = true;
            }

            // RN-04: filtrar solo profesionales habilitados para el servicio
            profesionales = profesionales
                .Where(p => p.ProfesionalServicios.Any(ps => ps.ServicioId == servicioId.Value && ps.Habilitado))
                .ToList();
        }

        if (requierePediatria)
        {
            // RN-05: servicios/área infantil solo profesionales con especialidad pediátrica activa
            profesionales = profesionales
                .Where(EsOdontopediatra)
                .ToList();
        }

        return profesionales;
    }

    internal static bool EsOdontopediatra(Profesional profesional) =>
        (profesional.EspecialidadPrincipal is { EsPediatrica: true, Activo: true }) ||
        profesional.EspecialidadesSecundarias.Any(es => es.Activo && es.Especialidad is { EsPediatrica: true, Activo: true });
}
