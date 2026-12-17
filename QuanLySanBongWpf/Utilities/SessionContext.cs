using System;
using QuanLySanBongWpf.Models;

namespace QuanLySanBongWpf.Utilities
{
    public static class SessionContext
    {
        public static TaiKhoan CurrentUser { get; set; }
        public static bool IsLoggedIn => CurrentUser != null;
        public static bool IsQuanLy =>
            CurrentUser != null &&
            string.Equals(CurrentUser.VaiTro, "Quản lý", StringComparison.OrdinalIgnoreCase);

        public static void Clear() => CurrentUser = null;
    }
}
