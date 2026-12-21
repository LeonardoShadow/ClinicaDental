using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ClinicaDental.Application.Abstractions.Security;
using Isopoh.Cryptography.Argon2;
using Isopoh.Cryptography.SecureArray;

namespace ClinicaDental.Infrastructure.Security;

public sealed class Argon2idPasswordHasher : IPasswordHashingService
{
    public const int DefaultMemoryCostKiB = 65536;
    public const int DefaultTimeCost = 3;
    public const int DefaultParallelism = 1;
    public const int DefaultSaltLengthBytes = 16;
    public const int DefaultHashLengthBytes = 32;
    public const int MaxPasswordLength = 256;

    private const string Argon2idPrefix = "$argon2id$";

    private readonly int _memoryCostKiB;
    private readonly int _timeCost;
    private readonly int _parallelism;
    private readonly int _saltLengthBytes;
    private readonly int _hashLengthBytes;

    public Argon2idPasswordHasher(
        int memoryCostKiB = DefaultMemoryCostKiB,
        int timeCost = DefaultTimeCost,
        int parallelism = DefaultParallelism,
        int saltLengthBytes = DefaultSaltLengthBytes,
        int hashLengthBytes = DefaultHashLengthBytes)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(memoryCostKiB, 8192);
        ArgumentOutOfRangeException.ThrowIfLessThan(timeCost, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(parallelism, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(saltLengthBytes, 16);
        ArgumentOutOfRangeException.ThrowIfLessThan(hashLengthBytes, 32);

        _memoryCostKiB = memoryCostKiB;
        _timeCost = timeCost;
        _parallelism = parallelism;
        _saltLengthBytes = saltLengthBytes;
        _hashLengthBytes = hashLengthBytes;
    }

    public string HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        if (password.Length > MaxPasswordLength)
        {
            throw new ArgumentException(
                $"La contraseña excede la longitud máxima permitida de {MaxPasswordLength} caracteres.",
                nameof(password));
        }

        byte[] salt = RandomNumberGenerator.GetBytes(_saltLengthBytes);
        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);

        try
        {
            var config = new Argon2Config
            {
                Type = Argon2Type.HybridAddressing,
                Version = Argon2Version.Nineteen,
                MemoryCost = _memoryCostKiB,
                TimeCost = _timeCost,
                Lanes = _parallelism,
                Threads = _parallelism,
                Salt = salt,
                HashLength = _hashLengthBytes,
                Password = passwordBytes
            };

            using var argon2 = new Argon2(config);
            using SecureArray<byte> hash = argon2.Hash();
            return config.EncodeString(hash.Buffer);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
            CryptographicOperations.ZeroMemory(salt);
        }
    }

    public bool VerifyPassword(string password, string encodedHash)
    {
        if (string.IsNullOrEmpty(password)
            || password.Length > MaxPasswordLength
            || string.IsNullOrWhiteSpace(encodedHash)
            || !encodedHash.StartsWith(Argon2idPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);

        try
        {
            var decodedConfig = new Argon2Config();
            if (!decodedConfig.DecodeString(encodedHash, out SecureArray<byte>? expectedHash)
                || expectedHash is null)
            {
                return false;
            }

            using (expectedHash)
            {
                if (decodedConfig.Type != Argon2Type.HybridAddressing
                    || decodedConfig.Version != Argon2Version.Nineteen
                    || expectedHash.Buffer.Length == 0)
                {
                    return false;
                }

                decodedConfig.Password = passwordBytes;
                decodedConfig.HashLength = expectedHash.Buffer.Length;
                decodedConfig.Threads = Math.Max(1, decodedConfig.Lanes);

                using var argon2 = new Argon2(decodedConfig);
                using SecureArray<byte> computedHash = argon2.Hash();

                return CryptographicOperations.FixedTimeEquals(
                    expectedHash.Buffer,
                    computedHash.Buffer);
            }
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
        }
    }

    public bool NeedsRehash(string encodedHash)
    {
        if (string.IsNullOrWhiteSpace(encodedHash)
            || !encodedHash.StartsWith(Argon2idPrefix, StringComparison.Ordinal))
        {
            return true;
        }

        // Formato PHC esperado: $argon2id$v=19$m=65536,t=3,p=1$<salt>$<hash>
        string[] parts = encodedHash.Split('$', StringSplitOptions.None);
        if (parts.Length != 6
            || !string.Equals(parts[1], "argon2id", StringComparison.Ordinal)
            || !string.Equals(parts[2], "v=19", StringComparison.Ordinal))
        {
            return true;
        }

        if (!TryParseParameters(parts[3], out int memoryCost, out int timeCost, out int parallelism))
        {
            return true;
        }

        if (memoryCost < _memoryCostKiB
            || timeCost < _timeCost
            || parallelism != _parallelism)
        {
            return true;
        }

        int saltBytes = EstimateBase64UnpaddedByteLength(parts[4]);
        int hashBytes = EstimateBase64UnpaddedByteLength(parts[5]);

        return saltBytes < _saltLengthBytes || hashBytes < _hashLengthBytes;
    }

    private static bool TryParseParameters(
        string paramSegment,
        out int memoryCost,
        out int timeCost,
        out int parallelism)
    {
        memoryCost = 0;
        timeCost = 0;
        parallelism = 0;

        string[] pairs = paramSegment.Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (pairs.Length != 3)
        {
            return false;
        }

        bool hasM = false;
        bool hasT = false;
        bool hasP = false;

        foreach (string pair in pairs)
        {
            if (pair.StartsWith("m=", StringComparison.Ordinal)
                && int.TryParse(pair.AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out memoryCost))
            {
                hasM = true;
            }
            else if (pair.StartsWith("t=", StringComparison.Ordinal)
                && int.TryParse(pair.AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out timeCost))
            {
                hasT = true;
            }
            else if (pair.StartsWith("p=", StringComparison.Ordinal)
                && int.TryParse(pair.AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out parallelism))
            {
                hasP = true;
            }
            else
            {
                return false;
            }
        }

        return hasM && hasT && hasP;
    }

    private static int EstimateBase64UnpaddedByteLength(string unpaddedBase64)
    {
        if (string.IsNullOrWhiteSpace(unpaddedBase64))
        {
            return 0;
        }

        string trimmed = unpaddedBase64.TrimEnd('=');
        return (trimmed.Length * 3) / 4;
    }
}
