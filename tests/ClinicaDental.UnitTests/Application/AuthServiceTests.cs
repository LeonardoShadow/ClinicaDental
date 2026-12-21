using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Services.Security;
using ClinicaDental.Domain.Common;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Enums;
using NSubstitute;

namespace ClinicaDental.UnitTests.Application;

public sealed class AuthServiceTests
{
    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset CurrentUtcNow { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => CurrentUtcNow;
    }

    private static CuentaUsuario CreateOscarAccount(short failedAttempts = 0, DateTimeOffset? lockedUntil = null)
    {
        Guid id = Guid.Parse("10000000-0000-4000-8000-000000000001");
        var cuenta = new CuentaUsuario
        {
            Id = id,
            Email = "oscar.cavero@clinicadental.bo",
            PasswordHash = "$argon2id$v=19$m=65536,t=3,p=1$salt$hash",
            NombreMostrar = "Dr. Oscar Cavero",
            IdiomaPreferido = "es",
            Activo = true,
            IntentosFallidos = failedAttempts,
            BloqueadoHasta = lockedUntil
        };
        cuenta.UsuarioRoles.Add(new UsuarioRol
        {
            UsuarioId = id,
            RolId = 3,
            Rol = new Rol { Id = 3, Codigo = RolCodigo.Odontologo, Nombre = "Odontólogo", Activo = true, PermiteAccesoClinico = true }
        });
        cuenta.UsuarioRoles.Add(new UsuarioRol
        {
            UsuarioId = id,
            RolId = 4,
            Rol = new Rol { Id = 4, Codigo = RolCodigo.Administrador, Nombre = "Administrador", Activo = true, PermiteAccesoClinico = false }
        });
        return cuenta;
    }

    [Fact]
    public async Task LoginAsync_ExitosoConRehashTransparente_ReseteaIntentosYAuditaLoginOk()
    {
        CuentaUsuario oscar = CreateOscarAccount(failedAttempts: 2);
        ISeguridadRepository seguridad = Substitute.For<ISeguridadRepository>();
        seguridad.GetCuentaByEmailAsync("oscar.cavero@clinicadental.bo", Arg.Any<CancellationToken>())
            .Returns(oscar);

        IUnitOfWork uow = Substitute.For<IUnitOfWork>();
        uow.Seguridad.Returns(seguridad);
        IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);

        IPasswordHashingService hasher = Substitute.For<IPasswordHashingService>();
        hasher.VerifyPassword("Clinica2026!", oscar.PasswordHash).Returns(true);
        hasher.NeedsRehash(oscar.PasswordHash).Returns(true);
        hasher.HashPassword("Clinica2026!").Returns("$argon2id$v=19$m=65536,t=3,p=1$new$hash");

        IAuditService audit = Substitute.For<IAuditService>();
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 12, 19, 20, 0, 0, TimeSpan.Zero));
        var service = new AuthService(factory, hasher, audit, clock);

        OperationResult<AuthUserSession> result = await service.LoginAsync(
            new LoginRequest("OSCAR.CAVERO@CLINICADENTAL.BO", "Clinica2026!"),
            new AuditContext(IpOrigen: "127.0.0.1"));

        Assert.True(result.Exitoso);
        Assert.NotNull(result.Valor);
        Assert.Equal(RolCodigo.Odontologo, result.Valor.RolActivo);
        Assert.Equal(2, result.Valor.RolesAsignados.Count);
        Assert.Equal(0, oscar.IntentosFallidos);
        Assert.Null(oscar.BloqueadoHasta);
        Assert.Equal("$argon2id$v=19$m=65536,t=3,p=1$new$hash", oscar.PasswordHash);

        await seguridad.Received(1).UpdateCuentaAsync(oscar, Arg.Any<CancellationToken>());
        await audit.Received(1).LogAsync(
            Arg.Is<AuditEntryRequest>(e => e.Accion == AccionAuditoria.LoginOk && e.EsquemaOrigen == "seguridad"),
            Arg.Is<AuditContext>(c => c.RolActivo == "ODONTOLOGO"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoginAsync_QuintoIntentoFallido_BloqueaCuenta15MinutosYAuditaLoginFail()
    {
        CuentaUsuario oscar = CreateOscarAccount(failedAttempts: 4);
        ISeguridadRepository seguridad = Substitute.For<ISeguridadRepository>();
        seguridad.GetCuentaByEmailAsync("oscar.cavero@clinicadental.bo", Arg.Any<CancellationToken>())
            .Returns(oscar);

        IUnitOfWork uow = Substitute.For<IUnitOfWork>();
        uow.Seguridad.Returns(seguridad);
        IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);

        IPasswordHashingService hasher = Substitute.For<IPasswordHashingService>();
        hasher.VerifyPassword("wrong", oscar.PasswordHash).Returns(false);

        IAuditService audit = Substitute.For<IAuditService>();
        DateTimeOffset now = new(2026, 12, 19, 20, 0, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(now);
        var service = new AuthService(factory, hasher, audit, clock);

        OperationResult<AuthUserSession> result = await service.LoginAsync(
            new LoginRequest("oscar.cavero@clinicadental.bo", "wrong"),
            new AuditContext());

        Assert.False(result.Exitoso);
        Assert.Equal("AUTH_LOCKED", result.CodigoError);
        Assert.Equal(5, oscar.IntentosFallidos);
        Assert.Equal(now.Add(AuthService.LockoutDuration), oscar.BloqueadoHasta);

        await audit.Received(1).LogAsync(
            Arg.Is<AuditEntryRequest>(e => e.Accion == AccionAuditoria.LoginFail),
            Arg.Any<AuditContext>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SwitchActiveRoleAsync_ValidaRolesAsignadosEnBaseDeDatos()
    {
        CuentaUsuario oscar = CreateOscarAccount();
        ISeguridadRepository seguridad = Substitute.For<ISeguridadRepository>();
        seguridad.GetCuentaByIdAsync(oscar.Id, Arg.Any<CancellationToken>()).Returns(oscar);

        IUnitOfWork uow = Substitute.For<IUnitOfWork>();
        uow.Seguridad.Returns(seguridad);
        IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);

        IPasswordHashingService hasher = Substitute.For<IPasswordHashingService>();
        IAuditService audit = Substitute.For<IAuditService>();
        var service = new AuthService(factory, hasher, audit);

        OperationResult<AuthUserSession> ok = await service.SwitchActiveRoleAsync(
            oscar.Id,
            RolCodigo.Administrador,
            new AuditContext(UsuarioId: oscar.Id, RolActivo: "ODONTOLOGO"));

        Assert.True(ok.Exitoso);
        Assert.Equal(RolCodigo.Administrador, ok.Valor!.RolActivo);

        OperationResult<AuthUserSession> denied = await service.SwitchActiveRoleAsync(
            oscar.Id,
            RolCodigo.Secretaria,
            new AuditContext(UsuarioId: oscar.Id, RolActivo: "ADMINISTRADOR"));

        Assert.False(denied.Exitoso);
        Assert.Equal("AUTH_ROLE_NOT_ASSIGNED", denied.CodigoError);
    }

    [Fact]
    public async Task RegisterPacienteAsync_MenorDeEdad_EsRechazadoPorRn06()
    {
        IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
        IPasswordHashingService hasher = Substitute.For<IPasswordHashingService>();
        IAuditService audit = Substitute.For<IAuditService>();
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 12, 19, 20, 0, 0, TimeSpan.Zero));
        var service = new AuthService(factory, hasher, audit, clock);

        OperationResult<AuthUserSession> result = await service.RegisterPacienteAsync(
            new RegisterPacienteRequest(
                Email: "nino@ejemplo.bo",
                Password: "Password123!",
                Nombres: "Mateo",
                Apellidos: "López",
                FechaNacimiento: new DateOnly(2016, 5, 10)),
            new AuditContext());

        Assert.False(result.Exitoso);
        Assert.Equal("AUTH_MINOR_REQUIRES_TUTOR", result.CodigoError);
    }

    [Fact]
    public async Task UpdatePreferredLanguageAsync_RechazaIdiomaNoSoportado()
    {
        IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
        IPasswordHashingService hasher = Substitute.For<IPasswordHashingService>();
        IAuditService audit = Substitute.For<IAuditService>();
        var service = new AuthService(factory, hasher, audit);

        OperationResult result = await service.UpdatePreferredLanguageAsync(
            Guid.NewGuid(),
            "fr",
            new AuditContext());

        Assert.False(result.Exitoso);
        Assert.Equal("CULTURE_UNSUPPORTED", result.CodigoError);
    }
}
