using System.Security.Cryptography;

namespace TAD.API.Security
{
    // Wraps PBKDF2 (Rfc2898DeriveBytes) so User_tbl never stores plain-text
    // passwords. Deliberately uses only classes already built into
    // .NET Framework so no extra NuGet package is required for this.
    public static class PasswordHasher
    {
        private const int SaltSize = 32;   // bytes
        private const int HashSize = 64;   // bytes
        private const int Iterations = 100_000;

        public static void CreateHash(string password, out byte[] hash, out byte[] salt)
        {
            using (var deriveBytes = new Rfc2898DeriveBytes(password, SaltSize, Iterations, HashAlgorithmName.SHA256))
            {
                salt = deriveBytes.Salt;
                hash = deriveBytes.GetBytes(HashSize);
            }
        }

        public static bool Verify(string password, byte[] hash, byte[] salt)
        {
            using (var deriveBytes = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
            {
                byte[] computedHash = deriveBytes.GetBytes(HashSize);
                return FixedTimeEquals(computedHash, hash);
            }
        }

        // Constant-time comparison to avoid leaking hash information via
        // response-timing side channels.
        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }
            return diff == 0;
        }
    }
}
