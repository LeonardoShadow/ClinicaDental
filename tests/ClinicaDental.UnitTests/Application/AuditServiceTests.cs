using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Services.Security;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Enums;
using NSubstitute;

namespace ClinicaDental.UnitTests.Application;

public sealed class AuditServiceTests
{
    [Fact]
    public async Task LogAsync_EsquemaClinico_AnulaValoresAnterioresYNuevosPorRn13()
    {
        ISeguridadRepository seguridad = Substitute.For<ISeguridadRepository>();
        IUnitOfWork uow = Substitute.For<IUnitOfWork>();
        uow.Seguridad.Returns(seguridad);

        IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);

        BitacoraAuditoria? captured = null;
        seguridad.AddAuditoriaAsync(Arg.Any<BitacoraAuditoria>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                captured = ci.Arg<BitacoraAuditoria>();
                captured.Id = 99;
                return captured;
            });

        var service = new AuditService(factory);
        Guid userId = Guid.NewGuid();
        Guid corrId = Guid.NewGuid();

        BitacoraAuditoria result = await service.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.AccesoClinico,
                EsquemaOrigen: "CLINICO",
                Entidad: "EXPEDIENTES_CLINICOS",
                RegistroId: "exp-1",
                ColumnasModificadas: "alergias",
                ValoresAnteriores: "{\"alergias\":\"ninguna\"}",
                ValoresNuevos: "{\"alergias\":\"penicilina\"}",
                Descripcion: "Actualización clínica"),
            new AuditContext(
                UsuarioId: userId,
                RolActivo: "odontologo",
                IpOrigen: "127.0.0.1",
                UserAgent: "UnitTest/1.0",
                CorrelacionId: corrId));

        Assert.NotNull(captured);
        Assert.Equal(99, result.Id);
        Assert.Equal("clinico", captured.EsquemaOrigen);
        Assert.Equal("expedientes_clinicos", captured.Entidad);
        Assert.Equal("ODONTOLOGO", captured.RolActivo);
        Assert.Equal(userId, captured.UsuarioId);
        Assert.Equal(corrId, captured.CorrelacionId);
        Assert.Null(captured.ValoresAnteriores);
        Assert.Null(captured.ValoresNuevos);
    }

    [Fact]
    public async Task LogAsync_EsquemaNoClinico_ConservaValoresYAuditaMetadatos()
    {
        ISeguridadRepository seguridad = Substitute.For<ISeguridadRepository>();
        IUnitOfWork uow = Substitute.For<IUnitOfWork>();
        uow.Seguridad.Returns(seguridad);

        IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);

        BitacoraAuditoria? captured = null;
        seguridad.AddAuditoriaAsync(Arg.Any<BitacoraAuditoria>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                captured = ci.Arg<BitacoraAuditoria>();
                return captured;
            });

        var service = new AuditService(factory);

        await service.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Update,
                EsquemaOrigen: "operacion",
                Entidad: "citas",
                RegistroId: "cita-1",
                ValoresAnteriores: "{\"estado\":\"PENDIENTE\"}",
                ValoresNuevos: "{\"estado\":\"CONFIRMADA\"}"),
            new AuditContext(Guid.NewGuid(), "SECRETARIA", "10.0.0.5", "Browser"));

        Assert.NotNull(captured);
        Assert.Equal("{\"estado\":\"PENDIENTE\"}", captured.ValoresAnteriores);
        Assert.Equal("{\"estado\":\"CONFIRMADA\"}", captured.ValoresNuevos);
        Assert.Equal("10.0.0.5", captured.IpOrigen);
        Assert.NotNull(captured.CorrelacionId);
    }

    [Fact]
    public async Task LogAsync_EsquemaInvalido_LanzaArgumentException()
    {
        IUnitOfWorkFactory factory = Substitute.For<IUnitOfWorkFactory>();
        var service = new AuditService(factory);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.LogAsync(
                new AuditEntryRequest(AccionAuditoria.Otro, "public", "tabla"),
                new AuditContext()));
    }
}
