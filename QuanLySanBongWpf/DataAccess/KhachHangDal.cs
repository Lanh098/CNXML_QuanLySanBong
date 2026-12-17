using System;
using System.Data;
using System.Data.SqlClient;
using QuanLySanBongWpf.Models;

namespace QuanLySanBongWpf.DataAccess
{
    public class KhachHangDal
    {
        public DataTable GetAll() => DbHelper.ExecuteQuery(@"
            SELECT MaKhachHang, HoTen, SoDienThoai, Email, DiaChi, NgayTao
            FROM dbo.KhachHang ORDER BY MaKhachHang");

        public DataTable TimKiem(string tuKhoa) => DbHelper.ExecuteQuery(@"
            SELECT MaKhachHang, HoTen, SoDienThoai, Email, DiaChi, NgayTao
            FROM dbo.KhachHang
            WHERE @TuKhoa = N'' OR HoTen LIKE N'%' + @TuKhoa + N'%' OR SoDienThoai LIKE '%' + @TuKhoa + '%' OR ISNULL(Email, N'') LIKE N'%' + @TuKhoa + N'%'
            ORDER BY MaKhachHang", new SqlParameter("@TuKhoa", (tuKhoa ?? "").Trim()));

        public int Them(KhachHang kh)
        {
            object id = DbHelper.ExecuteScalar(@"
                INSERT INTO dbo.KhachHang (HoTen, SoDienThoai, Email, DiaChi)
                VALUES (@HoTen, @SoDienThoai, @Email, @DiaChi);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new SqlParameter("@HoTen", kh.HoTen.Trim()),
                new SqlParameter("@SoDienThoai", kh.SoDienThoai.Trim()),
                new SqlParameter("@Email", (object)(string.IsNullOrWhiteSpace(kh.Email) ? null : kh.Email.Trim()) ?? DBNull.Value),
                new SqlParameter("@DiaChi", (object)(string.IsNullOrWhiteSpace(kh.DiaChi) ? null : kh.DiaChi.Trim()) ?? DBNull.Value));
            return Convert.ToInt32(id);
        }

        public int CapNhat(KhachHang kh) => DbHelper.ExecuteNonQuery(@"
            UPDATE dbo.KhachHang
            SET HoTen=@HoTen, SoDienThoai=@SoDienThoai, Email=@Email, DiaChi=@DiaChi
            WHERE MaKhachHang=@MaKhachHang",
            new SqlParameter("@HoTen", kh.HoTen.Trim()),
            new SqlParameter("@SoDienThoai", kh.SoDienThoai.Trim()),
            new SqlParameter("@Email", (object)(string.IsNullOrWhiteSpace(kh.Email) ? null : kh.Email.Trim()) ?? DBNull.Value),
            new SqlParameter("@DiaChi", (object)(string.IsNullOrWhiteSpace(kh.DiaChi) ? null : kh.DiaChi.Trim()) ?? DBNull.Value),
            new SqlParameter("@MaKhachHang", kh.MaKhachHang));

        public int Xoa(int maKhachHang)
        {
            int count = Convert.ToInt32(DbHelper.ExecuteScalar("SELECT COUNT(*) FROM dbo.PhieuDatSan WHERE MaKhachHang=@Id", new SqlParameter("@Id", maKhachHang)));
            if (count > 0) throw new InvalidOperationException("Không thể xóa khách hàng đã có lịch sử đặt sân.");
            return DbHelper.ExecuteNonQuery("DELETE FROM dbo.KhachHang WHERE MaKhachHang=@Id", new SqlParameter("@Id", maKhachHang));
        }
    }
}
