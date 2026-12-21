using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Application.Patterns.State;
using ClinicaDental.Application.Patterns.Strategy;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;

namespace ClinicaDental.Application.Services.Citas;

public sealed class CitaService : ICitaService
{
    private readonly IUnitOfWorkFactory _uowFactory;
    private readonly ICitaStateMachine _stateMachine;
    private readonly ISlotAvailabilityStrategyResolver _slotStrategyResolver;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    public CitaService(
        IUnitOfWorkFactory uowFactory,
        ICitaStateMachine stateMachine,
        ISlotAvailabilityStrategyResolver slotStrategyResolver,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(uowFactory);
        ArgumentNullException.ThrowIfNull(stateMachine);
        ArgumentNullException.ThrowIfNull(slotStrategyResolver);
        ArgumentNullException.ThrowIfNull(auditService);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _uowFactory = uowFactory;
        _stateMachine = stateMachine;
        _slotStrategyResolver = slotStrategyResolver;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<HorarioDisponibleRow>> ObtenerHorariosDisponiblesAsync(
        Guid profesionalId,
        Guid servicioId,
        DateOnly fecha,
        int? pasoMinutos = null,
        CancellationToken cancellationToken = default)
    {
        await using var uow = await _uowFactory.CreateAsync(cancellationToken);

        var profesionales = await uow.Citas.GetProfesionalesActivosAsync(soloVisiblesPortal: false, cancellationToken);
        var profesional = profesionales.FirstOrDefault(p => p.Id == profesionalId)
            ?? throw new RecursoNoEncontradoException("Profesional no encontrado o inactivo.");

        var servicios = await uow.Citas.GetServiciosActivosAsync(area: null, soloVisiblesPortal: false, cancellationToken);
        var servicio = servicios.FirstOrDefault(s => s.Id == servicioId)
            ?? throw new RecursoNoEncontradoException("Servicio odontológico no encontrado o inactivo.");

        var strategy = _slotStrategyResolver.Resolver(servicio);
        var queryContext = new SlotQueryContext(profesional, servicio, fecha, pasoMinutos);
        strategy.ValidarElegibilidad(queryContext);

        var config = await uow.Citas.GetConfiguracionClinicaAsync(cancellationToken);
        var pasoEfectivo = strategy.ResolverPasoMinutos(queryContext, config?.IntervaloSlotMinutos ?? 15);

        var slotsBase = await uow.Citas.GetHorariosDisponiblesAsync(
            profesionalId,
            servicioId,
            fecha,
            pasoEfectivo,
            cancellationToken);

        return strategy.FiltrarSlots(slotsBase, queryContext, _timeProvider.GetUtcNow());
    }

    public async Task<Cita> ObtenerPorIdAsync(
        Guid citaId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var cita = await uow.Citas.GetByIdAsync(citaId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Cita no encontrada.");

        if (actor.EsPaciente)
        {
            await ValidarPropiedadPacienteAsync(uow, cita.PacienteId, actor.UsuarioId, cancellationToken);
        }
        else if (!actor.EsSecretaria && !actor.EsAdministrador && !actor.EsOdontologo)
        {
            throw new DomainException("ACCESO_DENEGADO", "Rol activo no autorizado para consultar citas.");
        }

        return cita;
    }

    public async Task<IReadOnlyList<Cita>> ObtenerAgendaAsync(
        DateTimeOffset desde,
        DateTimeOffset hasta,
        Guid? profesionalId,
        EstadoCita? estado,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (hasta <= desde)
        {
            throw new ReglaNegocioException("El rango de fechas de agenda es inválido.");
        }

        if (!actor.EsSecretaria && !actor.EsAdministrador && !actor.EsOdontologo)
        {
            throw new DomainException("ACCESO_DENEGADO", "Solo personal interno autorizado puede consultar la agenda.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);

        var filtroProfesionalId = profesionalId;
        if (actor.EsOdontologo)
        {
            var profesionales = await uow.Citas.GetProfesionalesActivosAsync(soloVisiblesPortal: false, cancellationToken);
            var propio = profesionales.FirstOrDefault(p => p.Empleado?.UsuarioId == actor.UsuarioId)
                ?? throw new DomainException("ACCESO_DENEGADO", "No existe un perfil profesional activo para el usuario autenticado.");

            filtroProfesionalId = propio.Id;
        }

        return await uow.Citas.GetAgendaPorRangoAsync(desde, hasta, filtroProfesionalId, estado, cancellationToken);
    }

    public async Task<IReadOnlyList<Cita>> ObtenerCitasPacienteAsync(
        Guid pacienteId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        if (actor.EsPaciente)
        {
            await ValidarPropiedadPacienteAsync(uow, pacienteId, actor.UsuarioId, cancellationToken);
        }
        else if (!actor.EsSecretaria && !actor.EsAdministrador && !actor.EsOdontologo)
        {
            throw new DomainException("ACCESO_DENEGADO", "Rol activo no autorizado.");
        }

        return await uow.Citas.GetCitasPorPacienteAsync(pacienteId, cancellationToken);
    }

    public async Task<Cita> CrearCitaAsync(
        CrearCitaRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(actor);

        if (!actor.EsPaciente && !actor.EsSecretaria && !actor.EsAdministrador)
        {
            throw new DomainException("ACCESO_DENEGADO", "El rol activo no está autorizado para crear citas.");
        }

        var ahora = _timeProvider.GetUtcNow();
        if (request.FechaHoraInicio <= ahora)
        {
            throw new ReglaNegocioException("RN-14: No se puede reservar una cita en una fecha u hora pasada.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);

        var paciente = await uow.Pacientes.GetByIdAsync(request.PacienteId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Paciente no encontrado.");

        if (!paciente.Activo)
        {
            throw new ReglaNegocioException("El paciente seleccionado no está activo.");
        }

        if (actor.EsPaciente)
        {
            await ValidarPropiedadPacienteAsync(uow, paciente.Id, actor.UsuarioId, cancellationToken);
        }

        var profesionales = await uow.Citas.GetProfesionalesActivosAsync(soloVisiblesPortal: false, cancellationToken);
        var profesional = profesionales.FirstOrDefault(p => p.Id == request.ProfesionalId)
            ?? throw new RecursoNoEncontradoException("Profesional no encontrado o inactivo.");

        var servicios = await uow.Citas.GetServiciosActivosAsync(area: null, soloVisiblesPortal: false, cancellationToken);
        var servicio = servicios.FirstOrDefault(s => s.Id == request.ServicioId)
            ?? throw new RecursoNoEncontradoException("Servicio odontológico no encontrado o inactivo.");

        // Validar RN-04 y RN-05 mediante Strategy
        var strategy = _slotStrategyResolver.Resolver(servicio);
        strategy.ValidarElegibilidad(new SlotQueryContext(
            profesional,
            servicio,
            DateOnly.FromDateTime(request.FechaHoraInicio.UtcDateTime)));

        // Validar RN-06 si el paciente es menor
        Guid? tutorId = request.TutorId;
        if (paciente.EsMenor)
        {
            tutorId = ResolverTutorAutorizadoParaMenor(paciente, request.TutorId, actor);
        }

        // RN-03: duración y fin calculados desde el servicio
        var fechaHoraInicioUtc = request.FechaHoraInicio.ToUniversalTime();
        var fechaHoraFinUtc = fechaHoraInicioUtc.AddMinutes(servicio.DuracionMinutos);

        var canal = actor.EsPaciente ? CanalReserva.Web : request.CanalReserva;
        var confirmarDirecto = !actor.EsPaciente && request.ConfirmarInmediatamente;

        var cita = new Cita
        {
            PacienteId = paciente.Id,
            TutorId = tutorId,
            ProfesionalId = profesional.Id,
            ServicioId = servicio.Id,
            FechaHoraInicio = fechaHoraInicioUtc,
            FechaHoraFin = fechaHoraFinUtc,
            DuracionMinutos = servicio.DuracionMinutos,
            PrecioAcordado = servicio.PrecioReferencial,
            CanalReserva = canal,
            Estado = confirmarDirecto ? EstadoCita.Confirmada : EstadoCita.Pendiente,
            EsAtencionInfantil = servicio.AreaAtencion == AreaAtencion.Infantil || paciente.EsMenor,
            MotivoConsultaInicial = NormalizarOpcional(request.MotivoConsultaInicial),
            ObservacionesRecepcion = NormalizarOpcional(request.ObservacionesRecepcion),
            ConfirmadaPor = confirmarDirecto ? actor.UsuarioId : null,
            ConfirmadaEn = confirmarDirecto ? ahora : null,
            CreatedBy = actor.UsuarioId,
            UpdatedBy = actor.UsuarioId
        };

        var creada = await uow.Citas.AddCitaAsync(cita, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Insert,
                EsquemaOrigen: "operacion",
                Entidad: "citas",
                RegistroId: creada.Id.ToString(),
                Descripcion: $"Reserva creada ({creada.CanalReserva.ToDbValue()} / {creada.Estado.ToDbValue()})."),
            actor.ToAuditContext(),
            cancellationToken);

        return creada;
    }

    public async Task<Cita> CambiarEstadoCitaAsync(
        Guid citaId,
        EstadoCita nuevoEstado,
        string? observacion,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var cita = await uow.Citas.GetByIdAsync(citaId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Cita no encontrada.");

        var ahora = _timeProvider.GetUtcNow();

        await ValidarPermisoCambioEstadoAsync(uow, cita, nuevoEstado, actor, ahora, cancellationToken);

        var estadoAnterior = cita.Estado;
        _stateMachine.Transicionar(
            cita,
            nuevoEstado,
            new CitaTransicionContexto(actor.UsuarioId, ahora, EsReprogramacion: false, Observacion: observacion));

        var actualizada = await uow.Citas.UpdateCitaAsync(cita, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.CambioEstado,
                EsquemaOrigen: "operacion",
                Entidad: "citas",
                RegistroId: actualizada.Id.ToString(),
                Descripcion: $"Cambio de estado {estadoAnterior.ToDbValue()} -> {actualizada.Estado.ToDbValue()}."),
            actor.ToAuditContext(),
            cancellationToken);

        return actualizada;
    }

    public async Task<Cita> ReprogramarCitaAsync(
        Guid citaId,
        ReprogramarCitaRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(actor);

        var ahora = _timeProvider.GetUtcNow();
        if (request.NuevaFechaHoraInicio <= ahora)
        {
            throw new ReglaNegocioException("RN-14: La nueva fecha y hora de la cita debe ser futura.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var cita = await uow.Citas.GetByIdAsync(citaId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Cita no encontrada.");

        if (cita.Estado is not (EstadoCita.Pendiente or EstadoCita.Confirmada))
        {
            throw new TransicionCitaInvalidaException(
                $"Solo se pueden reprogramar citas en estado PENDIENTE o CONFIRMADA (actual: {cita.Estado.ToDbValue()}).");
        }

        if (actor.EsPaciente)
        {
            await ValidarPropiedadPacienteAsync(uow, cita.PacienteId, actor.UsuarioId, cancellationToken);
            var config = await uow.Citas.GetConfiguracionClinicaAsync(cancellationToken);
            var horasMinimas = config?.PoliticaCancelacionHoras ?? 12;
            if (cita.FechaHoraInicio - ahora < TimeSpan.FromHours(horasMinimas))
            {
                throw new ReglaNegocioException(
                    $"Solo puede reprogramar con al menos {horasMinimas} horas de anticipación.");
            }
        }
        else if (!actor.EsSecretaria && !actor.EsAdministrador)
        {
            throw new DomainException("ACCESO_DENEGADO", "Rol activo no autorizado para reprogramar citas.");
        }

        var nuevoProfesionalId = request.NuevoProfesionalId ?? cita.ProfesionalId;
        var profesionales = await uow.Citas.GetProfesionalesActivosAsync(soloVisiblesPortal: false, cancellationToken);
        var profesional = profesionales.FirstOrDefault(p => p.Id == nuevoProfesionalId)
            ?? throw new RecursoNoEncontradoException("Profesional no encontrado o inactivo.");

        var servicios = await uow.Citas.GetServiciosActivosAsync(area: null, soloVisiblesPortal: false, cancellationToken);
        var servicio = servicios.FirstOrDefault(s => s.Id == cita.ServicioId)
            ?? throw new RecursoNoEncontradoException("Servicio odontológico no encontrado o inactivo.");

        var strategy = _slotStrategyResolver.Resolver(servicio);
        strategy.ValidarElegibilidad(new SlotQueryContext(
            profesional,
            servicio,
            DateOnly.FromDateTime(request.NuevaFechaHoraInicio.UtcDateTime)));

        var nuevoInicioUtc = request.NuevaFechaHoraInicio.ToUniversalTime();
        cita.ProfesionalId = profesional.Id;
        cita.FechaHoraInicio = nuevoInicioUtc;
        cita.FechaHoraFin = nuevoInicioUtc.AddMinutes(servicio.DuracionMinutos);
        cita.DuracionMinutos = servicio.DuracionMinutos;
        cita.UpdatedBy = actor.UsuarioId;
        cita.UpdatedAt = ahora;

        // Si el paciente reprograma una cita CONFIRMADA, vuelve a PENDIENTE (requiere nueva confirmación de recepción)
        if (actor.EsPaciente && cita.Estado == EstadoCita.Confirmada)
        {
            _stateMachine.Transicionar(
                cita,
                EstadoCita.Pendiente,
                new CitaTransicionContexto(actor.UsuarioId, ahora, EsReprogramacion: true, Observacion: request.Motivo));
        }
        else if (!string.IsNullOrWhiteSpace(request.Motivo))
        {
            cita.ObservacionesRecepcion = request.Motivo.Trim();
        }

        var actualizada = await uow.Citas.UpdateCitaAsync(cita, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.CambioEstado,
                EsquemaOrigen: "operacion",
                Entidad: "citas",
                RegistroId: actualizada.Id.ToString(),
                Descripcion: $"Cita reprogramada a {actualizada.FechaHoraInicio:O}."),
            actor.ToAuditContext(),
            cancellationToken);

        return actualizada;
    }

    private static async Task ValidarPropiedadPacienteAsync(
        IUnitOfWork uow,
        Guid pacienteId,
        Guid usuarioId,
        CancellationToken ct)
    {
        var paciente = await uow.Pacientes.GetByIdAsync(pacienteId, ct)
            ?? throw new RecursoNoEncontradoException("Paciente no encontrado.");

        if (paciente.UsuarioId.HasValue && paciente.UsuarioId.Value == usuarioId)
        {
            return;
        }

        var dependientes = await uow.Pacientes.GetDependientesPorTutorUsuarioIdAsync(usuarioId, ct);
        if (dependientes.Any(d => d.Id == pacienteId))
        {
            return;
        }

        throw new DomainException(
            "ACCESO_DENEGADO",
            "RN-09: Solo puede gestionar citas propias o de sus dependientes menores autorizados.");
    }

    private static Guid ResolverTutorAutorizadoParaMenor(Paciente paciente, Guid? tutorIdSolicitado, ActorContexto actor)
    {
        var vinculosAutorizados = paciente.PacienteTutores
            .Where(pt => pt.Activo && pt.AutorizadoReservas)
            .ToList();

        if (tutorIdSolicitado.HasValue)
        {
            var match = vinculosAutorizados.FirstOrDefault(pt => pt.TutorId == tutorIdSolicitado.Value);
            if (match is null)
            {
                throw new ReglaNegocioException("RN-06: El tutor indicado no está autorizado para reservar citas de este menor.");
            }

            if (actor.EsPaciente && match.Tutor?.UsuarioId != actor.UsuarioId)
            {
                throw new DomainException("ACCESO_DENEGADO", "RN-09: El tutor no corresponde al usuario autenticado.");
            }

            return match.TutorId;
        }

        if (actor.EsPaciente)
        {
            var delUsuario = vinculosAutorizados.FirstOrDefault(pt => pt.Tutor?.UsuarioId == actor.UsuarioId);
            if (delUsuario is not null)
            {
                return delUsuario.TutorId;
            }
        }

        var principal = vinculosAutorizados.FirstOrDefault(pt => pt.EsPrincipal) ?? vinculosAutorizados.FirstOrDefault();
        if (principal is null)
        {
            throw new ReglaNegocioException("RN-06: El paciente menor no cuenta con un tutor autorizado para reservas.");
        }

        return principal.TutorId;
    }

    private static async Task ValidarPermisoCambioEstadoAsync(
        IUnitOfWork uow,
        Cita cita,
        EstadoCita nuevoEstado,
        ActorContexto actor,
        DateTimeOffset ahora,
        CancellationToken ct)
    {
        switch (nuevoEstado)
        {
            case EstadoCita.Confirmada:
            case EstadoCita.EnEspera:
            case EstadoCita.NoAsistio:
                if (!actor.EsSecretaria && !actor.EsAdministrador)
                {
                    throw new DomainException("ACCESO_DENEGADO", "Solo recepción o administración puede realizar esta transición.");
                }
                break;

            case EstadoCita.EnAtencion:
            case EstadoCita.Finalizada:
                if (!actor.EsOdontologo)
                {
                    throw new DomainException("ACCESO_DENEGADO", "RN-08: Solo el odontólogo asignado puede iniciar o finalizar la atención.");
                }

                var profesionales = await uow.Citas.GetProfesionalesActivosAsync(soloVisiblesPortal: false, ct);
                var profesional = profesionales.FirstOrDefault(p => p.Empleado?.UsuarioId == actor.UsuarioId);
                if (profesional is null || profesional.Id != cita.ProfesionalId)
                {
                    throw new DomainException("ACCESO_DENEGADO", "RN-08: Solo el odontólogo asignado a esta cita puede atenderla.");
                }
                break;

            case EstadoCita.Cancelada:
                if (actor.EsPaciente)
                {
                    await ValidarPropiedadPacienteAsync(uow, cita.PacienteId, actor.UsuarioId, ct);
                    var config = await uow.Citas.GetConfiguracionClinicaAsync(ct);
                    var horasMinimas = config?.PoliticaCancelacionHoras ?? 12;
                    if (cita.FechaHoraInicio - ahora < TimeSpan.FromHours(horasMinimas))
                    {
                        throw new ReglaNegocioException(
                            $"No es posible cancelar en línea con menos de {horasMinimas} horas de anticipación. Contacte a recepción.");
                    }
                }
                else if (!actor.EsSecretaria && !actor.EsAdministrador)
                {
                    throw new DomainException("ACCESO_DENEGADO", "Rol activo no autorizado para cancelar esta cita.");
                }
                break;
        }
    }

    private static string? NormalizarOpcional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
