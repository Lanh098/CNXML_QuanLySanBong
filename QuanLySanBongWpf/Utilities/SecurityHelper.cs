using System;

namespace QuanLySanBongWpf.Utilities
{
    public static class SecurityHelper
    {
        public static string NormalizePassword(string plainPassword)
        {
            return plainPassword == null ? string.Empty : plainPassword.Trim();
        }

        public static bool VerifyPassword(string plainPassword, string storedPassword)
        {
            if (string.IsNullOrEmpty(storedPassword)) return false;
            return string.Equals(NormalizePassword(plainPassword), storedPassword.Trim(), StringComparison.Ordinal);
        }
    }
}
