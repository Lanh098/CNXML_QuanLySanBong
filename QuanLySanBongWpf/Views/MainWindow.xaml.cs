using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QuanLySanBongWpf.Business;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Views
{
    public partial class MainWindow : Window
    {
        private readonly XmlSyncService _xmlSyncService = new XmlSyncService();
        private string _currentPageKey = "";
        private bool _suppressAutoSyncToast;

        public bool RequestedLogout { get; private set; }

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            BindCurrentUser();
            _suppressAutoSyncToast = true;
            ChkAutoSync.IsChecked = AppEvents.AutoSyncXml;
            _suppressAutoSyncToast = false;
            UpdateThemeButtonVisual();

            AppEvents.DataChanged += OnDataChanged;
            AppEvents.ToastRequested += OnToastRequested;
            AppEvents.NavigationRequested += OnNavigationRequested;
            AppEvents.XmlStateChanged += RefreshXmlHealthBadge;
            AppEvents.UserProfileChanged += OnUserProfileChanged;

            Dispatcher.Invoke(RefreshXmlHealthBadge);
            NavigateTo("Dashboard");
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            AppEvents.DataChanged -= OnDataChanged;
            AppEvents.ToastRequested -= OnToastRequested;
            AppEvents.NavigationRequested -= OnNavigationRequested;
            AppEvents.XmlStateChanged -= RefreshXmlHealthBadge;
            AppEvents.UserProfileChanged -= OnUserProfileChanged;
        }

        private void OnUserProfileChanged() => Dispatcher.Invoke(BindCurrentUser);

        private void BindCurrentUser()
        {
            if (SessionContext.CurrentUser == null) return;
            string hoTen = string.IsNullOrWhiteSpace(SessionContext.CurrentUser.HoTen)
                ? (SessionContext.CurrentUser.TenDangNhap ?? "User")
                : SessionContext.CurrentUser.HoTen.Trim();
            TxtUserName.Text = hoTen;
            TxtUserRole.Text = SessionContext.CurrentUser.VaiTro;

            string[] parts = hoTen.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            TxtUserInitials.Text = parts.Length >= 2
                ? (parts[0].Substring(0, 1) + parts[parts.Length - 1].Substring(0, 1)).ToUpper()
                : (parts.Length == 1 ? parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpper() : "U");
        }

        private void OnDataChanged(string affectedTable)
        {
            if (AppEvents.AutoSyncXml && !string.IsNullOrWhiteSpace(affectedTable))
            {
                try
                {
                    if (affectedTable == "ALL")
                    {
                        _xmlSyncService.XuatTatCaBangSangXml(false);
                    }
                    else if (XmlSyncService.DanhSachBang.Contains(affectedTable))
                    {
                        _xmlSyncService.XuatBangSangXml(affectedTable, false);
                    }
                }
                catch { /* Badge reflects mismatch safely */ }
            }
            Dispatcher.Invoke(RefreshXmlHealthBadge);
        }

        private void OnToastRequested(string title, string message, ToastKind kind)
        {
            Dispatcher.Invoke(() => ToastOverlay.Show(title, message, kind));
        }

        private void OnNavigationRequested(string pageKey, object parameter)
        {
            Dispatcher.Invoke(() => NavigateTo(pageKey, parameter));
        }

        public object GetActiveView() => MainContentHost.Content;

        public void NavigateTo(string pageKey, object parameter = null)
        {
            _currentPageKey = pageKey;
            SetActiveNav(pageKey);

            UserControl view;
            switch (pageKey)
            {
                case "Booking":
                    TxtPageTitle.Text = "Lịch & Đặt sân thông minh";
                    TxtPageSubtitle.Text = "Lịch sân trực quan 06:00 – 22:00, phát hiện trùng lịch và giao dịch an toàn";
                    view = new BookingScheduleView(parameter);
                    break;
                case "PosBilling":
                    TxtPageTitle.Text = "Thu ngân & POS dịch vụ";
                    TxtPageSubtitle.Text = "Ghi nhận dịch vụ nhanh, lập hóa đơn và xuất hóa đơn HTML qua XSLT";
                    view = new PosBillingView(parameter);
                    break;
                case "MasterData":
                    TxtPageTitle.Text = "Danh mục hệ thống";
                    TxtPageSubtitle.Text = "Quản lý sân bóng, khách hàng, dịch vụ và phân quyền tài khoản";
                    view = new MasterDataView();
                    break;
                case "XmlStudio":
                    TxtPageTitle.Text = "XML Studio — Trung tâm Công nghệ XML";
                    TxtPageSubtitle.Text = "SQL ↔ XML (FOR XML AUTO), Cây DOM & XPath, Kiểm định XSD/DTD Sandbox, XSLT & RSS 2.0";
                    view = new XmlStudioView();
                    break;
                case "Analytics":
                    TxtPageTitle.Text = "Thống kê trực quan & LINQ to XML";
                    TxtPageSubtitle.Text = "So sánh trực tiếp kết quả thống kê giữa SQL Server và LINQ to XML (100% đối chiếu)";
                    view = new AnalyticsView();
                    break;
                default:
                    TxtPageTitle.Text = "Tổng quan & Tình trạng sân";
                    TxtPageSubtitle.Text = "Theo dõi nhanh hoạt động sân bóng, doanh thu và trạng thái dữ liệu XML";
                    view = new DashboardView();
                    break;
            }

            MainContentHost.Content = view;
        }

        private void SetActiveNav(string key)
        {
            var map = new Dictionary<string, Button>
            {
                { "Dashboard", NavDashboard },
                { "Booking", NavBooking },
                { "PosBilling", NavPos },
                { "MasterData", NavMaster },
                { "XmlStudio", NavXmlStudio },
                { "Analytics", NavAnalytics }
            };
            foreach (var kv in map)
            {
                kv.Value.Tag = kv.Key == key ? "Active" : null;
            }
        }

        public void RefreshXmlHealthBadge()
        {
            try
            {
                List<XmlTableSyncInfo> infos = _xmlSyncService.LayTrangThaiDongBoTatCaBang();
                int total = infos.Count;
                int xsdOk = infos.Count(x => x.XmlExists && x.XsdValid);
                int fullSync = infos.Count(x => x.IsInSync);

                if (fullSync == total)
                {
                    TxtXmlHealth.Text = $"XML: {fullSync}/{total} Đồng bộ • XSD OK";
                    ApplyBadgeColors("PrimarySoftBrush", "PrimaryBrush", "PrimaryTextOnSoftBrush", "IconShieldCheck");
                }
                else if (xsdOk < total)
                {
                    int invalidCount = total - xsdOk;
                    TxtXmlHealth.Text = $"XML: {invalidCount} bảng lỗi XSD / thiếu";
                    ApplyBadgeColors("DangerSoftBrush", "DangerBrush", "DangerTextOnSoftBrush", "IconShieldAlert");
                }
                else
                {
                    TxtXmlHealth.Text = $"XML: {fullSync}/{total} khớp SQL • Cần đồng bộ";
                    ApplyBadgeColors("WarningSoftBrush", "WarningBrush", "WarningTextOnSoftBrush", "IconAlert");
                }
            }
            catch
            {
                TxtXmlHealth.Text = "XML: Không thể kiểm tra";
                ApplyBadgeColors("DangerSoftBrush", "DangerBrush", "DangerTextOnSoftBrush", "IconShieldAlert");
            }
        }

        private void ApplyBadgeColors(string bgKey, string borderKey, string fgKey, string iconKey)
        {
            XmlHealthPill.SetResourceReference(Border.BackgroundProperty, bgKey);
            XmlHealthPill.SetResourceReference(Border.BorderBrushProperty, borderKey);
            XmlHealthIcon.SetResourceReference(System.Windows.Shapes.Path.StrokeProperty, borderKey);
            TxtXmlHealth.SetResourceReference(TextBlock.ForegroundProperty, fgKey);
            if (Application.Current != null && Application.Current.TryFindResource(iconKey) is Geometry g)
            {
                XmlHealthIcon.Data = g;
            }
        }

        private void Nav_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is string key)
            {
                NavigateTo(key);
            }
        }

        private void BtnXmlHealth_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo("XmlStudio");
        }

        private void ChkAutoSync_Changed(object sender, RoutedEventArgs e)
        {
            AppEvents.AutoSyncXml = ChkAutoSync.IsChecked == true;
            if (IsLoaded && !_suppressAutoSyncToast)
            {
                ToastOverlay.Show(
                    AppEvents.AutoSyncXml ? "Đã bật Tự đồng bộ XML" : "Đã tắt Tự đồng bộ XML",
                    AppEvents.AutoSyncXml
                        ? "Mọi thay đổi SQL sẽ tự động cập nhật file XML tương ứng."
                        : "Chế độ thủ công: các thử nghiệm DOM/XSD của bạn sẽ không bị ghi đè.",
                    ToastKind.Info);
            }
        }

        private void BtnQuickSync_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var res = _xmlSyncService.XuatTatCaBangSangXml(false);
                int rows = res.Sum(r => r.ExportedCount);
                Dispatcher.Invoke(RefreshXmlHealthBadge);
                ToastOverlay.Show("Đồng bộ SQL → XML thành công",
                    $"Đã xuất {res.Count} bảng ({rows} bản ghi) sang thư mục XML.", ToastKind.Success);
                if (_currentPageKey == "XmlStudio" || _currentPageKey == "Analytics")
                {
                    NavigateTo(_currentPageKey);
                }
            }
            catch (Exception ex)
            {
                ToastOverlay.Show("Lỗi đồng bộ XML", ex.Message, ToastKind.Error);
            }
        }

        private void BtnThemeToggle_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.ToggleTheme();
            UpdateThemeButtonVisual();
        }

        public void SetTheme(bool dark)
        {
            ThemeManager.ApplyTheme(dark);
            UpdateThemeButtonVisual();
        }

        private void UpdateThemeButtonVisual()
        {
            bool isDark = ThemeManager.IsDark;
            TxtThemeLabel.Text = isDark ? "Sáng" : "Tối";
            string iconKey = isDark ? "IconSun" : "IconMoon";
            if (Application.Current != null && Application.Current.TryFindResource(iconKey) is Geometry g)
            {
                ThemeIcon.Data = g;
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            RequestedLogout = true;
            Close();
        }
    }
}
