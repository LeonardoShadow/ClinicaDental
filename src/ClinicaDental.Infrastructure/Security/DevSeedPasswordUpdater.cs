using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infrastructure.Security;

public sealed class DevSeedPasswordUpdater(
    IDbContextFactory<AppDbContext> contextFactory,
    IPasswordHashingService passwordHashingService) : IDevSeedPasswordUpdater
{
    public const string PlaceholderHashPrefix = "$2a$11$DEMO.HASH.";
    private const string Argon2idPrefix = "$argon2id$v=19$";

    private readonly IDbContextFactory<AppDbContext> _contextFactory =
        contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));

    private readonly IPasswordHashingService _passwordHashingService =
        passwordHashingService ?? throw new ArgumentNullException(nameof(passwordHashingService));

    public async Task<SeedPasswordUpdateResult> UpdatePlaceholderHashesAsync(
        string devSeedPassword,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(devSeedPassword);

        if (devSeedPassword.Length < 8)
        {
            throw new ArgumentException(
                "La contraseña de desarrollo debe tener al menos 8 caracteres.",
                nameof(devSeedPassword));
        }

        await using AppDbContext context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        List<CuentaUsuario> cuentas = await context.CuentasUsuario
            .Where(c => c.DeletedAt == null)
            .OrderBy(c => c.Email)
            .ToListAsync(cancellationToken);

        int updated = 0;
        int alreadyArgon2id = 0;

        foreach (CuentaUsuario cuenta in cuentas)
        {
            if (cuenta.PasswordHash.StartsWith(Argon2idPrefix, StringComparison.Ordinal))
            {
                alreadyArgon2id++;
                continue;
            }

            if (cuenta.PasswordHash.StartsWith(PlaceholderHashPrefix, StringComparison.Ordinal))
            {
                cuenta.PasswordHash = _passwordHashingService.HashPassword(devSeedPassword);
                updated++;
            }
        }

        if (updated > 0)
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        return new SeedPasswordUpdateResult(
            TotalEvaluated: cuentas.Count,
            UpdatedCount: updated,
            AlreadyArgon2idCount: alreadyArgon2id + updated);
    }
}
