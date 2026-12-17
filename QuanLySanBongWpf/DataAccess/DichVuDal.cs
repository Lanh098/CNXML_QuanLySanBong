using System;
using System.Data;
using System.Data.SqlClient;
using QuanLySanBongWpf.Models;

namespace QuanLySanBongWpf.DataAccess
{
    public class DichVuDal
    {
        public DataTable GetAll() => DbHelper.ExecuteQuery(@"
            SELECT MaDichVu, TenDichVu, DonViTinh, DonGia, SoLuongTon, TrangThai
            FROM dbo.DichVu ORDER BY MaDichVu");

        public DataTable GetDangKinhDoanh() => DbHelper.ExecuteQuery(@"
            SELECT MaDichVu, TenDichVu, DonViTinh, DonGia, SoLuongTon
            FROM dbo.DichVu WHERE TrangThai = N'Đang kinh doanh' AND SoLuongTon > 0 ORDER BY TenDichVu");

        public int Them(DichVu dv)
        {
            object id = DbHelper.ExecuteScalar(@"
                INSERT INTO dbo.DichVu (TenDichVu, DonViTinh, DonGia, SoLuongTon, TrangThai)
                VALUES (@TenDichVu, @DonViTinh, @DonGia, @SoLuongTon, @TrangThai);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new SqlParameter("@TenDichVu", dv.TenDichVu.Trim()),
                new SqlParameter("@DonViTinh", dv.DonViTinh.Trim()),
                new SqlParameter("@DonGia", dv.DonGia),
                new SqlParameter("@SoLuongTon", dv.SoLuongTon),
                new SqlParameter("@TrangThai", dv.TrangThai));
            return Convert.ToInt32(id);
        }

        public int CapNhat(DichVu dv) => DbHelper.ExecuteNonQuery(@"
            UPDATE dbo.DichVu
            SET TenDichVu=@TenDichVu, DonViTinh=@DonViTinh, DonGia=@DonGia, SoLuongTon=@SoLuongTon, TrangThai=@TrangThai
            WHERE MaDichVu=@MaDichVu",
            new SqlParameter("@TenDichVu", dv.TenDichVu.Trim()),
            new SqlParameter("@DonViTinh", dv.DonViTinh.Trim()),
            new SqlParameter("@DonGia", dv.DonGia),
            new SqlParameter("@SoLuongTon", dv.SoLuongTon),
            new SqlParameter("@TrangThai", dv.TrangThai),
            new SqlParameter("@MaDichVu", dv.MaDichVu));

        public int Xoa(int maDichVu)
        {
            int count = Convert.ToInt32(DbHelper.ExecuteScalar("SELECT COUNT(*) FROM dbo.ChiTietDichVu WHERE MaDichVu=@Id", new SqlParameter("@Id", maDichVu)));
            if (count > 0) throw new InvalidOperationException("Không thể xóa dịch vụ đã sử dụng trong phiếu đặt sân. Hãy chuyển sang 'Ngừng kinh doanh'.");
            return DbHelper.ExecuteNonQuery("DELETE FROM dbo.DichVu WHERE MaDichVu=@Id", new SqlParameter("@Id", maDichVu));
        }
    }
}
