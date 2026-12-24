using System;
using System.Security.Cryptography;
using System.Text;

namespace QLBanHang.Backend.BUS.Security
{
    public static class PasswordHelper
    {
        public static string GenerateSalt()
        {
            byte[] bytes = new byte[32];
            RandomNumberGenerator.Fill(bytes);
            return BytesToHex(bytes);
        }

        public static string ComputeSha256Hash(string plainPassword, string salt)
        {
            string input = (plainPassword ?? string.Empty) + (salt ?? string.Empty);
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hashBytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                return BytesToHex(hashBytes);
            }
        }

        public static bool VerifyPassword(string plainPassword, string salt, string expectedHash)
        {
            if (string.IsNullOrEmpty(expectedHash)) return false;
            string actualHash = ComputeSha256Hash(plainPassword, salt);
            return string.Equals(actualHash, expectedHash.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static string BytesToHex(byte[] bytes)
        {
            StringBuilder sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++)
            {
                sb.Append(bytes[i].ToString("x2"));
            }
            return sb.ToString();
        }
    }
}
