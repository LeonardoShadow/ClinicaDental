namespace ClinicaDental.Application.Abstractions.Security;

public sealed record SeedPasswordUpdateResult(
    int TotalEvaluated,
    int UpdatedCount,
    int AlreadyArgon2idCount);

public interface IDevSeedPasswordUpdater
{
    /// <summary>
    /// Reemplaza únicamente hashes placeholder ($2a$11$DEMO.HASH...) de las cuentas semilla por hashes reales Argon2id.
    /// Solo debe ejecutarse en entorno Development o mediante invocación explícita de inicialización.
    /// </summary>
    Task<SeedPasswordUpdateResult> UpdatePlaceholderHashesAsync(
        string devSeedPassword,
        CancellationToken cancellationToken = default);
}
