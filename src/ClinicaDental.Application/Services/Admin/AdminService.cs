using System.Globalization;
using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;

namespace ClinicaDental.Application.Services.Admin;

public sealed class AdminService : IAdminService
{
    private readonly IUnitOfWorkFactory _uowFactory;
    private readonly IAuditService _auditService;

    public AdminService(IUnitOfWorkFactory uowFactory, IAuditService auditService)
    {
        ArgumentNullException.ThrowIfNull(uowFactory);
        ArgumentNullException.ThrowIfNull(auditService);

        _uowFactory = uowFactory;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<CuentaUsuario>> ObtenerUsuariosAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Seguridad.GetCuentasActivasAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Rol>> ObtenerRolesAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Seguridad.GetRolesActivosAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Permiso>> ObtenerPermisosAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Seguridad.GetPermisosActivosAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Permiso>> ObtenerPermisosPorRolAsync(
        short rolId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Seguridad.GetPermisosPorRolAsync(rolId, cancellationToken);
    }

    public async Task<IReadOnlyList<Profesional>> ObtenerProfesionalesAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Admin.GetProfesionalesAdminAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ServicioOdontologico>> ObtenerServiciosAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Admin.GetServiciosAdminAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<HorarioLaboral>> ObtenerHorariosLaboralesAsync(
        Guid? profesionalId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Admin.GetHorariosLaboralesAdminAsync(profesionalId, cancellationToken);
    }

    public async Task<IReadOnlyList<BloqueoAgenda>> ObtenerBloqueosAgendaAsync(
        Guid? profesionalId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Admin.GetBloqueosAgendaAdminAsync(profesionalId, cancellationToken);
    }

    public async Task<BloqueoAgenda> CambiarEstadoBloqueoAgendaAsync(
        Guid bloqueoId,
        bool activo,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var actualizado = await uow.Admin.SetBloqueoEstadoAsync(bloqueoId, activo, actor.UsuarioId, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Update,
                EsquemaOrigen: "operacion",
                Entidad: "bloqueos_agenda",
                RegistroId: actualizado.Id.ToString(),
                Descripcion: activo ? "Bloqueo de agenda reactivado." : "Bloqueo de agenda desactivado."),
            actor.ToAuditContext(),
            cancellationToken);

        return actualizado;
    }

    public async Task<ConfiguracionClinica?> ObtenerConfiguracionClinicaAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Admin.GetConfiguracionClinicaAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ContenidoPortal>> ObtenerContenidosPortalAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Admin.GetContenidosPortalAdminAsync(cancellationToken);
    }

    public async Task AsignarRolAUsuarioAsync(
        Guid usuarioId,
        short rolId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var cuenta = await uow.Seguridad.GetCuentaByIdAsync(usuarioId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Cuenta de usuario no encontrada.");

        var roles = await uow.Seguridad.GetRolesActivosAsync(cancellationToken);
        var rol = roles.FirstOrDefault(r => r.Id == rolId)
            ?? throw new RecursoNoEncontradoException("Rol no encontrado o inactivo.");

        await uow.Seguridad.AssignRolAsync(new UsuarioRol
        {
            UsuarioId = cuenta.Id,
            RolId = rol.Id,
            AsignadoPor = actor.UsuarioId
        }, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Insert,
                EsquemaOrigen: "seguridad",
                Entidad: "usuario_roles",
                RegistroId: $"{cuenta.Id}:{rol.Id}",
                Descripcion: $"Rol {rol.Codigo.ToDbValue()} asignado al usuario {cuenta.Email}."),
            actor.ToAuditContext(),
            cancellationToken);
    }

    public async Task AsignarPermisoARolAsync(
        short rolId,
        short permisoId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var roles = await uow.Seguridad.GetRolesActivosAsync(cancellationToken);
        var rol = roles.FirstOrDefault(r => r.Id == rolId)
            ?? throw new RecursoNoEncontradoException("Rol no encontrado.");

        var permisos = await uow.Seguridad.GetPermisosActivosAsync(cancellationToken);
        var permiso = permisos.FirstOrDefault(p => p.Id == permisoId)
            ?? throw new RecursoNoEncontradoException("Permiso no encontrado.");

        // RN-08: Bloqueo en capa Application (espejo de trg_rol_permisos_sin_clinico_admin en PostgreSQL)
        if (rol.Codigo == RolCodigo.Administrador && permiso.Modulo == ModuloPermiso.Clinico)
        {
            throw new AccesoClinicoDenegadoException(
                "RN-08: El rol ADMINISTRADOR jamás puede recibir permisos del módulo CLINICO.");
        }

        await uow.Seguridad.AddRolPermisoAsync(new RolPermiso
        {
            RolId = rol.Id,
            PermisoId = permiso.Id
        }, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Insert,
                EsquemaOrigen: "seguridad",
                Entidad: "rol_permisos",
                RegistroId: $"{rol.Id}:{permiso.Id}",
                Descripcion: $"Permiso {permiso.Codigo} asignado a rol {rol.Codigo.ToDbValue()}."),
            actor.ToAuditContext(),
            cancellationToken);
    }

    public async Task CambiarEstadoUsuarioAsync(
        Guid usuarioId,
        bool activo,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);

        if (usuarioId == actor.UsuarioId && !activo)
        {
            throw new ReglaNegocioException("No puede desactivar su propia cuenta de administrador.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var cuenta = await uow.Seguridad.GetCuentaByIdAsync(usuarioId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Cuenta de usuario no encontrada.");

        cuenta.Activo = activo;
        cuenta.UpdatedBy = actor.UsuarioId;
        await uow.Seguridad.UpdateCuentaAsync(cuenta, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Update,
                EsquemaOrigen: "seguridad",
                Entidad: "cuentas_usuario",
                RegistroId: cuenta.Id.ToString(),
                Descripcion: activo ? "Cuenta reactivada." : "Cuenta desactivada."),
            actor.ToAuditContext(),
            cancellationToken);
    }

    public async Task<ServicioOdontologico> GuardarServicioAsync(
        GuardarServicioRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidarAdmin(actor);

        if (string.IsNullOrWhiteSpace(request.Codigo) || string.IsNullOrWhiteSpace(request.Nombre))
        {
            throw new ReglaNegocioException("El código y nombre del servicio son obligatorios.");
        }

        if (request.DuracionMinutos <= 0 || request.DuracionMinutos > 480)
        {
            throw new ReglaNegocioException("RN-03: La duración del servicio debe estar entre 1 y 480 minutos.");
        }

        if (request.PrecioReferencial < 0m)
        {
            throw new ReglaNegocioException("RN-10: El precio referencial no puede ser negativo.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var entidad = new ServicioOdontologico
        {
            Id = request.Id ?? Guid.Empty,
            Codigo = request.Codigo.Trim().ToUpperInvariant(),
            Nombre = request.Nombre.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(request.Descripcion) ? null : request.Descripcion.Trim(),
            AreaAtencion = request.AreaAtencion,
            DuracionMinutos = request.DuracionMinutos,
            PrecioReferencial = decimal.Round(request.PrecioReferencial, 2, MidpointRounding.AwayFromZero),
            RequiereConsentimiento = request.RequiereConsentimiento,
            VisiblePortal = request.VisiblePortal,
            Activo = request.Activo,
            CreatedBy = actor.UsuarioId,
            UpdatedBy = actor.UsuarioId
        };

        var guardado = await uow.Admin.UpsertServicioAsync(entidad, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: request.Id.HasValue ? AccionAuditoria.Update : AccionAuditoria.Insert,
                EsquemaOrigen: "operacion",
                Entidad: "servicios_odontologicos",
                RegistroId: guardado.Id.ToString(),
                Descripcion: $"Servicio {guardado.Codigo} ({guardado.Nombre}) guardado."),
            actor.ToAuditContext(),
            cancellationToken);

        return guardado;
    }

    public async Task ConfigurarServicioProfesionalAsync(
        Guid profesionalId,
        Guid servicioId,
        bool habilitado,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        await uow.Admin.UpsertProfesionalServicioAsync(new ProfesionalServicio
        {
            ProfesionalId = profesionalId,
            ServicioId = servicioId,
            Habilitado = habilitado
        }, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Update,
                EsquemaOrigen: "operacion",
                Entidad: "profesional_servicios",
                RegistroId: $"{profesionalId}:{servicioId}",
                Descripcion: habilitado ? "Servicio habilitado para profesional." : "Servicio deshabilitado para profesional."),
            actor.ToAuditContext(),
            cancellationToken);
    }

    public async Task<HorarioLaboral> GuardarHorarioLaboralAsync(
        GuardarHorarioLaboralRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidarAdmin(actor);

        if (request.DiaSemana is < 1 or > 7)
        {
            throw new ReglaNegocioException("El día de la semana ISO debe estar entre 1 (Lunes) y 7 (Domingo).");
        }

        if (request.HoraFin <= request.HoraInicio)
        {
            throw new ReglaNegocioException("RN-02: La hora de fin debe ser posterior a la hora de inicio.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var guardado = await uow.Admin.UpsertHorarioLaboralAsync(new HorarioLaboral
        {
            Id = request.Id ?? Guid.Empty,
            ProfesionalId = request.ProfesionalId,
            DiaSemana = request.DiaSemana,
            HoraInicio = request.HoraInicio,
            HoraFin = request.HoraFin,
            Activo = request.Activo,
            CreatedBy = actor.UsuarioId,
            UpdatedBy = actor.UsuarioId
        }, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: request.Id.HasValue ? AccionAuditoria.Update : AccionAuditoria.Insert,
                EsquemaOrigen: "operacion",
                Entidad: "horarios_laborales",
                RegistroId: guardado.Id.ToString(),
                Descripcion: $"Horario laboral actualizado (día {guardado.DiaSemana}: {guardado.HoraInicio}-{guardado.HoraFin})."),
            actor.ToAuditContext(),
            cancellationToken);

        return guardado;
    }

    public async Task<BloqueoAgenda> RegistrarBloqueoAgendaAsync(
        RegistrarBloqueoAgendaRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidarAdmin(actor);

        if (request.FechaHoraFin <= request.FechaHoraInicio)
        {
            throw new ReglaNegocioException("RN-02: El fin del bloqueo debe ser posterior al inicio.");
        }

        if (string.IsNullOrWhiteSpace(request.Motivo))
        {
            throw new ReglaNegocioException("Debe especificar el motivo del bloqueo de agenda.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var creado = await uow.Admin.AddBloqueoAgendaAsync(new BloqueoAgenda
        {
            ProfesionalId = request.ProfesionalId,
            TipoBloqueo = request.Tipo,
            FechaHoraInicio = request.FechaHoraInicio.ToUniversalTime(),
            FechaHoraFin = request.FechaHoraFin.ToUniversalTime(),
            Motivo = request.Motivo.Trim(),
            Activo = true,
            CreatedBy = actor.UsuarioId,
            UpdatedBy = actor.UsuarioId
        }, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Insert,
                EsquemaOrigen: "operacion",
                Entidad: "bloqueos_agenda",
                RegistroId: creado.Id.ToString(),
                Descripcion: $"Bloqueo de agenda registrado ({creado.TipoBloqueo.ToDbValue()})."),
            actor.ToAuditContext(),
            cancellationToken);

        return creado;
    }

    public async Task<ConfiguracionClinica> ActualizarConfiguracionClinicaAsync(
        ConfiguracionClinica configuracion,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuracion);
        ValidarAdmin(actor);

        if (configuracion.PoliticaCancelacionHoras < 0)
        {
            throw new ReglaNegocioException("Las horas de política de cancelación no pueden ser negativas.");
        }

        configuracion.UpdatedBy = actor.UsuarioId;
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var actualizada = await uow.Admin.UpdateConfiguracionClinicaAsync(configuracion, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Update,
                EsquemaOrigen: "operacion",
                Entidad: "configuracion_clinica",
                RegistroId: actualizada.Id.ToString(CultureInfo.InvariantCulture),
                Descripcion: "Configuración institucional de la clínica actualizada."),
            actor.ToAuditContext(),
            cancellationToken);

        return actualizada;
    }

    public async Task<ContenidoPortal> GuardarContenidoPortalAsync(
        ContenidoPortal contenido,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contenido);
        ValidarAdmin(actor);

        if (string.IsNullOrWhiteSpace(contenido.Clave) || string.IsNullOrWhiteSpace(contenido.Titulo))
        {
            throw new ReglaNegocioException("La clave y el título del bloque de portal son obligatorios.");
        }

        var esActualizacion = contenido.Id != Guid.Empty;
        contenido.UpdatedBy = actor.UsuarioId;

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var guardado = await uow.Admin.UpsertContenidoPortalAsync(contenido, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: esActualizacion ? AccionAuditoria.Update : AccionAuditoria.Insert,
                EsquemaOrigen: "operacion",
                Entidad: "contenido_portal",
                RegistroId: guardado.Id.ToString(),
                Descripcion: $"Contenido de portal '{guardado.Clave}' actualizado."),
            actor.ToAuditContext(),
            cancellationToken);

        return guardado;
    }

    public async Task<IReadOnlyList<BitacoraAuditoria>> ObtenerBitacoraAuditoriaAsync(
        int limite,
        string? esquemaOrigen,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ValidarAdmin(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Seguridad.GetAuditoriaRecienteAsync(limite, esquemaOrigen, cancellationToken);
    }

    private static void ValidarAdmin(ActorContexto actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!actor.EsAdministrador)
        {
            throw new DomainException(
                "ACCESO_DENEGADO",
                "RBAC: Esta operación está restringida exclusivamente al rol activo ADMINISTRADOR.");
        }
    }
}
