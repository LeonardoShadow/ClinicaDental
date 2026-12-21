namespace ClinicaDental.Application.Abstractions.Security;

public interface IPasswordHashingService
{
    /// <summary>
    /// Genera un hash criptográfico Argon2id en formato estándar PHC ($argon2id$v=19$m=...,t=...,p=...$salt$hash).
    /// </summary>
    string HashPassword(string password);

    /// <summary>
    /// Verifica una contraseña en texto plano contra un hash Argon2id en tiempo constante.
    /// </summary>
    bool VerifyPassword(string password, string encodedHash);

    /// <summary>
    /// Determina si un hash almacenado debe re-hashearse con los parámetros criptográficos vigentes.
    /// </summary>
    bool NeedsRehash(string encodedHash);
}
