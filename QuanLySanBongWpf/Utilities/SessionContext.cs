using System;
using QuanLySanBongWpf.Models;

namespace QuanLySanBongWpf.Utilities
{
    public static class SessionContext
    {
        public static TaiKhoan CurrentUser { get; set; }
        public static bool IsLoggedIn => CurrentUser != null;

        public static string RoleName => CurrentUser?.VaiTro ?? "";

        public static bool IsAdmin =>
            CurrentUser != null &&
            string.Equals(CurrentUser.VaiTro, "Admin", StringComparison.OrdinalIgnoreCase);

        public static bool IsQuanLy =>
            CurrentUser != null &&
            string.Equals(CurrentUser.VaiTro, "Quản lý", StringComparison.OrdinalIgnoreCase);

        public static bool IsNhanVien =>
            CurrentUser != null &&
            string.Equals(CurrentUser.VaiTro, "Nhân viên", StringComparison.OrdinalIgnoreCase);

        public static bool IsAdminOrQuanLy => IsAdmin || IsQuanLy;

        // Phân quyền chi tiết theo 3 cấp (Admin > Quản lý > Nhân viên)
        public static bool CanManageAccounts => IsAdmin;
        public static bool CanAccessTaiKhoanXml => IsAdmin;
        public static bool CanManageCatalog => IsAdminOrQuanLy;
        public static bool CanDeleteCustomer => IsAdminOrQuanLy;
        public static bool CanViewAnalytics => IsAdminOrQuanLy;
        public static bool CanViewRevenue => IsAdminOrQuanLy;
        public static bool CanImportXmlToSql => IsAdminOrQuanLy;
        public static bool CanEditXmlDom => IsAdminOrQuanLy;
        public static bool CanExportRevenueReport => IsAdminOrQuanLy;

        public static string RoleScopeDescription
        {
            get
            {
                if (IsAdmin)
                    return "Admin • Toàn quyền hệ thống (7/7 bảng XML gồm TaiKhoan, Quản trị TK, Nhập SQL, DOM CRUD)";
                if (IsQuanLy)
                    return "Quản lý • Vận hành, Danh mục, Thống kê & 6 bảng XML nghiệp vụ (Khóa quản trị TaiKhoan)";
                return "Nhân viên • Đặt sân, POS, Thêm/Sửa khách hàng & xem/kiểm định XML (Khóa TaiKhoan, Xóa danh mục, Doanh thu, Nhập SQL)";
            }
        }

        public static void Clear() => CurrentUser = null;
    }
}
