using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;

namespace ClinicaDental.IntegrationTests.Infrastructure;

[Collection(PostgresFixtureDefinition.Name)]
public sealed class SeguridadInfrastructureTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task LeerCatalogoSeguridadSemilla_Retorna4Roles16PermisosY8Cuentas()
    {
        IReadOnlyList<Rol> roles = await fixture.Seguridad.GetRolesActivosAsync();
        IReadOnlyList<Permiso> permisos = await fixture.Seguridad.GetPermisosActivosAsync();
        IReadOnlyList<CuentaUsuario> cuentas = await fixture.Seguridad.GetCuentasActivasAsync();

        Assert.Equal(4, roles.Count);
        Assert.Equal(16, permisos.Count);
        Assert.True(cuentas.Count >= 8);

        Rol adminRol = Assert.Single(roles, r => r.Codigo == RolCodigo.Administrador);
        Assert.False(adminRol.PermiteAccesoClinico);

        IReadOnlyList<Permiso> permisosAdmin = await fixture.Seguridad.GetPermisosPorRolAsync(adminRol.Id);
        Assert.DoesNotContain(permisosAdmin, p => p.Modulo == ModuloPermiso.Clinico);
    }

    [Fact]
    public async Task GetCuentaByEmailAsync_EsCaseInsensitiveYCargaDobleRolOscarCavero()
    {
        CuentaUsuario? oscar = await fixture.Seguridad.GetCuentaByEmailAsync("OSCAR.CAVERO@CLINICADENTAL.BO");

        Assert.NotNull(oscar);
        Assert.Equal("es", oscar.IdiomaPreferido);
        var codigosRol = oscar.UsuarioRoles.Select(ur => ur.Rol!.Codigo).ToHashSet();
        Assert.Contains(RolCodigo.Odontologo, codigosRol);
        Assert.Contains(RolCodigo.Administrador, codigosRol);
    }

    [Fact]
    public async Task Rn08_AsignarPermisoClinicoAAdministrador_LanzaReglaNegocioRn08()
    {
        IReadOnlyList<Rol> roles = await fixture.Seguridad.GetRolesActivosAsync();
        IReadOnlyList<Permiso> permisos = await fixture.Seguridad.GetPermisosActivosAsync();

        short adminRolId = roles.Single(r => r.Codigo == RolCodigo.Administrador).Id;
        short clinicoPermisoId = permisos.First(p => p.Modulo == ModuloPermiso.Clinico).Id;

        ReglaNegocioException ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            fixture.RunRolledBackAsync(async (uow, ct) =>
            {
                await uow.Seguridad.AddRolPermisoAsync(new RolPermiso
                {
                    RolId = adminRolId,
                    PermisoId = clinicoPermisoId
                }, ct);
            }));

        Assert.Equal("RN-08", ex.CodigoError);
    }

    [Fact]
    public async Task Rn13_AuditoriaClinicaConValoresNoNulos_EsRechazadaPorCheckSinFuga()
    {
        ReglaNegocioException ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            fixture.RunRolledBackAsync(async (uow, ct) =>
            {
                await uow.Seguridad.AddAuditoriaAsync(new BitacoraAuditoria
                {
                    Accion = AccionAuditoria.AccesoClinico,
                    EsquemaOrigen = "clinico",
                    Entidad = "expedientes_clinicos",
                    ValoresNuevos = "{\"alergias\":\"secreto\"}",
                    Descripcion = "Intento con fuga clínica"
                }, ct);
            }));

        Assert.Equal("RN-13", ex.CodigoError);
    }

    [Fact]
    public async Task Rn13_AuditoriaClinicaSinValoresSensibles_SeRegistraCorrectamente()
    {
        await fixture.RunRolledBackAsync(async (uow, ct) =>
        {
            BitacoraAuditoria saved = await uow.Seguridad.AddAuditoriaAsync(new BitacoraAuditoria
            {
                UsuarioId = Guid.Parse("10000000-0000-4000-8000-000000000001"),
                RolActivo = "ODONTOLOGO",
                Accion = AccionAuditoria.AccesoClinico,
                EsquemaOrigen = "clinico",
                Entidad = "expedientes_clinicos",
                RegistroId = "70000000-0000-4000-8000-000000000001",
                ValoresAnteriores = null,
                ValoresNuevos = null,
                Descripcion = "Consulta de historia clínica autorizada"
            }, ct);

            Assert.True(saved.Id > 0);
        });
    }
}
