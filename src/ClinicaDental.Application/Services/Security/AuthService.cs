using System.Net.Mail;
using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Security;
using ClinicaDental.Domain.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Application.Services.Security;

public sealed class AuthService(
    IUnitOfWorkFactory unitOfWorkFactory,
    IPasswordHashingService passwordHashingService,
    IAuditService auditService,
    TimeProvider? timeProvider = null) : IAuthService
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private static readonly RolCodigo[] RolePriorityOrder =
    [
        RolCodigo.Odontologo,
        RolCodigo.Secretaria,
        RolCodigo.Administrador,
        RolCodigo.Paciente
    ];

    private readonly IUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly IPasswordHashingService _passwordHashingService =
        passwordHashingService ?? throw new ArgumentNullException(nameof(passwordHashingService));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public async Task<OperationResult<AuthUserSession>> LoginAsync(
        LoginRequest request,
        AuditContext auditContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(auditContext);

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return OperationResult.Fail<AuthUserSession>(
                "Correo electrónico o contraseña inválidos.",
                "AUTH_INVALID_CREDENTIALS");
        }

        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (normalizedEmail.Length > 150)
        {
            return OperationResult.Fail<AuthUserSession>(
                "Correo electrónico o contraseña inválidos.",
                "AUTH_INVALID_CREDENTIALS");
        }

        await using IUnitOfWork uow = await _unitOfWorkFactory.CreateAsync(cancellationToken);
        CuentaUsuario? cuenta = await uow.Seguridad.GetCuentaByEmailAsync(normalizedEmail, cancellationToken);

        if (cuenta is null || !cuenta.Activo)
        {
            await _auditService.LogAsync(
                new AuditEntryRequest(
                    Accion: AccionAuditoria.LoginFail,
                    EsquemaOrigen: "seguridad",
                    Entidad: "cuentas_usuario",
                    RegistroId: cuenta?.Id.ToString(),
                    Descripcion: "Intento de acceso rechazado (cuenta inexistente o inactiva)."),
                auditContext with { UsuarioId = cuenta?.Id, RolActivo = null },
                cancellationToken);

            return OperationResult.Fail<AuthUserSession>(
                "Correo electrónico o contraseña inválidos.",
                "AUTH_INVALID_CREDENTIALS");
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        if (cuenta.BloqueadoHasta.HasValue && cuenta.BloqueadoHasta.Value > now)
        {
            await _auditService.LogAsync(
                new AuditEntryRequest(
                    Accion: AccionAuditoria.LoginFail,
                    EsquemaOrigen: "seguridad",
                    Entidad: "cuentas_usuario",
                    RegistroId: cuenta.Id.ToString(),
                    Descripcion: "Intento de acceso rechazado por bloqueo temporal."),
                auditContext with { UsuarioId = cuenta.Id, RolActivo = null },
                cancellationToken);

            return OperationResult.Fail<AuthUserSession>(
                "La cuenta está bloqueada temporalmente por múltiples intentos fallidos.",
                "AUTH_LOCKED");
        }

        if (cuenta.BloqueadoHasta.HasValue && cuenta.BloqueadoHasta.Value <= now)
        {
            cuenta.IntentosFallidos = 0;
            cuenta.BloqueadoHasta = null;
        }

        bool passwordValid = _passwordHashingService.VerifyPassword(request.Password, cuenta.PasswordHash);
        if (!passwordValid)
        {
            short nextAttempts = (short)Math.Min(short.MaxValue, cuenta.IntentosFallidos + 1);
            cuenta.IntentosFallidos = nextAttempts;

            bool lockedNow = nextAttempts >= MaxFailedAttempts;
            if (lockedNow)
            {
                cuenta.BloqueadoHasta = now.Add(LockoutDuration);
            }

            await uow.Seguridad.UpdateCuentaAsync(cuenta, cancellationToken);

            await _auditService.LogAsync(
                new AuditEntryRequest(
                    Accion: AccionAuditoria.LoginFail,
                    EsquemaOrigen: "seguridad",
                    Entidad: "cuentas_usuario",
                    RegistroId: cuenta.Id.ToString(),
                    ColumnasModificadas: lockedNow ? "intentos_fallidos,bloqueado_hasta" : "intentos_fallidos",
                    Descripcion: lockedNow
                        ? $"Contraseña inválida. Cuenta bloqueada temporalmente tras {MaxFailedAttempts} intentos fallidos."
                        : "Contraseña inválida."),
                auditContext with { UsuarioId = cuenta.Id, RolActivo = null },
                cancellationToken);

            return lockedNow
                ? OperationResult.Fail<AuthUserSession>(
                    $"La cuenta fue bloqueada temporalmente por superar los {MaxFailedAttempts} intentos fallidos.",
                    "AUTH_LOCKED")
                : OperationResult.Fail<AuthUserSession>(
                    "Correo electrónico o contraseña inválidos.",
                    "AUTH_INVALID_CREDENTIALS");
        }

        List<RolCodigo> assignedRoles = ExtractActiveRoles(cuenta);
        if (assignedRoles.Count == 0)
        {
            return OperationResult.Fail<AuthUserSession>(
                "La cuenta no tiene roles activos asignados.",
                "AUTH_NO_ROLES");
        }

        RolCodigo activeRole = ResolveInitialRole(assignedRoles, request.PreferredRole);

        bool rehashed = false;
        if (_passwordHashingService.NeedsRehash(cuenta.PasswordHash))
        {
            cuenta.PasswordHash = _passwordHashingService.HashPassword(request.Password);
            rehashed = true;
        }

        cuenta.IntentosFallidos = 0;
        cuenta.BloqueadoHasta = null;
        cuenta.UltimoAccesoEn = now;
        await uow.Seguridad.UpdateCuentaAsync(cuenta, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.LoginOk,
                EsquemaOrigen: "seguridad",
                Entidad: "cuentas_usuario",
                RegistroId: cuenta.Id.ToString(),
                ColumnasModificadas: rehashed ? "ultimo_acceso_en,intentos_fallidos,password_hash" : "ultimo_acceso_en,intentos_fallidos",
                Descripcion: rehashed
                    ? "Inicio de sesión exitoso con actualización automática de hash Argon2id."
                    : "Inicio de sesión exitoso."),
            auditContext with { UsuarioId = cuenta.Id, RolActivo = activeRole.ToDbValue() },
            cancellationToken);

        return OperationResult.Ok(
            new AuthUserSession(
                UsuarioId: cuenta.Id,
                Email: cuenta.Email,
                NombreMostrar: cuenta.NombreMostrar,
                RolActivo: activeRole,
                RolesAsignados: assignedRoles,
                IdiomaPreferido: SupportedCultures.NormalizeOrDefault(cuenta.IdiomaPreferido)));
    }

    public async Task<OperationResult<AuthUserSession>> RegisterPacienteAsync(
        RegisterPacienteRequest request,
        AuditContext auditContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(auditContext);

        string email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        string nombres = request.Nombres?.Trim() ?? string.Empty;
        string apellidos = request.Apellidos?.Trim() ?? string.Empty;
        string? telefono = string.IsNullOrWhiteSpace(request.Telefono) ? null : request.Telefono.Trim();
        string? documento = string.IsNullOrWhiteSpace(request.DocumentoIdentidad) ? null : request.DocumentoIdentidad.Trim();

        if (!IsValidEmail(email) || email.Length > 150)
        {
            return OperationResult.Fail<AuthUserSession>(
                "El correo electrónico no es válido.",
                "VALIDATION_EMAIL");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8 || request.Password.Length > 256)
        {
            return OperationResult.Fail<AuthUserSession>(
                "La contraseña debe tener entre 8 y 256 caracteres.",
                "VALIDATION_PASSWORD");
        }

        if (string.IsNullOrWhiteSpace(nombres) || nombres.Length > 80 || string.IsNullOrWhiteSpace(apellidos) || apellidos.Length > 80)
        {
            return OperationResult.Fail<AuthUserSession>(
                "Nombres y apellidos son obligatorios (máximo 80 caracteres cada uno).",
                "VALIDATION_NAME");
        }

        if (telefono is { Length: > 30 } || documento is { Length: > 30 })
        {
            return OperationResult.Fail<AuthUserSession>(
                "Teléfono o documento exceden la longitud máxima permitida.",
                "VALIDATION_CONTACT");
        }

        DateOnly today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        if (request.FechaNacimiento > today || request.FechaNacimiento < today.AddYears(-120))
        {
            return OperationResult.Fail<AuthUserSession>(
                "La fecha de nacimiento no es válida.",
                "VALIDATION_BIRTHDATE");
        }

        if (CalculateAge(request.FechaNacimiento, today) < 18)
        {
            return OperationResult.Fail<AuthUserSession>(
                "Los menores de 18 años deben ser registrados como dependientes por su padre o tutor (RN-06).",
                "AUTH_MINOR_REQUIRES_TUTOR");
        }

        string idioma = SupportedCultures.NormalizeOrDefault(request.IdiomaPreferido);

        await using IUnitOfWork uow = await _unitOfWorkFactory.CreateAsync(cancellationToken);
        CuentaUsuario? existing = await uow.Seguridad.GetCuentaByEmailAsync(email, cancellationToken);
        if (existing is not null)
        {
            return OperationResult.Fail<AuthUserSession>(
                "Ya existe una cuenta registrada con ese correo electrónico.",
                "AUTH_EMAIL_EXISTS");
        }

        IReadOnlyList<Rol> roles = await uow.Seguridad.GetRolesActivosAsync(cancellationToken);
        Rol? rolPaciente = roles.FirstOrDefault(r => r.Codigo == RolCodigo.Paciente);
        if (rolPaciente is null)
        {
            return OperationResult.Fail<AuthUserSession>(
                "No se encontró el rol PACIENTE activo en el catálogo.",
                "AUTH_ROLE_MISSING");
        }

        string passwordHash = _passwordHashingService.HashPassword(request.Password);
        string nombreMostrar = $"{nombres} {apellidos}";
        if (nombreMostrar.Length > 120)
        {
            nombreMostrar = nombreMostrar[..120];
        }

        CuentaUsuario nuevaCuenta = await uow.ExecuteInTransactionAsync(async ct =>
        {
            var cuenta = new CuentaUsuario
            {
                Email = email,
                PasswordHash = passwordHash,
                NombreMostrar = nombreMostrar,
                Telefono = telefono,
                IdiomaPreferido = idioma,
                EmailVerificado = false,
                DebeCambiarPassword = false,
                Activo = true,
                IntentosFallidos = 0,
                UltimoAccesoEn = _timeProvider.GetUtcNow()
            };

            CuentaUsuario created = await uow.Seguridad.AddCuentaAsync(cuenta, ct);

            await uow.Seguridad.AssignRolAsync(new UsuarioRol
            {
                UsuarioId = created.Id,
                RolId = rolPaciente.Id,
                AsignadoPor = created.Id
            }, ct);

            await uow.Pacientes.AddPacienteAsync(new Paciente
            {
                UsuarioId = created.Id,
                Nombres = nombres,
                Apellidos = apellidos,
                DocumentoIdentidad = documento,
                FechaNacimiento = request.FechaNacimiento,
                Telefono = telefono,
                Email = email,
                EsMenor = false,
                Activo = true,
                CreatedBy = created.Id
            }, ct);

            return created;
        }, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Insert,
                EsquemaOrigen: "seguridad",
                Entidad: "cuentas_usuario",
                RegistroId: nuevaCuenta.Id.ToString(),
                Descripcion: "Registro de nueva cuenta de paciente con hashing Argon2id."),
            auditContext with { UsuarioId = nuevaCuenta.Id, RolActivo = RolCodigo.Paciente.ToDbValue() },
            cancellationToken);

        return OperationResult.Ok(
            new AuthUserSession(
                UsuarioId: nuevaCuenta.Id,
                Email: nuevaCuenta.Email,
                NombreMostrar: nuevaCuenta.NombreMostrar,
                RolActivo: RolCodigo.Paciente,
                RolesAsignados: [RolCodigo.Paciente],
                IdiomaPreferido: idioma));
    }

    public async Task<OperationResult<AuthUserSession>> SwitchActiveRoleAsync(
        Guid usuarioId,
        RolCodigo targetRole,
        AuditContext auditContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(auditContext);

        await using IUnitOfWork uow = await _unitOfWorkFactory.CreateAsync(cancellationToken);
        CuentaUsuario? cuenta = await uow.Seguridad.GetCuentaByIdAsync(usuarioId, cancellationToken);

        if (cuenta is null || !cuenta.Activo)
        {
            return OperationResult.Fail<AuthUserSession>(
                "La cuenta no está disponible.",
                "AUTH_ACCOUNT_INACTIVE");
        }

        List<RolCodigo> assignedRoles = ExtractActiveRoles(cuenta);
        if (!assignedRoles.Contains(targetRole))
        {
            await _auditService.LogAsync(
                new AuditEntryRequest(
                    Accion: AccionAuditoria.Otro,
                    EsquemaOrigen: "seguridad",
                    Entidad: "usuario_roles",
                    RegistroId: cuenta.Id.ToString(),
                    Descripcion: $"Cambio de rol activo denegado hacia '{targetRole.ToDbValue()}'."),
                auditContext with { UsuarioId = cuenta.Id },
                cancellationToken);

            return OperationResult.Fail<AuthUserSession>(
                "No tiene asignado el rol solicitado.",
                "AUTH_ROLE_NOT_ASSIGNED");
        }

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.CambioEstado,
                EsquemaOrigen: "seguridad",
                Entidad: "usuario_roles",
                RegistroId: cuenta.Id.ToString(),
                ColumnasModificadas: "active_role",
                Descripcion: $"Cambio de rol activo a '{targetRole.ToDbValue()}'."),
            auditContext with { UsuarioId = cuenta.Id, RolActivo = targetRole.ToDbValue() },
            cancellationToken);

        return OperationResult.Ok(
            new AuthUserSession(
                UsuarioId: cuenta.Id,
                Email: cuenta.Email,
                NombreMostrar: cuenta.NombreMostrar,
                RolActivo: targetRole,
                RolesAsignados: assignedRoles,
                IdiomaPreferido: SupportedCultures.NormalizeOrDefault(cuenta.IdiomaPreferido)));
    }

    public async Task<OperationResult> UpdatePreferredLanguageAsync(
        Guid usuarioId,
        string cultureCode,
        AuditContext auditContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(auditContext);

        if (!SupportedCultures.IsSupported(cultureCode))
        {
            return OperationResult.Fail("Idioma no soportado.", "CULTURE_UNSUPPORTED");
        }

        string normalized = SupportedCultures.NormalizeOrDefault(cultureCode);

        await using IUnitOfWork uow = await _unitOfWorkFactory.CreateAsync(cancellationToken);
        CuentaUsuario? cuenta = await uow.Seguridad.GetCuentaByIdAsync(usuarioId, cancellationToken);
        if (cuenta is null || !cuenta.Activo)
        {
            return OperationResult.Fail("La cuenta no está disponible.", "AUTH_ACCOUNT_INACTIVE");
        }

        if (!string.Equals(cuenta.IdiomaPreferido, normalized, StringComparison.Ordinal))
        {
            cuenta.IdiomaPreferido = normalized;
            cuenta.UpdatedBy = usuarioId;
            await uow.Seguridad.UpdateCuentaAsync(cuenta, cancellationToken);

            await _auditService.LogAsync(
                new AuditEntryRequest(
                    Accion: AccionAuditoria.Update,
                    EsquemaOrigen: "seguridad",
                    Entidad: "cuentas_usuario",
                    RegistroId: cuenta.Id.ToString(),
                    ColumnasModificadas: "idioma_preferido",
                    Descripcion: $"Actualización de idioma preferido a '{normalized}'."),
                auditContext with { UsuarioId = usuarioId },
                cancellationToken);
        }

        return OperationResult.Ok();
    }

    public async Task LogoutAsync(
        Guid usuarioId,
        string? activeRole,
        AuditContext auditContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(auditContext);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Logout,
                EsquemaOrigen: "seguridad",
                Entidad: "cuentas_usuario",
                RegistroId: usuarioId.ToString(),
                Descripcion: "Cierre de sesión de usuario."),
            auditContext with { UsuarioId = usuarioId, RolActivo = activeRole },
            cancellationToken);
    }

    private static List<RolCodigo> ExtractActiveRoles(CuentaUsuario cuenta) =>
        cuenta.UsuarioRoles
            .Where(ur => ur.Rol is not null && ur.Rol.Activo)
            .Select(ur => ur.Rol!.Codigo)
            .Distinct()
            .OrderBy(code => Array.IndexOf(RolePriorityOrder, code))
            .ToList();

    private static RolCodigo ResolveInitialRole(List<RolCodigo> assignedRoles, RolCodigo? preferredRole)
    {
        if (preferredRole.HasValue && assignedRoles.Contains(preferredRole.Value))
        {
            return preferredRole.Value;
        }

        return assignedRoles[0];
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        try
        {
            var address = new MailAddress(email);
            return string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static int CalculateAge(DateOnly birthDate, DateOnly today)
    {
        int age = today.Year - birthDate.Year;
        if (birthDate > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }
}
