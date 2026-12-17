using System;
using System.Data;
using System.Data.SqlClient;
using QuanLySanBongWpf.Models;

namespace QuanLySanBongWpf.DataAccess
{
    public class SanBongDal
    {
        public DataTable GetAll() => DbHelper.ExecuteQuery(@"
            SELECT MaSan, TenSan, LoaiSan, DonGiaTheoGio, TrangThai, GhiChu
            FROM dbo.SanBong ORDER BY MaSan");

        public DataTable TimKiem(string tuKhoa, string loaiSan = null, string trangThai = null) =>
            DbHelper.ExecuteQuery(@"
                SELECT MaSan, TenSan, LoaiSan, DonGiaTheoGio, TrangThai, GhiChu
                FROM dbo.SanBong
                WHERE (@TuKhoa = N'' OR TenSan LIKE N'%' + @TuKhoa + N'%' OR ISNULL(GhiChu, N'') LIKE N'%' + @TuKhoa + N'%')
                  AND (@LoaiSan = N'' OR LoaiSan = @LoaiSan)
                  AND (@TrangThai = N'' OR TrangThai = @TrangThai)
                ORDER BY MaSan",
                new SqlParameter("@TuKhoa", (tuKhoa ?? "").Trim()),
                new SqlParameter("@LoaiSan", string.IsNullOrWhiteSpace(loaiSan) || loaiSan == "Tất cả" ? "" : loaiSan),
                new SqlParameter("@TrangThai", string.IsNullOrWhiteSpace(trangThai) || trangThai == "Tất cả" ? "" : trangThai));

        public int Them(SanBong san)
        {
            object id = DbHelper.ExecuteScalar(@"
                INSERT INTO dbo.SanBong (TenSan, LoaiSan, DonGiaTheoGio, TrangThai, GhiChu)
                VALUES (@TenSan, @LoaiSan, @DonGiaTheoGio, @TrangThai, @GhiChu);
                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                new SqlParameter("@TenSan", san.TenSan.Trim()),
                new SqlParameter("@LoaiSan", san.LoaiSan),
                new SqlParameter("@DonGiaTheoGio", san.DonGiaTheoGio),
                new SqlParameter("@TrangThai", san.TrangThai),
                new SqlParameter("@GhiChu", (object)(string.IsNullOrWhiteSpace(san.GhiChu) ? null : san.GhiChu.Trim()) ?? DBNull.Value));
            return Convert.ToInt32(id);
        }

        public int CapNhat(SanBong san) => DbHelper.ExecuteNonQuery(@"
            UPDATE dbo.SanBong
            SET TenSan=@TenSan, LoaiSan=@LoaiSan, DonGiaTheoGio=@DonGiaTheoGio, TrangThai=@TrangThai, GhiChu=@GhiChu
            WHERE MaSan=@MaSan",
            new SqlParameter("@TenSan", san.TenSan.Trim()),
            new SqlParameter("@LoaiSan", san.LoaiSan),
            new SqlParameter("@DonGiaTheoGio", san.DonGiaTheoGio),
            new SqlParameter("@TrangThai", san.TrangThai),
            new SqlParameter("@GhiChu", (object)(string.IsNullOrWhiteSpace(san.GhiChu) ? null : san.GhiChu.Trim()) ?? DBNull.Value),
            new SqlParameter("@MaSan", san.MaSan));

        public int Xoa(int maSan)
        {
            int count = Convert.ToInt32(DbHelper.ExecuteScalar("SELECT COUNT(*) FROM dbo.PhieuDatSan WHERE MaSan=@Id", new SqlParameter("@Id", maSan)));
            if (count > 0)
                throw new InvalidOperationException("Không thể xóa sân bóng đã có lịch sử đặt sân. Hãy chuyển trạng thái sang 'Bảo trì'.");
            return DbHelper.ExecuteNonQuery("DELETE FROM dbo.SanBong WHERE MaSan=@Id", new SqlParameter("@Id", maSan));
        }
    }
}
