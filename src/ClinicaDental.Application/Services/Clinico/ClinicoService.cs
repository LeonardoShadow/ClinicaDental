using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Application.Patterns.State;
using ClinicaDental.Domain.Entities.Clinico;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.Validators;

namespace ClinicaDental.Application.Services.Clinico;

public sealed class ClinicoService : IClinicoService
{
    private readonly IUnitOfWorkFactory _uowFactory;
    private readonly ICitaStateMachine _stateMachine;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    public ClinicoService(
        IUnitOfWorkFactory uowFactory,
        ICitaStateMachine stateMachine,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(uowFactory);
        ArgumentNullException.ThrowIfNull(stateMachine);
        ArgumentNullException.ThrowIfNull(auditService);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _uowFactory = uowFactory;
        _stateMachine = stateMachine;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<Paciente>> ObtenerPacientesAutorizadosAsync(
        string? busqueda,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!actor.EsOdontologo)
        {
            throw new AccesoClinicoDenegadoException(
                "RN-08: El acceso a historias clínicas está restringido exclusivamente al rol activo ODONTOLOGO.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);

        var profesionales = await uow.Citas.GetProfesionalesActivosAsync(soloVisiblesPortal: false, cancellationToken);
        var profesional = profesionales.FirstOrDefault(p => p.Empleado?.UsuarioId == actor.UsuarioId)
            ?? throw new AccesoClinicoDenegadoException(
                "RN-08: No se encontró un perfil profesional odontológico activo para el usuario.");

        var candidatos = await uow.Pacientes.SearchAsync(
            string.IsNullOrWhiteSpace(busqueda) ? null : busqueda.Trim(),
            soloMenores: null,
            limite: 200,
            cancellationToken);

        var autorizados = new List<Paciente>();
        foreach (var paciente in candidatos)
        {
            if (await uow.Clinico.ProfesionalTieneAccesoAsync(profesional.Id, paciente.Id, cancellationToken))
            {
                autorizados.Add(paciente);
            }
        }

        return autorizados;
    }

    public async Task<ExpedienteResumenDto> ObtenerExpedienteCompletoAsync(
        Guid pacienteId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        await ValidarDobleBarreraRn08Async(uow, pacienteId, actor, cancellationToken);

        var expediente = await ObtenerOCrearExpedienteInternoAsync(uow, pacienteId, actor.UsuarioId, cancellationToken);
        var consentimientos = await uow.Clinico.GetConsentimientosPorExpedienteAsync(expediente.Id, cancellationToken);
        var atenciones = await uow.Clinico.GetAtencionesPorExpedienteAsync(expediente.Id, cancellationToken);
        var planes = await uow.Clinico.GetPlanesPorExpedienteAsync(expediente.Id, cancellationToken);
        var lineaTiempo = await uow.Reportes.GetReporte09HistorialAtencionesPacienteAsync(pacienteId, cancellationToken);

        // RN-13: Auditoría de acceso clínico sin fuga de datos sensibles
        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.AccesoClinico,
                EsquemaOrigen: "clinico",
                Entidad: "expedientes_clinicos",
                RegistroId: expediente.Id.ToString(),
                Descripcion: "Consulta autorizada de expediente clínico."),
            actor.ToAuditContext(),
            cancellationToken);

        return new ExpedienteResumenDto(expediente, consentimientos, atenciones, planes, lineaTiempo);
    }

    public async Task<ExpedienteClinico> ActualizarAntecedentesExpedienteAsync(
        Guid pacienteId,
        ActualizarExpedienteRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        await ValidarDobleBarreraRn08Async(uow, pacienteId, actor, cancellationToken);

        var expediente = await ObtenerOCrearExpedienteInternoAsync(uow, pacienteId, actor.UsuarioId, cancellationToken);
        expediente.GrupoSanguineo = NormalizarOpcional(request.GrupoSanguineo);
        expediente.AntecedentesMedicos = NormalizarOpcional(request.AntecedentesMedicos);
        expediente.Alergias = NormalizarOpcional(request.Alergias);
        expediente.MedicamentosActuales = NormalizarOpcional(request.MedicamentosActuales);
        expediente.AntecedentesOdontologicos = NormalizarOpcional(request.AntecedentesOdontologicos);
        expediente.ObservacionesGenerales = NormalizarOpcional(request.ObservacionesGenerales);
        expediente.UpdatedBy = actor.UsuarioId;

        await uow.Clinico.UpdateExpedienteAsync(expediente, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Update,
                EsquemaOrigen: "clinico",
                Entidad: "expedientes_clinicos",
                RegistroId: expediente.Id.ToString(),
                ColumnasModificadas: "antecedentes_medicos,alergias,medicamentos_actuales",
                Descripcion: "Actualización de antecedentes clínicos."),
            actor.ToAuditContext(),
            cancellationToken);

        return expediente;
    }

    public async Task<ConsentimientoInformado> RegistrarConsentimientoAsync(
        RegistrarConsentimientoRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(actor);

        if (string.IsNullOrWhiteSpace(request.TipoProcedimiento))
        {
            throw new ReglaNegocioException("El tipo de procedimiento del consentimiento es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(request.DetalleAutorizacion))
        {
            throw new ReglaNegocioException("El detalle de autorización del consentimiento es obligatorio.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var profesional = await ValidarDobleBarreraRn08Async(uow, request.PacienteId, actor, cancellationToken);

        var paciente = await uow.Pacientes.GetByIdAsync(request.PacienteId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Paciente no encontrado.");

        Guid? tutorId = request.TutorId;
        if (paciente.EsMenor)
        {
            var tutoresAutorizados = paciente.PacienteTutores
                .Where(pt => pt.Activo && pt.AutorizadoConsentimiento)
                .ToList();

            if (tutorId.HasValue)
            {
                if (!tutoresAutorizados.Any(pt => pt.TutorId == tutorId.Value))
                {
                    throw new ReglaNegocioException("RN-06: El tutor indicado no está autorizado para firmar consentimientos de este menor.");
                }
            }
            else
            {
                var principal = tutoresAutorizados.FirstOrDefault(pt => pt.EsPrincipal) ?? tutoresAutorizados.FirstOrDefault();
                if (principal is null)
                {
                    throw new ReglaNegocioException("RN-06: El paciente menor requiere un tutor autorizado para consentimiento informado.");
                }

                tutorId = principal.TutorId;
            }
        }

        var expediente = await ObtenerOCrearExpedienteInternoAsync(uow, request.PacienteId, actor.UsuarioId, cancellationToken);

        var consentimiento = await uow.Clinico.AddConsentimientoAsync(new ConsentimientoInformado
        {
            ExpedienteId = expediente.Id,
            CitaId = request.CitaId,
            TutorId = tutorId,
            ProfesionalId = profesional.Id,
            TipoProcedimiento = request.TipoProcedimiento.Trim(),
            DetalleAutorizacion = request.DetalleAutorizacion.Trim(),
            Autorizado = request.Autorizado,
            FechaAutorizacion = _timeProvider.GetUtcNow(),
            Observaciones = NormalizarOpcional(request.Observaciones),
            CreatedBy = actor.UsuarioId,
            UpdatedBy = actor.UsuarioId
        }, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Insert,
                EsquemaOrigen: "clinico",
                Entidad: "consentimientos_informados",
                RegistroId: consentimiento.Id.ToString(),
                Descripcion: "Registro de consentimiento informado."),
            actor.ToAuditContext(),
            cancellationToken);

        return consentimiento;
    }

    public async Task<AtencionClinica> RegistrarAtencionAsync(
        RegistrarAtencionRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(actor);

        if (string.IsNullOrWhiteSpace(request.MotivoConsulta))
        {
            throw new ReglaNegocioException("El motivo de consulta es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(request.EvaluacionClinica))
        {
            throw new ReglaNegocioException("La evaluación clínica es obligatoria.");
        }

        ValidarPiezasFdiEnRequest(request);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var profesional = await ValidarDobleBarreraRn08Async(uow, request.PacienteId, actor, cancellationToken);
        var ahora = _timeProvider.GetUtcNow();

        var atencion = await uow.ExecuteInTransactionAsync(async ct =>
        {
            var expediente = await ObtenerOCrearExpedienteInternoAsync(uow, request.PacienteId, actor.UsuarioId, ct);

            var nuevaAtencion = await uow.Clinico.AddAtencionAsync(new AtencionClinica
            {
                ExpedienteId = expediente.Id,
                CitaId = request.CitaId,
                ProfesionalId = profesional.Id,
                FechaAtencion = ahora,
                MotivoConsulta = request.MotivoConsulta.Trim(),
                EvaluacionClinica = request.EvaluacionClinica.Trim(),
                EvolucionObservaciones = NormalizarOpcional(request.EvolucionObservaciones),
                IndicacionesPaciente = NormalizarOpcional(request.IndicacionesPaciente),
                FechaProximaCitaSugerida = request.FechaProximaCitaSugerida,
                CreatedBy = actor.UsuarioId,
                UpdatedBy = actor.UsuarioId
            }, ct);

            if (request.Diagnosticos is { Count: > 0 })
            {
                foreach (var diag in request.Diagnosticos)
                {
                    if (string.IsNullOrWhiteSpace(diag.Descripcion))
                    {
                        throw new ReglaNegocioException("La descripción de cada diagnóstico es obligatoria.");
                    }

                    await uow.Clinico.AddDiagnosticoAsync(new Diagnostico
                    {
                        AtencionId = nuevaAtencion.Id,
                        ProfesionalId = profesional.Id,
                        CodigoCie = NormalizarOpcional(diag.CodigoCie),
                        Tipo = diag.Tipo,
                        Descripcion = diag.Descripcion.Trim(),
                        Severidad = diag.Severidad,
                        PiezaDentalFdi = diag.PiezaDentalFdi,
                        CreatedBy = actor.UsuarioId,
                        UpdatedBy = actor.UsuarioId
                    }, ct);
                }
            }

            if (request.PlanTratamiento is not null)
            {
                if (string.IsNullOrWhiteSpace(request.PlanTratamiento.Titulo))
                {
                    throw new ReglaNegocioException("El título del plan de tratamiento es obligatorio.");
                }

                var plan = await uow.Clinico.AddPlanTratamientoAsync(new PlanTratamiento
                {
                    ExpedienteId = expediente.Id,
                    AtencionOrigenId = nuevaAtencion.Id,
                    ProfesionalId = profesional.Id,
                    Titulo = request.PlanTratamiento.Titulo.Trim(),
                    Descripcion = NormalizarOpcional(request.PlanTratamiento.Descripcion),
                    Estado = EstadoPlanTratamiento.Planificado,
                    FechaInicio = DateOnly.FromDateTime(ahora.UtcDateTime),
                    FechaFinEstimada = request.PlanTratamiento.FechaFinEstimada,
                    CreatedBy = actor.UsuarioId,
                    UpdatedBy = actor.UsuarioId
                }, ct);

                if (request.PlanTratamiento.Procedimientos is { Count: > 0 })
                {
                    foreach (var proc in request.PlanTratamiento.Procedimientos)
                    {
                        if (proc.Cantidad <= 0)
                        {
                            throw new ReglaNegocioException("La cantidad de cada procedimiento debe ser mayor a cero.");
                        }

                        await uow.Clinico.AddProcedimientoAsync(new ProcedimientoClinico
                        {
                            PlanTratamientoId = plan.Id,
                            AtencionId = nuevaAtencion.Id,
                            ServicioId = proc.ServicioId,
                            ProfesionalId = profesional.Id,
                            PiezaDentalFdi = proc.PiezaDentalFdi,
                            Cantidad = proc.Cantidad,
                            Estado = proc.Estado,
                            NotasClinicas = NormalizarOpcional(proc.NotasClinicas),
                            FechaRealizacion = proc.Estado == EstadoProcedimiento.Realizado ? ahora : null,
                            CreatedBy = actor.UsuarioId,
                            UpdatedBy = actor.UsuarioId
                        }, ct);
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(request.NotaEvolucionAdicional))
            {
                await uow.Clinico.AddEvolucionAsync(new EvolucionClinica
                {
                    ExpedienteId = expediente.Id,
                    AtencionId = nuevaAtencion.Id,
                    ProfesionalId = profesional.Id,
                    FechaEvolucion = ahora,
                    NotaEvolucion = request.NotaEvolucionAdicional.Trim(),
                    Indicaciones = NormalizarOpcional(request.IndicacionesPaciente),
                    CreatedBy = actor.UsuarioId,
                    UpdatedBy = actor.UsuarioId
                }, ct);
            }

            if (request.FinalizarCita && request.CitaId.HasValue)
            {
                var cita = await uow.Citas.GetByIdAsync(request.CitaId.Value, ct)
                    ?? throw new RecursoNoEncontradoException("Cita asociada no encontrada.");

                if (cita.ProfesionalId != profesional.Id)
                {
                    throw new AccesoClinicoDenegadoException("RN-08: Solo el odontólogo asignado a la cita puede finalizarla.");
                }

                _stateMachine.Transicionar(
                    cita,
                    EstadoCita.Finalizada,
                    new CitaTransicionContexto(actor.UsuarioId, ahora, Observacion: "Atención clínica finalizada."));

                await uow.Citas.UpdateCitaAsync(cita, ct);
            }

            return nuevaAtencion;
        }, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Insert,
                EsquemaOrigen: "clinico",
                Entidad: "atenciones_clinicas",
                RegistroId: atencion.Id.ToString(),
                Descripcion: "Registro de atención odontológica en historia clínica."),
            actor.ToAuditContext(),
            cancellationToken);

        return atencion;
    }

    public async Task<EvolucionClinica> RegistrarEvolucionAsync(
        RegistrarEvolucionRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(actor);

        if (string.IsNullOrWhiteSpace(request.NotaEvolucion))
        {
            throw new ReglaNegocioException("La nota de evolución es obligatoria.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var profesional = await ValidarDobleBarreraRn08Async(uow, request.PacienteId, actor, cancellationToken);
        var expediente = await ObtenerOCrearExpedienteInternoAsync(uow, request.PacienteId, actor.UsuarioId, cancellationToken);

        var evolucion = await uow.Clinico.AddEvolucionAsync(new EvolucionClinica
        {
            ExpedienteId = expediente.Id,
            AtencionId = request.AtencionId,
            ProfesionalId = profesional.Id,
            FechaEvolucion = _timeProvider.GetUtcNow(),
            NotaEvolucion = request.NotaEvolucion.Trim(),
            Indicaciones = NormalizarOpcional(request.Indicaciones),
            CreatedBy = actor.UsuarioId,
            UpdatedBy = actor.UsuarioId
        }, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Insert,
                EsquemaOrigen: "clinico",
                Entidad: "evoluciones_clinicas",
                RegistroId: evolucion.Id.ToString(),
                Descripcion: "Registro de evolución clínica."),
            actor.ToAuditContext(),
            cancellationToken);

        return evolucion;
    }

    private static async Task<Profesional> ValidarDobleBarreraRn08Async(
        IUnitOfWork uow,
        Guid pacienteId,
        ActorContexto actor,
        CancellationToken ct)
    {
        // Barrera 1 (RN-08): El rol activo DEBE ser estrictamente ODONTOLOGO (ADMINISTRADOR jamás tiene acceso)
        if (!actor.EsOdontologo)
        {
            throw new AccesoClinicoDenegadoException(
                "RN-08: El acceso a historias clínicas está restringido exclusivamente al rol activo ODONTOLOGO.");
        }

        var profesionales = await uow.Citas.GetProfesionalesActivosAsync(soloVisiblesPortal: false, ct);
        var profesional = profesionales.FirstOrDefault(p => p.Empleado?.UsuarioId == actor.UsuarioId)
            ?? throw new AccesoClinicoDenegadoException(
                "RN-08: No se encontró un perfil profesional odontológico activo para el usuario.");

        // Barrera 2 (RN-08): Verificación en BD vía clinico.fn_profesional_tiene_acceso
        var tieneAcceso = await uow.Clinico.ProfesionalTieneAccesoAsync(profesional.Id, pacienteId, ct);
        if (!tieneAcceso)
        {
            throw new AccesoClinicoDenegadoException(
                "RN-08: El profesional no tiene autorización clínica vigente para consultar o modificar la historia de este paciente.");
        }

        return profesional;
    }

    private static async Task<ExpedienteClinico> ObtenerOCrearExpedienteInternoAsync(
        IUnitOfWork uow,
        Guid pacienteId,
        Guid actorUsuarioId,
        CancellationToken ct)
    {
        var existente = await uow.Clinico.GetExpedienteByPacienteIdAsync(pacienteId, ct);
        if (existente is not null)
        {
            return existente;
        }

        return await uow.Clinico.AddExpedienteAsync(new ExpedienteClinico
        {
            PacienteId = pacienteId,
            CreatedBy = actorUsuarioId,
            UpdatedBy = actorUsuarioId
        }, ct);
    }

    private static void ValidarPiezasFdiEnRequest(RegistrarAtencionRequest request)
    {
        if (request.Diagnosticos is not null)
        {
            foreach (var d in request.Diagnosticos)
            {
                if (!PiezaFdiValidator.EsValidaONula(d.PiezaDentalFdi))
                {
                    throw new ReglaNegocioException(
                        $"RN-14: La pieza dental FDI '{d.PiezaDentalFdi}' en el diagnóstico no es válida.");
                }
            }
        }

        if (request.PlanTratamiento?.Procedimientos is not null)
        {
            foreach (var p in request.PlanTratamiento.Procedimientos)
            {
                if (!PiezaFdiValidator.EsValidaONula(p.PiezaDentalFdi))
                {
                    throw new ReglaNegocioException(
                        $"RN-14: La pieza dental FDI '{p.PiezaDentalFdi}' en el procedimiento no es válida.");
                }
            }
        }
    }

    private static string? NormalizarOpcional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
