using ClinicaDental.Infrastructure.Security;

namespace ClinicaDental.UnitTests.Infrastructure;

public sealed class Argon2idPasswordHasherTests
{
    private readonly Argon2idPasswordHasher _hasher = new();

    [Fact]
    public void HashPassword_GeneraFormatoPhcArgon2idV19ConParametrosOwasp()
    {
        string hash = _hasher.HashPassword("ClinicaDental2026!");

        Assert.StartsWith("$argon2id$v=19$m=65536,t=3,p=1$", hash, StringComparison.Ordinal);
        Assert.True(hash.Length <= 500);
        Assert.False(_hasher.NeedsRehash(hash));
    }

    [Fact]
    public void HashPassword_MismaClaveProduceHashesDistintosPorSaltAleatorio()
    {
        string hash1 = _hasher.HashPassword("ClaveSegura#2026");
        string hash2 = _hasher.HashPassword("ClaveSegura#2026");

        Assert.NotEqual(hash1, hash2);
        Assert.True(_hasher.VerifyPassword("ClaveSegura#2026", hash1));
        Assert.True(_hasher.VerifyPassword("ClaveSegura#2026", hash2));
    }

    [Fact]
    public void VerifyPassword_ClaveIncorrectaOPlaceholderBcrypt_RetornaFalse()
    {
        string hash = _hasher.HashPassword("Correcta!2026");

        Assert.False(_hasher.VerifyPassword("Incorrecta!2026", hash));
        Assert.False(_hasher.VerifyPassword(string.Empty, hash));
        Assert.False(_hasher.VerifyPassword("Correcta!2026", "$2a$11$DEMO.HASH.REEMPLAZAR.EN.APP.OSCAR.CAVERO.000001"));
        Assert.False(_hasher.VerifyPassword("Correcta!2026", "formato-invalido"));
    }

    [Fact]
    public void NeedsRehash_DetectaParametrosInferioresOAlgoritmoAnterior()
    {
        var weakerHasher = new Argon2idPasswordHasher(memoryCostKiB: 16384, timeCost: 2, parallelism: 1);
        string weakerHash = weakerHasher.HashPassword("Clinica2026!");

        Assert.True(_hasher.VerifyPassword("Clinica2026!", weakerHash));
        Assert.True(_hasher.NeedsRehash(weakerHash));
        Assert.True(_hasher.NeedsRehash("$2a$11$DEMO.HASH.REEMPLAZAR.EN.APP.OSCAR.CAVERO.000001"));
        Assert.True(_hasher.NeedsRehash(string.Empty));
    }

    [Fact]
    public void HashPassword_ClaveVaciaOExcesiva_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => _hasher.HashPassword(string.Empty));
        Assert.Throws<ArgumentException>(() => _hasher.HashPassword(new string('A', Argon2idPasswordHasher.MaxPasswordLength + 1)));
    }
}
