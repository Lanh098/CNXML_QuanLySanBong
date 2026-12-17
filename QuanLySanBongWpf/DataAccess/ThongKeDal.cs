using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using QuanLySanBongWpf.Models;

namespace QuanLySanBongWpf.DataAccess
{
    public class ThongKeDal
    {
        public DataTable DoanhThuTheoNgay(DateTime tuNgay, DateTime denNgay) =>
            DbHelper.ExecuteStoredProcQuery("dbo.sp_ThongKeDoanhThu",
                new SqlParameter("@TuNgay", tuNgay),
                new SqlParameter("@DenNgay", denNgay));

        public DataTable SanSuDungNhieu() => DbHelper.ExecuteStoredProcQuery("dbo.sp_ThongKeSanSuDungNhieu");

        public DataTable DichVuSuDungNhieu() => DbHelper.ExecuteStoredProcQuery("dbo.sp_ThongKeDichVuSuDungNhieu");

        public DataTable PhieuTheoTrangThai() => DbHelper.ExecuteQuery(@"
            SELECT TrangThai, COUNT(MaDatSan) AS SoLuongPhieu, ISNULL(SUM(TienSan), 0) AS TongTienSan
            FROM dbo.PhieuDatSan GROUP BY TrangThai ORDER BY SoLuongPhieu DESC");

        public DataTable TongQuanDashboard() => DbHelper.ExecuteQuery(@"
            SELECT
                (SELECT COUNT(*) FROM dbo.SanBong) AS TongSan,
                (SELECT COUNT(*) FROM dbo.KhachHang) AS TongKhachHang,
                (SELECT COUNT(*) FROM dbo.PhieuDatSan WHERE TrangThai <> N'Đã hủy') AS TongPhieuHieuLuc,
                (SELECT ISNULL(SUM(TongTien), 0) FROM dbo.HoaDon WHERE TrangThaiThanhToan = N'Đã thanh toán') AS TongDoanhThu");
    }
}
