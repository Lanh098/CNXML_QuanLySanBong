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

        public List<DonutSliceItem> TyTrongDoanhThuSql()
        {
            DataTable dt = DbHelper.ExecuteQuery(@"
                SELECT ISNULL(SUM(TienSan), 0) AS TS, ISNULL(SUM(TienDichVu), 0) AS TDV
                FROM dbo.HoaDon WHERE TrangThaiThanhToan = N'Đã thanh toán'");
            decimal ts = dt.Rows.Count > 0 ? Convert.ToDecimal(dt.Rows[0]["TS"]) : 0;
            decimal tdv = dt.Rows.Count > 0 ? Convert.ToDecimal(dt.Rows[0]["TDV"]) : 0;
            decimal sum = Math.Max(1, ts + tdv);
            return new List<DonutSliceItem>
            {
                new DonutSliceItem { Label = "Tiền thuê sân", Value = ts, ValueFormatted = FormatVnd(ts), ColorHex = "#059669", Percentage = (double)(ts / sum) * 100.0 },
                new DonutSliceItem { Label = "Tiền dịch vụ",  Value = tdv, ValueFormatted = FormatVnd(tdv), ColorHex = "#2563EB", Percentage = (double)(tdv / sum) * 100.0 }
            };
        }

        public List<DonutSliceItem> PhuongThucThanhToanSql()
        {
            DataTable dt = DbHelper.ExecuteQuery(@"
                SELECT PhuongThucThanhToan, ISNULL(SUM(TongTien), 0) AS Tong
                FROM dbo.HoaDon WHERE TrangThaiThanhToan = N'Đã thanh toán'
                GROUP BY PhuongThucThanhToan ORDER BY Tong DESC");
            decimal total = 0;
            foreach (DataRow r in dt.Rows) total += Convert.ToDecimal(r["Tong"]);
            if (total <= 0) total = 1;

            string[] colors = { "#059669", "#2563EB", "#D97706", "#7C3AED" };
            var list = new List<DonutSliceItem>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                decimal v = Convert.ToDecimal(dt.Rows[i]["Tong"]);
                list.Add(new DonutSliceItem
                {
                    Label = dt.Rows[i]["PhuongThucThanhToan"].ToString(),
                    Value = v,
                    ValueFormatted = FormatVnd(v),
                    ColorHex = colors[i % colors.Length],
                    Percentage = (double)(v / total) * 100.0
                });
            }
            return list;
        }

        private static string FormatVnd(decimal v) => string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:N0} đ", v);
    }
}
