using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Application.Abstractions.Services;

public sealed record GuardarServicioRequest(
    Guid? Id,
    string Codigo,
    string Nombre,
    AreaAtencion AreaAtencion,
    int DuracionMinutos,
    decimal PrecioReferencial,
    string? Descripcion = null,
    bool RequiereConsentimiento = false,
    bool VisiblePortal = true,
    bool Activo = true);

public sealed record GuardarHorarioLaboralRequest(
    Guid? Id,
    Guid ProfesionalId,
    short DiaSemana,
    TimeOnly HoraInicio,
    TimeOnly HoraFin,
    bool Activo = true);

public sealed record RegistrarBloqueoAgendaRequest(
    Guid? ProfesionalId,
    TipoBloqueo Tipo,
    DateTimeOffset FechaHoraInicio,
    DateTimeOffset FechaHoraFin,
    string Motivo);

public interface IAdminService
{
    Task<IReadOnlyList<CuentaUsuario>> ObtenerUsuariosAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Rol>> ObtenerRolesAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Permiso>> ObtenerPermisosAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Permiso>> ObtenerPermisosPorRolAsync(
        short rolId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Profesional>> ObtenerProfesionalesAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ServicioOdontologico>> ObtenerServiciosAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HorarioLaboral>> ObtenerHorariosLaboralesAsync(
        Guid? profesionalId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BloqueoAgenda>> ObtenerBloqueosAgendaAsync(
        Guid? profesionalId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<BloqueoAgenda> CambiarEstadoBloqueoAgendaAsync(
        Guid bloqueoId,
        bool activo,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<ConfiguracionClinica?> ObtenerConfiguracionClinicaAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ContenidoPortal>> ObtenerContenidosPortalAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task AsignarRolAUsuarioAsync(
        Guid usuarioId,
        short rolId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task AsignarPermisoARolAsync(
        short rolId,
        short permisoId,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task CambiarEstadoUsuarioAsync(
        Guid usuarioId,
        bool activo,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<ServicioOdontologico> GuardarServicioAsync(
        GuardarServicioRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task ConfigurarServicioProfesionalAsync(
        Guid profesionalId,
        Guid servicioId,
        bool habilitado,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<HorarioLaboral> GuardarHorarioLaboralAsync(
        GuardarHorarioLaboralRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<BloqueoAgenda> RegistrarBloqueoAgendaAsync(
        RegistrarBloqueoAgendaRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<ConfiguracionClinica> ActualizarConfiguracionClinicaAsync(
        ConfiguracionClinica configuracion,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<ContenidoPortal> GuardarContenidoPortalAsync(
        ContenidoPortal contenido,
        ActorContexto actor,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BitacoraAuditoria>> ObtenerBitacoraAuditoriaAsync(
        int limite,
        string? esquemaOrigen,
        ActorContexto actor,
        CancellationToken cancellationToken = default);
}
