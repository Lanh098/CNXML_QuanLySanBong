using System;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using QuanLySanBongWpf.DataAccess;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Views
{
    public partial class DashboardView : UserControl
    {
        private readonly ThongKeDal _thongKeDal = new ThongKeDal();
        private readonly SanBongDal _sanBongDal = new SanBongDal();
        private readonly PhieuDatSanDal _phieuDal = new PhieuDatSanDal();

        public DashboardView()
        {
            InitializeComponent();
            Loaded += (s, e) =>
            {
                UpdateResponsiveColumns(ActualWidth);
                LoadDashboard();
            };
            SizeChanged += (s, e) => UpdateResponsiveColumns(e.NewSize.Width);
        }

        private void UpdateResponsiveColumns(double width)
        {
            if (width <= 0) return;
            if (KpiUniformGrid != null)
            {
                KpiUniformGrid.Columns = width >= 880 ? 4 : 2;
            }
            if (XmlShowcaseGrid != null)
            {
                XmlShowcaseGrid.Columns = width >= 880 ? 3 : 2;
            }
        }

        public void LoadDashboard()
        {
            try
            {
                DataTable kpi = _thongKeDal.TongQuanDashboard();
                DataTable dtSan = _sanBongDal.GetAll();
                DataTable dtPhieu = _phieuDal.GetDanhSachDayDu();

                if (kpi.Rows.Count > 0)
                {
                    DataRow r = kpi.Rows[0];
                    int tongSan = Convert.ToInt32(r["TongSan"]);
                    int san5 = dtSan.AsEnumerable().Count(x => x["LoaiSan"].ToString() == "Sân 5 người");
                    int san7 = dtSan.AsEnumerable().Count(x => x["LoaiSan"].ToString() == "Sân 7 người");
                    int san11 = dtSan.AsEnumerable().Count(x => x["LoaiSan"].ToString() == "Sân 11 người");
                    TxtKpiSan.Text = $"{tongSan} sân";
                    TxtKpiSanSub.Text = san11 > 0
                        ? $"{san5} sân 5 • {san7} sân 7 • {san11} sân 11"
                        : $"{san5} sân 5 người • {san7} sân 7 người";

                    TxtKpiKhach.Text = $"{Convert.ToInt32(r["TongKhachHang"])} khách";
                    int hieuLuc = Convert.ToInt32(r["TongPhieuHieuLuc"]);
                    int dangDa = dtPhieu.AsEnumerable().Count(x => x["TrangThai"].ToString() == "Đang đá");
                    TxtKpiPhieu.Text = $"{hieuLuc} phiếu";
                    TxtKpiPhieuSub.Text = dangDa > 0 ? $"Đang có {dangDa} trận đang diễn ra" : "Không tính phiếu đã hủy";

                    decimal doanhThu = Convert.ToDecimal(r["TongDoanhThu"]);
                    if (SessionContext.CanViewRevenue)
                    {
                        TxtKpiDoanhThu.Text = string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:N0} đ", doanhThu);
                        TxtKpiDoanhThu.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryBrush");
                        TxtKpiDoanhThuSub.Text = "Hóa đơn đã thanh toán";
                    }
                    else
                    {
                        TxtKpiDoanhThu.Text = "Bảo mật";
                        TxtKpiDoanhThu.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
                        TxtKpiDoanhThuSub.Text = "Chỉ dành cho Admin / Quản lý";
                    }
                }

                TxtDashboardRoleScope.Text = SessionContext.RoleScopeDescription;
                if (!SessionContext.CanViewAnalytics)
                {
                    TxtXmlCardLinqTitle.Text = "5. LINQ to XML (Chỉ Admin/QL)";
                    TxtXmlCardLinqDesc.Text = "Báo cáo doanh thu LINQ to XML bị khóa với vai trò Nhân viên.";
                    BtnXmlFeatureLinq.Opacity = 0.68;
                }
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi tải Tổng quan", ex.Message, ToastKind.Error);
            }
        }

        private void BtnOpenXmlStudio_Click(object sender, RoutedEventArgs e) => AppEvents.NavigateTo("XmlStudio");
        private void BtnOpenRbacMatrix_Click(object sender, RoutedEventArgs e) => AppEvents.NavigateTo("XmlStudio", "Tab5");
        private void BtnGoBooking_Click(object sender, RoutedEventArgs e) => AppEvents.NavigateTo("Booking");
        private void BtnGoBilling_Click(object sender, RoutedEventArgs e) => AppEvents.NavigateTo("PosBilling");
        private void BtnGoMaster_Click(object sender, RoutedEventArgs e) => AppEvents.NavigateTo("MasterData");

        private void BtnOpenXmlFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                AppPaths.EnsureDirectories();
                Process.Start(new ProcessStartInfo(AppPaths.XmlFolder) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Không thể mở thư mục XML", ex.Message, ToastKind.Error);
            }
        }

        private void BtnXmlFeature_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn) || !(btn.Tag is string tag)) return;
            if (tag == "Analytics")
            {
                AppEvents.NavigateTo("Analytics");
            }
            else
            {
                AppEvents.NavigateTo("XmlStudio", tag);
            }
        }
    }
}
