using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;

namespace ClinicaDental.Application.Services.Pacientes;

public sealed class PacienteService : IPacienteService
{
    private readonly IUnitOfWorkFactory _uowFactory;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    public PacienteService(
        IUnitOfWorkFactory uowFactory,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(uowFactory);
        ArgumentNullException.ThrowIfNull(auditService);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _uowFactory = uowFactory;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    public async Task<Paciente?> ObtenerPerfilPropioAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        if (usuarioId == Guid.Empty)
        {
            throw new ReglaNegocioException("El identificador de usuario es obligatorio.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Pacientes.GetByUsuarioIdAsync(usuarioId, cancellationToken);
    }

    public async Task<IReadOnlyList<Paciente>> ObtenerDependientesAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        if (usuarioId == Guid.Empty)
        {
            throw new ReglaNegocioException("El identificador de usuario es obligatorio.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Pacientes.GetDependientesPorTutorUsuarioIdAsync(usuarioId, cancellationToken);
    }

    public async Task<Paciente> ObtenerPacienteAutorizadoAsync(
        Guid pacienteId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var paciente = await uow.Pacientes.GetByIdAsync(pacienteId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Paciente no encontrado.");

        if (actor.EsPaciente)
        {
            var esPropio = paciente.UsuarioId.HasValue && paciente.UsuarioId.Value == actor.UsuarioId;
            if (!esPropio)
            {
                var dependientes = await uow.Pacientes.GetDependientesPorTutorUsuarioIdAsync(actor.UsuarioId, cancellationToken);
                var esDependiente = dependientes.Any(d => d.Id == pacienteId);
                if (!esDependiente)
                {
                    throw new DomainException(
                        "ACCESO_DENEGADO",
                        "RN-09: No tiene autorización para consultar información de otro paciente.");
                }
            }
        }
        else if (!actor.EsSecretaria && !actor.EsAdministrador && !actor.EsOdontologo)
        {
            throw new DomainException("ACCESO_DENEGADO", "Rol activo no autorizado para consultar pacientes.");
        }

        return paciente;
    }

    public async Task<IReadOnlyList<Paciente>> BuscarPacientesAsync(
        string? termino,
        bool? soloMenores,
        int limite,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!actor.EsSecretaria && !actor.EsAdministrador && !actor.EsOdontologo)
        {
            throw new DomainException(
                "ACCESO_DENEGADO",
                "RN-09: Solo personal interno autorizado puede buscar en el padrón general de pacientes.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Pacientes.SearchAsync(termino, soloMenores, limite, cancellationToken);
    }

    public async Task<Paciente> RegistrarPacienteAsync(
        RegistrarPacienteRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(actor);

        if (!actor.EsSecretaria && !actor.EsAdministrador && !actor.EsPaciente)
        {
            throw new DomainException("ACCESO_DENEGADO", "El rol activo no está autorizado para registrar pacientes.");
        }

        ValidarDatosBasicosPaciente(request.Nombres, request.Apellidos, request.FechaNacimiento);

        var ahora = _timeProvider.GetUtcNow();
        var hoy = DateOnly.FromDateTime(ahora.UtcDateTime);
        var esMenor = CalcularEsMenor(request.FechaNacimiento, hoy);

        if (actor.EsPaciente && !esMenor)
        {
            // Un paciente autenticado solo puede registrar su propio perfil (si no existe) o un dependiente menor
            if (request.UsuarioId.HasValue && request.UsuarioId.Value != actor.UsuarioId)
            {
                throw new DomainException("ACCESO_DENEGADO", "RN-09: Un paciente no puede registrar perfiles para otros usuarios.");
            }
        }

        if (esMenor && request.Tutor is null && !actor.EsPaciente)
        {
            throw new ReglaNegocioException("RN-06: Todo paciente menor de edad debe registrarse vinculado a un tutor autorizado.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);

        var creado = await uow.ExecuteInTransactionAsync(async ct =>
        {
            var paciente = new Paciente
            {
                UsuarioId = actor.EsPaciente && !esMenor ? actor.UsuarioId : request.UsuarioId,
                Nombres = request.Nombres.Trim(),
                Apellidos = request.Apellidos.Trim(),
                DocumentoIdentidad = NormalizarOpcional(request.DocumentoIdentidad),
                FechaNacimiento = request.FechaNacimiento,
                Sexo = request.Sexo,
                Telefono = NormalizarOpcional(request.Telefono),
                Email = NormalizarOpcional(request.Email),
                Direccion = NormalizarOpcional(request.Direccion),
                ContactoEmergenciaNombre = NormalizarOpcional(request.ContactoEmergenciaNombre),
                ContactoEmergenciaTelefono = NormalizarOpcional(request.ContactoEmergenciaTelefono),
                EsMenor = esMenor,
                Activo = true,
                CreatedBy = actor.UsuarioId,
                UpdatedBy = actor.UsuarioId
            };

            paciente = await uow.Pacientes.AddPacienteAsync(paciente, ct);

            if (esMenor)
            {
                var tutor = await ResolverOCrearTutorAsync(uow, request.Tutor, actor, ct);
                var parentesco = request.Tutor?.Parentesco ?? ParentescoTutor.TutorLegal;

                await uow.Pacientes.AddPacienteTutorAsync(new PacienteTutor
                {
                    PacienteId = paciente.Id,
                    TutorId = tutor.Id,
                    Parentesco = parentesco,
                    EsPrincipal = true,
                    AutorizadoReservas = true,
                    AutorizadoConsentimiento = true,
                    Activo = true,
                    CreatedBy = actor.UsuarioId
                }, ct);
            }

            return paciente;
        }, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Insert,
                EsquemaOrigen: "operacion",
                Entidad: "pacientes",
                RegistroId: creado.Id.ToString(),
                Descripcion: esMenor ? "Registro de paciente menor con tutor vinculado." : "Registro de paciente adulto."),
            actor.ToAuditContext(),
            cancellationToken);

        return creado;
    }

    public async Task<Paciente> RegistrarDependienteMenorAsync(
        RegistrarDependienteRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(actor);

        ValidarDatosBasicosPaciente(request.Nombres, request.Apellidos, request.FechaNacimiento);

        var hoy = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        if (!CalcularEsMenor(request.FechaNacimiento, hoy))
        {
            throw new ReglaNegocioException("RN-06: El dependiente debe ser menor de 18 años.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);

        var menor = await uow.ExecuteInTransactionAsync(async ct =>
        {
            var tutor = await ResolverOCrearTutorAsync(uow, request.DatosTutorSiNoExiste, actor, ct);

            var paciente = new Paciente
            {
                Nombres = request.Nombres.Trim(),
                Apellidos = request.Apellidos.Trim(),
                DocumentoIdentidad = NormalizarOpcional(request.DocumentoIdentidad),
                FechaNacimiento = request.FechaNacimiento,
                Sexo = request.Sexo,
                EsMenor = true,
                Activo = true,
                CreatedBy = actor.UsuarioId,
                UpdatedBy = actor.UsuarioId
            };

            paciente = await uow.Pacientes.AddPacienteAsync(paciente, ct);

            await uow.Pacientes.AddPacienteTutorAsync(new PacienteTutor
            {
                PacienteId = paciente.Id,
                TutorId = tutor.Id,
                Parentesco = request.Parentesco,
                EsPrincipal = true,
                AutorizadoReservas = true,
                AutorizadoConsentimiento = true,
                Activo = true,
                CreatedBy = actor.UsuarioId
            }, ct);

            return paciente;
        }, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Insert,
                EsquemaOrigen: "operacion",
                Entidad: "pacientes",
                RegistroId: menor.Id.ToString(),
                Descripcion: "Registro de dependiente menor vinculado a tutor (RN-06)."),
            actor.ToAuditContext(),
            cancellationToken);

        return menor;
    }

    public async Task<Paciente> ActualizarPacienteAsync(
        Guid pacienteId,
        ActualizarPacienteRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(actor);

        ValidarDatosBasicosPaciente(request.Nombres, request.Apellidos, request.FechaNacimiento);

        var paciente = await ObtenerPacienteAutorizadoAsync(pacienteId, actor, cancellationToken);

        var hoy = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        paciente.Nombres = request.Nombres.Trim();
        paciente.Apellidos = request.Apellidos.Trim();
        paciente.FechaNacimiento = request.FechaNacimiento;
        paciente.EsMenor = CalcularEsMenor(request.FechaNacimiento, hoy);
        paciente.DocumentoIdentidad = NormalizarOpcional(request.DocumentoIdentidad);
        paciente.Sexo = request.Sexo;
        paciente.Telefono = NormalizarOpcional(request.Telefono);
        paciente.Email = NormalizarOpcional(request.Email);
        paciente.Direccion = NormalizarOpcional(request.Direccion);
        paciente.ContactoEmergenciaNombre = NormalizarOpcional(request.ContactoEmergenciaNombre);
        paciente.ContactoEmergenciaTelefono = NormalizarOpcional(request.ContactoEmergenciaTelefono);
        paciente.UpdatedBy = actor.UsuarioId;

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        await uow.Pacientes.UpdatePacienteAsync(paciente, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Update,
                EsquemaOrigen: "operacion",
                Entidad: "pacientes",
                RegistroId: paciente.Id.ToString(),
                Descripcion: "Actualización de datos demográficos del paciente."),
            actor.ToAuditContext(),
            cancellationToken);

        return paciente;
    }

    internal static bool CalcularEsMenor(DateOnly fechaNacimiento, DateOnly hoy)
    {
        var edad = hoy.Year - fechaNacimiento.Year;
        if (fechaNacimiento > hoy.AddYears(-edad))
        {
            edad--;
        }

        return edad < 18;
    }

    private void ValidarDatosBasicosPaciente(string nombres, string apellidos, DateOnly fechaNacimiento)
    {
        if (string.IsNullOrWhiteSpace(nombres))
        {
            throw new ReglaNegocioException("Los nombres del paciente son obligatorios.");
        }

        if (string.IsNullOrWhiteSpace(apellidos))
        {
            throw new ReglaNegocioException("Los apellidos del paciente son obligatorios.");
        }

        var hoy = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        if (fechaNacimiento > hoy)
        {
            throw new ReglaNegocioException("RN-14: La fecha de nacimiento no puede ser futura.");
        }

        if (fechaNacimiento < hoy.AddYears(-130))
        {
            throw new ReglaNegocioException("RN-14: La fecha de nacimiento ingresada no es válida.");
        }
    }

    private static async Task<Tutor> ResolverOCrearTutorAsync(
        IUnitOfWork uow,
        TutorInputDto? tutorInput,
        ActorContexto actor,
        CancellationToken ct)
    {
        if (tutorInput is not null && !string.IsNullOrWhiteSpace(tutorInput.DocumentoIdentidad))
        {
            var existentePorDoc = await uow.Pacientes.GetTutorByDocumentoAsync(tutorInput.DocumentoIdentidad.Trim(), ct);
            if (existentePorDoc is not null)
            {
                return existentePorDoc;
            }
        }

        if (actor.EsPaciente)
        {
            var existentePorUsuario = await uow.Pacientes.GetTutorByUsuarioIdAsync(actor.UsuarioId, ct);
            if (existentePorUsuario is not null)
            {
                return existentePorUsuario;
            }

            var pacientePropio = await uow.Pacientes.GetByUsuarioIdAsync(actor.UsuarioId, ct);
            if (tutorInput is null && pacientePropio is not null)
            {
                if (string.IsNullOrWhiteSpace(pacientePropio.DocumentoIdentidad) ||
                    string.IsNullOrWhiteSpace(pacientePropio.Telefono))
                {
                    throw new ReglaNegocioException(
                        "RN-06: Complete su documento de identidad y teléfono para registrarse como tutor responsable.");
                }

                return await uow.Pacientes.AddTutorAsync(new Tutor
                {
                    UsuarioId = actor.UsuarioId,
                    PacienteId = pacientePropio.Id,
                    Nombres = pacientePropio.Nombres,
                    Apellidos = pacientePropio.Apellidos,
                    DocumentoIdentidad = pacientePropio.DocumentoIdentidad,
                    Telefono = pacientePropio.Telefono,
                    Email = pacientePropio.Email,
                    Direccion = pacientePropio.Direccion,
                    CreatedBy = actor.UsuarioId,
                    UpdatedBy = actor.UsuarioId
                }, ct);
            }
        }

        if (tutorInput is null)
        {
            throw new ReglaNegocioException("RN-06: Debe proporcionar los datos del tutor responsable.");
        }

        if (string.IsNullOrWhiteSpace(tutorInput.Nombres) ||
            string.IsNullOrWhiteSpace(tutorInput.Apellidos) ||
            string.IsNullOrWhiteSpace(tutorInput.DocumentoIdentidad) ||
            string.IsNullOrWhiteSpace(tutorInput.Telefono))
        {
            throw new ReglaNegocioException("RN-06: Nombres, apellidos, documento y teléfono del tutor son obligatorios.");
        }

        return await uow.Pacientes.AddTutorAsync(new Tutor
        {
            UsuarioId = actor.EsPaciente ? actor.UsuarioId : null,
            Nombres = tutorInput.Nombres.Trim(),
            Apellidos = tutorInput.Apellidos.Trim(),
            DocumentoIdentidad = tutorInput.DocumentoIdentidad.Trim(),
            Telefono = tutorInput.Telefono.Trim(),
            Email = NormalizarOpcional(tutorInput.Email),
            Direccion = NormalizarOpcional(tutorInput.Direccion),
            CreatedBy = actor.UsuarioId,
            UpdatedBy = actor.UsuarioId
        }, ct);
    }

    private static string? NormalizarOpcional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
