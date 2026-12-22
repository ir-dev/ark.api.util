using System;
using System.Globalization;
using System.Security.Cryptography;

namespace ark.net.util
{
    /// <summary>
    /// PBKDF2-SHA256 password hashing.
    /// New hashes use the self-describing format <c>v2$&lt;iterations&gt;$&lt;base64 salt&gt;$&lt;base64 hash&gt;</c>.
    /// Hashes from versions up to 1.0.4.x (Base64 of salt + hash, 10,000 iterations) still verify;
    /// use <see cref="NeedsRehash"/> after a successful login to upgrade them.
    /// </summary>
    public static class PwdHasher
    {
        private const int SaltSize = 16; // 128 bits
        private const int HashSize = 32; // 256 bits
        private const int LegacyIterations = 10_000;
        private const int MaxIterations = 10_000_000; // guards against tampered hashes causing excessive CPU
        private const string FormatPrefix = "v2$";

        /// <summary>Iterations for new hashes (OWASP 2023 recommendation for PBKDF2-HMAC-SHA256).</summary>
        public const int Iterations = 600_000;

        public static string HashPassword(string password)
        {
            ArgumentNullException.ThrowIfNull(password);
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
            return string.Create(CultureInfo.InvariantCulture,
                $"{FormatPrefix}{Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}");
        }

        /// <summary>Returns true when the password matches. Malformed or empty hashes return false instead of throwing.</summary>
        public static bool VerifyPassword(string password, string hashedPassword)
        {
            if (password is null || string.IsNullOrEmpty(hashedPassword))
                return false;
            if (!TryParse(hashedPassword, out int iterations, out byte[] salt, out byte[] expected))
                return false;

            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }

        /// <summary>
        /// True when the stored hash uses the legacy format or fewer iterations than <see cref="Iterations"/>.
        /// Call after a successful <see cref="VerifyPassword"/> and store <see cref="HashPassword"/> of the same password.
        /// </summary>
        public static bool NeedsRehash(string hashedPassword)
        {
            if (string.IsNullOrEmpty(hashedPassword) || !hashedPassword.StartsWith(FormatPrefix, StringComparison.Ordinal))
                return true;
            return !TryParse(hashedPassword, out int iterations, out _, out _) || iterations < Iterations;
        }

        private static bool TryParse(string stored, out int iterations, out byte[] salt, out byte[] hash)
        {
            iterations = 0;
            salt = Array.Empty<byte>();
            hash = Array.Empty<byte>();
            try
            {
                if (stored.StartsWith(FormatPrefix, StringComparison.Ordinal))
                {
                    var parts = stored.Split('$');
                    if (parts.Length != 4
                        || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out iterations)
                        || iterations < 1 || iterations > MaxIterations)
                        return false;
                    salt = Convert.FromBase64String(parts[2]);
                    hash = Convert.FromBase64String(parts[3]);
                    return salt.Length >= 8 && hash.Length >= 16 && hash.Length <= 64;
                }

                // Legacy format: Base64(salt[16] + hash[32]), 10,000 iterations.
                byte[] bytes = Convert.FromBase64String(stored);
                if (bytes.Length != SaltSize + HashSize)
                    return false;
                iterations = LegacyIterations;
                salt = bytes.AsSpan(0, SaltSize).ToArray();
                hash = bytes.AsSpan(SaltSize, HashSize).ToArray();
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
