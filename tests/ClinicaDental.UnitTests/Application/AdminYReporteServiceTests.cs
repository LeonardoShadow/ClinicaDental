using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Common;
using ClinicaDental.Application.Services.Admin;
using ClinicaDental.Application.Services.Reportes;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;
using NSubstitute;

namespace ClinicaDental.UnitTests.Application;

public sealed class AdminYReporteServiceTests
{
    [Fact]
    public async Task AdminService_PacienteIntentaAcceder_Caso11_AccesoDenegado()
    {
        var paciente = new ActorContexto(Guid.NewGuid(), RolCodigo.Paciente.ToDbValue());
        var factory = Substitute.For<IUnitOfWorkFactory>();
        var audit = Substitute.For<IAuditService>();
        var service = new AdminService(factory, audit);

        var ex = await Assert.ThrowsAsync<DomainException>(() => service.ObtenerUsuariosAsync(paciente));
        Assert.Equal("ACCESO_DENEGADO", ex.CodigoError);
    }

    [Fact]
    public async Task AdminService_AsignarPermisoClinicoAAdmin_BloqueadoPorRN08()
    {
        var admin = new ActorContexto(Guid.NewGuid(), RolCodigo.Administrador.ToDbValue());
        var uow = Substitute.For<IUnitOfWork>();
        var segRepo = Substitute.For<ISeguridadRepository>();
        uow.Seguridad.Returns(segRepo);

        segRepo.GetRolesActivosAsync(Arg.Any<CancellationToken>())
            .Returns([new Rol { Id = 1, Codigo = RolCodigo.Administrador, Nombre = "Administrador", Activo = true }]);
        segRepo.GetPermisosActivosAsync(Arg.Any<CancellationToken>())
            .Returns([new Permiso { Id = 10, Codigo = "CLINICO_VER", Modulo = ModuloPermiso.Clinico, Activo = true }]);

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();

        var service = new AdminService(factory, audit);

        var ex = await Assert.ThrowsAsync<AccesoClinicoDenegadoException>(() =>
            service.AsignarPermisoARolAsync(1, 10, admin));

        Assert.Contains("RN-08", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReporteService_PacienteIntentaVerReportes_Caso11_AccesoDenegado()
    {
        var paciente = new ActorContexto(Guid.NewGuid(), RolCodigo.Paciente.ToDbValue());
        var factory = Substitute.For<IUnitOfWorkFactory>();
        var audit = Substitute.For<IAuditService>();
        var service = new ReporteService(factory, audit);

        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            service.ObtenerReporte04IngresosAsync(null, null, null, paciente));

        Assert.Equal("ACCESO_DENEGADO", ex.CodigoError);
    }

    [Fact]
    public async Task ReporteService_AdminIntentaConsultarReporte09Clinico_BloqueadoPorRN08()
    {
        var admin = new ActorContexto(Guid.NewGuid(), RolCodigo.Administrador.ToDbValue());
        var factory = Substitute.For<IUnitOfWorkFactory>();
        var audit = Substitute.For<IAuditService>();
        var service = new ReporteService(factory, audit);

        var ex = await Assert.ThrowsAsync<AccesoClinicoDenegadoException>(() =>
            service.ObtenerReporte09HistorialClinicoAsync(Guid.NewGuid(), admin));

        Assert.Contains("RN-08", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReporteService_AdminConsultaReporte04Ingresos_Caso13_RetornaFilas()
    {
        var admin = new ActorContexto(Guid.NewGuid(), RolCodigo.Administrador.ToDbValue());
        var uow = Substitute.For<IUnitOfWork>();
        var repRepo = Substitute.For<IReporteRepository>();
        uow.Reportes.Returns(repRepo);

        repRepo.GetReporte04IngresosPeriodoAsync(null, null, null, Arg.Any<CancellationToken>())
            .Returns([
                new Reporte04IngresosPeriodoRow
                {
                    FechaLocal = new DateOnly(2026, 12, 19),
                    PeriodoMes = new DateOnly(2026, 12, 1),
                    MetodoPago = "QR",
                    Moneda = "BOB",
                    CantidadPagos = 2,
                    TotalIngresos = 530m
                }
            ]);

        var factory = Substitute.For<IUnitOfWorkFactory>();
        factory.CreateAsync(Arg.Any<CancellationToken>()).Returns(uow);
        var audit = Substitute.For<IAuditService>();

        var service = new ReporteService(factory, audit);
        var filas = await service.ObtenerReporte04IngresosAsync(null, null, null, admin);

        Assert.Single(filas);
        Assert.Equal(530m, filas[0].TotalIngresos);
    }
}
