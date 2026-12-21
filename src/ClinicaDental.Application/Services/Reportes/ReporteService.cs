using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;

namespace ClinicaDental.Application.Services.Reportes;

public sealed class ReporteService : IReporteService
{
    private readonly IUnitOfWorkFactory _uowFactory;
    private readonly IAuditService _auditService;

    public ReporteService(IUnitOfWorkFactory uowFactory, IAuditService auditService)
    {
        ArgumentNullException.ThrowIfNull(uowFactory);
        ArgumentNullException.ThrowIfNull(auditService);

        _uowFactory = uowFactory;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<DashboardResumenMensualRow>> ObtenerDashboardMensualAsync(
        DateOnly? periodoMes,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdminOSecretaria(actor, soloAdmin: true);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Reportes.GetDashboardResumenMensualAsync(periodoMes, cancellationToken);
    }

    public async Task<IReadOnlyList<Reporte01CitasFechaOdontologoRow>> ObtenerReporte01Async(
        DateOnly? desde,
        DateOnly? hasta,
        Guid? profesionalId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarPersonalInterno(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var filtroProf = await ResolverFiltroProfesionalAsync(uow, profesionalId, actor, cancellationToken);
        return await uow.Reportes.GetReporte01CitasFechaOdontologoAsync(desde, hasta, filtroProf, cancellationToken);
    }

    public async Task<IReadOnlyList<Reporte02PacientesProfesionalRow>> ObtenerReporte02Async(
        Guid? profesionalId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarPersonalInterno(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var filtroProf = await ResolverFiltroProfesionalAsync(uow, profesionalId, actor, cancellationToken);
        return await uow.Reportes.GetReporte02PacientesProfesionalAsync(filtroProf, cancellationToken);
    }

    public async Task<IReadOnlyList<Reporte03ServiciosSolicitadosRow>> ObtenerReporte03Async(
        AreaAtencion? area,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdminOSecretaria(actor, soloAdmin: false);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Reportes.GetReporte03ServiciosSolicitadosAsync(area, cancellationToken);
    }

    public async Task<IReadOnlyList<Reporte04IngresosPeriodoRow>> ObtenerReporte04IngresosAsync(
        DateOnly? desde,
        DateOnly? hasta,
        MetodoPago? metodoPago,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        // Caso 13: Ingresos financieros restringido a ADMINISTRADOR (o SECRETARIA con permisos de caja)
        ValidarAdminOSecretaria(actor, soloAdmin: false);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Reportes.GetReporte04IngresosPeriodoAsync(desde, hasta, metodoPago, cancellationToken);
    }

    public async Task<IReadOnlyList<Reporte05SaldosPendientesRow>> ObtenerReporte05SaldosAsync(
        Guid? pacienteId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdminOSecretaria(actor, soloAdmin: false);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Reportes.GetReporte05SaldosPendientesAsync(pacienteId, cancellationToken);
    }

    public async Task<IReadOnlyList<Reporte06CancelacionesInasistenciasRow>> ObtenerReporte06Async(
        DateOnly? desde,
        DateOnly? hasta,
        Guid? profesionalId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarPersonalInterno(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var filtroProf = await ResolverFiltroProfesionalAsync(uow, profesionalId, actor, cancellationToken);
        return await uow.Reportes.GetReporte06CancelacionesInasistenciasAsync(desde, hasta, filtroProf, cancellationToken);
    }

    public async Task<IReadOnlyList<Reporte07PacientesInfantilesRow>> ObtenerReporte07InfantilesAsync(
        DateOnly? desde,
        DateOnly? hasta,
        Guid? profesionalId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarPersonalInterno(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var filtroProf = await ResolverFiltroProfesionalAsync(uow, profesionalId, actor, cancellationToken);
        return await uow.Reportes.GetReporte07PacientesInfantilesAsync(desde, hasta, filtroProf, cancellationToken);
    }

    public async Task<IReadOnlyList<Reporte08CitasCanalRow>> ObtenerReporte08CanalAsync(
        DateOnly? periodoMes,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdminOSecretaria(actor, soloAdmin: false);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Reportes.GetReporte08CitasCanalAsync(periodoMes, cancellationToken);
    }

    public async Task<IReadOnlyList<Reporte09HistorialAtencionRow>> ObtenerReporte09HistorialClinicoAsync(
        Guid pacienteId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // RN-08: Reporte 9 vive en esquema clinico — prohibido para ADMINISTRADOR, SECRETARIA y PACIENTE
        if (!actor.EsOdontologo)
        {
            throw new AccesoClinicoDenegadoException(
                "RN-08: El Reporte 9 (historial clínico) solo puede ser consultado con el rol activo ODONTOLOGO.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var profesionales = await uow.Citas.GetProfesionalesActivosAsync(soloVisiblesPortal: false, cancellationToken);
        var profesional = profesionales.FirstOrDefault(p => p.Empleado?.UsuarioId == actor.UsuarioId)
            ?? throw new AccesoClinicoDenegadoException("RN-08: No se encontró un perfil profesional activo.");

        var tieneAcceso = await uow.Clinico.ProfesionalTieneAccesoAsync(profesional.Id, pacienteId, cancellationToken);
        if (!tieneAcceso)
        {
            throw new AccesoClinicoDenegadoException(
                "RN-08: No tiene autorización clínica vigente para consultar el historial de este paciente.");
        }

        var filas = await uow.Reportes.GetReporte09HistorialAtencionesPacienteAsync(pacienteId, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.AccesoClinico,
                EsquemaOrigen: "clinico",
                Entidad: "vw_reporte_09_historial_atenciones_paciente",
                RegistroId: pacienteId.ToString(),
                Descripcion: "Consulta autorizada de Reporte 9 (historial de atenciones)."),
            actor.ToAuditContext(),
            cancellationToken);

        return filas;
    }

    public async Task<IReadOnlyList<Reporte10OcupacionAgendaRow>> ObtenerReporte10OcupacionAsync(
        DateOnly desde,
        DateOnly hasta,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdminOSecretaria(actor, soloAdmin: false);
        if (hasta < desde)
        {
            throw new ReglaNegocioException("La fecha fin del reporte de ocupación no puede ser menor a la fecha inicio.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Reportes.GetReporte10OcupacionAgendaAsync(desde, hasta, cancellationToken);
    }

    private static void ValidarPersonalInterno(ActorContexto actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.EsPaciente || (!actor.EsAdministrador && !actor.EsSecretaria && !actor.EsOdontologo))
        {
            throw new DomainException("ACCESO_DENEGADO", "RBAC: Los pacientes no tienen acceso a reportes internos.");
        }
    }

    private static void ValidarAdminOSecretaria(ActorContexto actor, bool soloAdmin)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (soloAdmin)
        {
            if (!actor.EsAdministrador)
            {
                throw new DomainException("ACCESO_DENEGADO", "RBAC: Esta vista ejecutiva es exclusiva de ADMINISTRADOR.");
            }
            return;
        }

        if (!actor.EsAdministrador && !actor.EsSecretaria)
        {
            throw new DomainException("ACCESO_DENEGADO", "RBAC: Reporte restringido a ADMINISTRADOR o SECRETARIA.");
        }
    }

    private static async Task<Guid?> ResolverFiltroProfesionalAsync(
        IUnitOfWork uow,
        Guid? profesionalIdSolicitado,
        ActorContexto actor,
        CancellationToken ct)
    {
        if (!actor.EsOdontologo)
        {
            return profesionalIdSolicitado;
        }

        var profesionales = await uow.Citas.GetProfesionalesActivosAsync(soloVisiblesPortal: false, ct);
        var propio = profesionales.FirstOrDefault(p => p.Empleado?.UsuarioId == actor.UsuarioId)
            ?? throw new DomainException("ACCESO_DENEGADO", "No se encontró un perfil profesional activo.");

        return propio.Id;
    }
}
