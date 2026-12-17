using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QuanLySanBongWpf.Business;
using QuanLySanBongWpf.DataAccess;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Views
{
    public partial class AnalyticsView : UserControl
    {
        private readonly ThongKeDal _sqlDal = new ThongKeDal();
        private readonly LinqToXmlService _linqService = new LinqToXmlService();
        private readonly XsltTransformService _xsltService = new XsltTransformService();

        private bool _useLinq = true;

        public AnalyticsView()
        {
            InitializeComponent();
            Loaded += (s, e) => LoadAnalytics();
        }

        public void SetSourceMode(bool useLinq)
        {
            _useLinq = useLinq;
            UpdateSourceButtons();
            LoadAnalytics();
        }

        private void UpdateSourceButtons()
        {
            BtnSourceLinq.Style = (Style)FindResource(_useLinq ? "PrimaryButtonStyle" : "SecondaryButtonStyle");
            BtnSourceSql.Style = (Style)FindResource(_useLinq ? "SecondaryButtonStyle" : "PrimaryButtonStyle");
            BtnSourceLinq.BorderThickness = new Thickness(0);
            BtnSourceSql.BorderThickness = new Thickness(0);
        }

        private void LoadAnalytics()
        {
            UpdateSourceButtons();
            var vi = CultureInfo.GetCultureInfo("vi-VN");

            // Parity check between SQL Server and LINQ to XML
            try
            {
                DataTable sqlKpi = _sqlDal.TongQuanDashboard();
                decimal sqlRev = sqlKpi.Rows.Count > 0 ? Convert.ToDecimal(sqlKpi.Rows[0]["TongDoanhThu"]) : 0m;
                LinqXmlOverview xmlKpi = _linqService.ThongKeTongQuanTuXml();
                decimal xmlRev = xmlKpi.TongDoanhThu;

                bool exactMatch = sqlRev == xmlRev;
                TxtParityStatus.Text = exactMatch
                    ? $"SQL = LINQ: {string.Format(vi, "{0:N0} đ", xmlRev)} • Khớp 100%"
                    : $"SQL ({string.Format(vi, "{0:N0} đ", sqlRev)}) ≠ XML ({string.Format(vi, "{0:N0} đ", xmlRev)})";
                ParityPill.SetResourceReference(Border.BackgroundProperty, exactMatch ? "PrimarySoftBrush" : "WarningSoftBrush");
                ParityPill.SetResourceReference(Border.BorderBrushProperty, exactMatch ? "PrimaryBrush" : "WarningBrush");
                ParityIcon.SetResourceReference(System.Windows.Shapes.Path.StrokeProperty, exactMatch ? "PrimaryBrush" : "WarningBrush");
                TxtParityStatus.SetResourceReference(TextBlock.ForegroundProperty, exactMatch ? "PrimaryTextOnSoftBrush" : "WarningTextOnSoftBrush");
                if (Application.Current?.TryFindResource(exactMatch ? "IconShieldCheck" : "IconAlert") is Geometry g)
                {
                    ParityIcon.Data = g;
                }
            }
            catch (Exception ex)
            {
                TxtParityStatus.Text = "Chưa đối chiếu được XML: " + ex.Message;
                ParityPill.SetResourceReference(Border.BackgroundProperty, "WarningSoftBrush");
                ParityPill.SetResourceReference(Border.BorderBrushProperty, "WarningBrush");
                ParityIcon.SetResourceReference(System.Windows.Shapes.Path.StrokeProperty, "WarningBrush");
                TxtParityStatus.SetResourceReference(TextBlock.ForegroundProperty, "WarningTextOnSoftBrush");
                if (Application.Current?.TryFindResource("IconAlert") is Geometry gErr) ParityIcon.Data = gErr;
            }

            if (_useLinq)
            {
                LoadFromLinqToXml(vi);
            }
            else
            {
                LoadFromSqlServer(vi);
            }
        }

        private void LoadFromLinqToXml(CultureInfo vi)
        {
            try
            {
                LinqXmlOverview ov = _linqService.ThongKeTongQuanTuXml();
                TxtStatSan.Text = $"{ov.TongSoSan} sân";
                TxtStatSourceTag1.Text = "Đọc trực tiếp từ SanBong.xml (LINQ)";
                TxtStatPhieu.Text = $"{ov.PhieuHieuLuc} phiếu";
                TxtStatPhieuSub.Text = $"Tổng {ov.TongSoPhieuDat} phiếu ({ov.PhieuDaHuy} đã hủy)";
                TxtStatRevenue.Text = string.Format(vi, "{0:N0} đ", ov.TongDoanhThu);
                TxtStatSourceTag2.Text = "XDocument.Load(\"HoaDon.xml\").Sum(...)";
                TxtStatTopService.Text = ov.DichVuBanChayNhat;
                TxtStatTopServiceSub.Text = $"{ov.SoLuongDichVuBanChay} đơn vị đã bán (ChiTietDichVu.xml)";
                TxtRevChartSub.Text = "Nguồn: LINQ to XML (HoaDon.xml — GroupBy NgayLap)";

                ChartRevenueDaily.SetData(_linqService.ThongKeDoanhThuTheoNgayTuXml(), isHorizontal: false, accentResourceKey: "PrimaryBrush");

                var share = _linqService.ThongKeTyTrongDoanhThuTuXml();
                decimal shareSum = share.Sum(s => s.Value);
                ChartRevenueShare.SetData(share, FormatCompactVnd(shareSum), "Tổng thu gộp");

                ChartTopPitches.SetData(_linqService.ThongKeSanSuDungNhieuTuXml(), isHorizontal: true, accentResourceKey: "PrimaryBrush");
                ChartTopServices.SetData(_linqService.ThongKeDichVuNhieuNhatTuXml(), isHorizontal: true, accentResourceKey: "InfoBrush");

                var pay = _linqService.ThongKePhuongThucThanhToanTuXml();
                ChartPaymentMethods.SetData(pay, FormatCompactVnd(ov.TongDoanhThu), "Thực thu");

                DgStatusSummary.ItemsSource = _linqService.ThongKePhieuTheoTrangThaiTuXml().DefaultView;
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi đọc LINQ to XML", ex.Message, ToastKind.Error);
            }
        }

        private void LoadFromSqlServer(CultureInfo vi)
        {
            try
            {
                DataTable kpi = _sqlDal.TongQuanDashboard();
                decimal rev = kpi.Rows.Count > 0 ? Convert.ToDecimal(kpi.Rows[0]["TongDoanhThu"]) : 0m;
                int tongSan = kpi.Rows.Count > 0 ? Convert.ToInt32(kpi.Rows[0]["TongSan"]) : 0;
                int hieuLuc = kpi.Rows.Count > 0 ? Convert.ToInt32(kpi.Rows[0]["TongPhieuHieuLuc"]) : 0;

                DataTable dtDv = _sqlDal.DichVuSuDungNhieu();
                string topDv = dtDv.Rows.Count > 0 ? dtDv.Rows[0]["TenDichVu"].ToString() : "Chưa có";
                int topSl = dtDv.Rows.Count > 0 ? Convert.ToInt32(dtDv.Rows[0]["TongSoLuongBan"]) : 0;

                TxtStatSan.Text = $"{tongSan} sân";
                TxtStatSourceTag1.Text = "Truy vấn trực tiếp SQL Server";
                TxtStatPhieu.Text = $"{hieuLuc} phiếu";
                TxtStatPhieuSub.Text = "Lọc TrangThai <> N'Đã hủy'";
                TxtStatRevenue.Text = string.Format(vi, "{0:N0} đ", rev);
                TxtStatSourceTag2.Text = "Stored Procedure sp_ThongKeDoanhThu";
                TxtStatTopService.Text = topDv;
                TxtStatTopServiceSub.Text = $"{topSl} đơn vị đã bán (SQL)";
                TxtRevChartSub.Text = "Nguồn: SQL Server (dbo.sp_ThongKeDoanhThu)";

                DataTable dtDaily = _sqlDal.DoanhThuTheoNgay(new DateTime(2020, 1, 1), new DateTime(2030, 12, 31));
                var dailyBars = dtDaily.AsEnumerable().Select(r =>
                {
                    DateTime d = Convert.ToDateTime(r["Ngay"]);
                    decimal v = Convert.ToDecimal(r["TongDoanhThu"]);
                    return new ChartBarItem
                    {
                        Label = d.ToString("dd/MM"),
                        Value = v,
                        ValueFormatted = string.Format(vi, "{0:N0} đ", v),
                        SubLabel = $"{r["SoHoaDon"]} hóa đơn ({d:dd/MM/yyyy})"
                    };
                }).ToList();
                ChartRevenueDaily.SetData(dailyBars, isHorizontal: false, accentResourceKey: "InfoBrush");

                var share = _sqlDal.TyTrongDoanhThuSql();
                ChartRevenueShare.SetData(share, FormatCompactVnd(share.Sum(s => s.Value)), "Tổng thu gộp");

                DataTable dtSan = _sqlDal.SanSuDungNhieu();
                var sanBars = dtSan.AsEnumerable().Select(r => new ChartBarItem
                {
                    Label = r["TenSan"].ToString(),
                    Value = Convert.ToDecimal(r["SoLuotDat"]),
                    ValueFormatted = $"{r["SoLuotDat"]} lượt • {string.Format(vi, "{0:N0} đ", Convert.ToDecimal(r["TongTienSan"]))}",
                    SubLabel = r["LoaiSan"].ToString()
                }).ToList();
                ChartTopPitches.SetData(sanBars, isHorizontal: true, accentResourceKey: "PrimaryBrush");

                var dvBars = dtDv.AsEnumerable().Take(7).Select(r => new ChartBarItem
                {
                    Label = r["TenDichVu"].ToString(),
                    Value = Convert.ToDecimal(r["TongSoLuongBan"]),
                    ValueFormatted = $"{r["TongSoLuongBan"]} • {string.Format(vi, "{0:N0} đ", Convert.ToDecimal(r["TongDoanhThuDichVu"]))}",
                    SubLabel = r["DonViTinh"].ToString()
                }).ToList();
                ChartTopServices.SetData(dvBars, isHorizontal: true, accentResourceKey: "InfoBrush");

                ChartPaymentMethods.SetData(_sqlDal.PhuongThucThanhToanSql(), FormatCompactVnd(rev), "Thực thu");
                DgStatusSummary.ItemsSource = _sqlDal.PhieuTheoTrangThai().DefaultView;
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi đọc SQL Server", ex.Message, ToastKind.Error);
            }
        }

        private static string FormatCompactVnd(decimal v)
        {
            if (v >= 1000000m) return $"{v / 1000000m:0.##} tr";
            if (v >= 1000m) return $"{v / 1000m:0} k";
            return v.ToString("0");
        }

        private void BtnSourceLinq_Click(object sender, RoutedEventArgs e) => SetSourceMode(true);
        private void BtnSourceSql_Click(object sender, RoutedEventArgs e) => SetSourceMode(false);

        private void BtnExportRevenueXslt_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string path = _xsltService.XuatBaoCaoDoanhThuHtml();
                _xsltService.MoTrongTrinhDuyet(path);
                AppEvents.ShowToast("Xuất Báo cáo Doanh thu XSLT", "Đã xuất BaoCaoDoanhThu.html bằng XslCompiledTransform.");
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi xuất báo cáo XSLT", ex.Message, ToastKind.Error);
            }
        }
    }
}
