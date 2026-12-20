using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.IntegrationTests.Infrastructure;

namespace ClinicaDental.IntegrationTests.Security;

[Collection(PostgresFixtureDefinition.Name)]
public sealed class DevSeedPasswordUpdaterIntegrationTests(PostgresTestFixture fixture)
{
    private static readonly Guid[] SeedAccountIds =
    [
        Guid.Parse("10000000-0000-4000-8000-000000000001"),
        Guid.Parse("10000000-0000-4000-8000-000000000002"),
        Guid.Parse("10000000-0000-4000-8000-000000000003"),
        Guid.Parse("10000000-0000-4000-8000-000000000004"),
        Guid.Parse("10000000-0000-4000-8000-000000000005"),
        Guid.Parse("10000000-0000-4000-8000-000000000006"),
        Guid.Parse("10000000-0000-4000-8000-000000000007"),
        Guid.Parse("10000000-0000-4000-8000-000000000008")
    ];

    [Fact]
    public async Task UpdatePlaceholderHashesAsync_MigraYVerificaLas8CuentasSemillaAArgon2idEsIdempotente()
    {
        SeedPasswordUpdateResult firstRun = await fixture.SeedPasswordUpdater.UpdatePlaceholderHashesAsync(
            fixture.DevSeedPassword);

        Assert.True(firstRun.TotalEvaluated >= 8);
        Assert.True(firstRun.AlreadyArgon2idCount >= 8);

        IReadOnlyList<CuentaUsuario> cuentas = await fixture.Seguridad.GetCuentasActivasAsync();
        List<CuentaUsuario> semilla = cuentas.Where(c => SeedAccountIds.Contains(c.Id)).ToList();

        Assert.Equal(8, semilla.Count);
        foreach (CuentaUsuario cuenta in semilla)
        {
            Assert.StartsWith("$argon2id$v=19$m=65536,t=3,p=1$", cuenta.PasswordHash, StringComparison.Ordinal);
            Assert.True(fixture.PasswordHasher.VerifyPassword(fixture.DevSeedPassword, cuenta.PasswordHash));
            Assert.False(fixture.PasswordHasher.NeedsRehash(cuenta.PasswordHash));
        }

        // Segunda ejecución debe ser 100% idempotente (0 hashes modificados).
        SeedPasswordUpdateResult secondRun = await fixture.SeedPasswordUpdater.UpdatePlaceholderHashesAsync(
            fixture.DevSeedPassword);

        Assert.Equal(0, secondRun.UpdatedCount);
        Assert.True(secondRun.AlreadyArgon2idCount >= 8);
    }
}
