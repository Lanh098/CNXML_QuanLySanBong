using System;
using System.Data;
using System.Data.SqlClient;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.DataAccess
{
    public class TaiKhoanDal
    {
        public TaiKhoan DangNhap(string tenDangNhap, string matKhauThuong)
        {
            string sql = @"
                SELECT MaTaiKhoan, TenDangNhap, MatKhau, HoTen, SoDienThoai, Email, VaiTro, TrangThai
                FROM dbo.TaiKhoan
                WHERE TenDangNhap = @TenDangNhap";

            DataTable dt = DbHelper.ExecuteQuery(sql, new SqlParameter("@TenDangNhap", tenDangNhap.Trim()));
            if (dt.Rows.Count == 0) return null;

            DataRow r = dt.Rows[0];
            string storedPassword = r["MatKhau"].ToString();
            if (!SecurityHelper.VerifyPassword(matKhauThuong, storedPassword)) return null;

            return new TaiKhoan
            {
                MaTaiKhoan = Convert.ToInt32(r["MaTaiKhoan"]),
                TenDangNhap = r["TenDangNhap"].ToString(),
                MatKhau = storedPassword,
                HoTen = r["HoTen"].ToString(),
                SoDienThoai = r["SoDienThoai"] == DBNull.Value ? "" : r["SoDienThoai"].ToString(),
                Email = r["Email"] == DBNull.Value ? "" : r["Email"].ToString(),
                VaiTro = r["VaiTro"].ToString(),
                TrangThai = r["TrangThai"].ToString()
            };
        }

        public DataTable GetAll() => DbHelper.ExecuteQuery(@"
            SELECT MaTaiKhoan, TenDangNhap, HoTen, SoDienThoai, Email, VaiTro, TrangThai
            FROM dbo.TaiKhoan ORDER BY MaTaiKhoan");

        public int Them(TaiKhoan tk, string matKhauThuong)
        {
            string sql = @"
                INSERT INTO dbo.TaiKhoan (TenDangNhap, MatKhau, HoTen, SoDienThoai, Email, VaiTro, TrangThai)
                VALUES (@TenDangNhap, @MatKhau, @HoTen, @SoDienThoai, @Email, @VaiTro, @TrangThai);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            object id = DbHelper.ExecuteScalar(sql,
                new SqlParameter("@TenDangNhap", tk.TenDangNhap.Trim()),
                new SqlParameter("@MatKhau", SecurityHelper.NormalizePassword(matKhauThuong)),
                new SqlParameter("@HoTen", tk.HoTen.Trim()),
                new SqlParameter("@SoDienThoai", (object)(string.IsNullOrWhiteSpace(tk.SoDienThoai) ? null : tk.SoDienThoai.Trim()) ?? DBNull.Value),
                new SqlParameter("@Email", (object)(string.IsNullOrWhiteSpace(tk.Email) ? null : tk.Email.Trim()) ?? DBNull.Value),
                new SqlParameter("@VaiTro", tk.VaiTro),
                new SqlParameter("@TrangThai", tk.TrangThai));
            return Convert.ToInt32(id);
        }

        public int CapNhat(TaiKhoan tk, string matKhauMoi = null)
        {
            if (string.IsNullOrWhiteSpace(matKhauMoi))
            {
                return DbHelper.ExecuteNonQuery(@"
                    UPDATE dbo.TaiKhoan
                    SET HoTen=@HoTen, SoDienThoai=@SoDienThoai, Email=@Email, VaiTro=@VaiTro, TrangThai=@TrangThai
                    WHERE MaTaiKhoan=@MaTaiKhoan",
                    new SqlParameter("@HoTen", tk.HoTen.Trim()),
                    new SqlParameter("@SoDienThoai", (object)(string.IsNullOrWhiteSpace(tk.SoDienThoai) ? null : tk.SoDienThoai.Trim()) ?? DBNull.Value),
                    new SqlParameter("@Email", (object)(string.IsNullOrWhiteSpace(tk.Email) ? null : tk.Email.Trim()) ?? DBNull.Value),
                    new SqlParameter("@VaiTro", tk.VaiTro),
                    new SqlParameter("@TrangThai", tk.TrangThai),
                    new SqlParameter("@MaTaiKhoan", tk.MaTaiKhoan));
            }
            return DbHelper.ExecuteNonQuery(@"
                UPDATE dbo.TaiKhoan
                SET HoTen=@HoTen, MatKhau=@MatKhau, SoDienThoai=@SoDienThoai, Email=@Email, VaiTro=@VaiTro, TrangThai=@TrangThai
                WHERE MaTaiKhoan=@MaTaiKhoan",
                new SqlParameter("@HoTen", tk.HoTen.Trim()),
                new SqlParameter("@MatKhau", SecurityHelper.NormalizePassword(matKhauMoi)),
                new SqlParameter("@SoDienThoai", (object)(string.IsNullOrWhiteSpace(tk.SoDienThoai) ? null : tk.SoDienThoai.Trim()) ?? DBNull.Value),
                new SqlParameter("@Email", (object)(string.IsNullOrWhiteSpace(tk.Email) ? null : tk.Email.Trim()) ?? DBNull.Value),
                new SqlParameter("@VaiTro", tk.VaiTro),
                new SqlParameter("@TrangThai", tk.TrangThai),
                new SqlParameter("@MaTaiKhoan", tk.MaTaiKhoan));
        }

        public int Xoa(int maTaiKhoan)
        {
            int used = Convert.ToInt32(DbHelper.ExecuteScalar(@"
                SELECT (SELECT COUNT(*) FROM dbo.PhieuDatSan WHERE MaTaiKhoan=@Id)
                     + (SELECT COUNT(*) FROM dbo.HoaDon WHERE MaTaiKhoan=@Id)", new SqlParameter("@Id", maTaiKhoan)));
            if (used > 0)
                throw new InvalidOperationException("Không thể xóa tài khoản đã lập phiếu đặt sân hoặc hóa đơn. Hãy chuyển sang 'Tạm khóa'.");
            return DbHelper.ExecuteNonQuery("DELETE FROM dbo.TaiKhoan WHERE MaTaiKhoan=@Id", new SqlParameter("@Id", maTaiKhoan));
        }
    }
}
