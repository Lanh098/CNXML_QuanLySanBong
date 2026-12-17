using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using QuanLySanBongWpf.Business;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Views
{
    public partial class MainWindow : Window
    {
        private readonly XmlSyncService _xmlSyncService = new XmlSyncService();
        private string _currentPageKey = "";

        public bool RequestedLogout { get; private set; }

        public MainWindow()
        {
            InitializeComponent();
            ApplyAdaptiveWindowBounds();
            Loaded += MainWindow_Loaded;
            Closed += MainWindow_Closed;
            SizeChanged += MainWindow_SizeChanged;
            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
        }

        public void SetModalDim(bool dimmed)
        {
            if (ModalOverlay != null)
            {
                ModalOverlay.Visibility = dimmed ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void ApplyAdaptiveWindowBounds()
        {
            Rect work = SystemParameters.WorkArea;
            if (work.Width <= 0 || work.Height <= 0)
            {
                work = new Rect(0, 0, 1280, 720);
            }

            // Dynamic minimum bounds so the app never traps itself larger than small/scaled displays
            MinWidth = Math.Min(960, Math.Max(760, Math.Floor(work.Width * 0.85)));
            MinHeight = Math.Min(600, Math.Max(500, Math.Floor(work.Height * 0.85)));

            const double idealWidth = 1380;
            const double idealHeight = 840;

            double targetWidth = Math.Min(idealWidth, Math.Max(MinWidth, Math.Floor(work.Width * 0.94)));
            double targetHeight = Math.Min(idealHeight, Math.Max(MinHeight, Math.Floor(work.Height * 0.92)));

            Width = Math.Min(targetWidth, work.Width);
            Height = Math.Min(targetHeight, work.Height);
            Left = work.Left + Math.Floor((work.Width - Width) / 2.0);
            Top = work.Top + Math.Floor((work.Height - Height) / 2.0);

            // On laptops / scaled screens where ideal windowed size would feel cramped,
            // open maximized cleanly inside WorkArea while keeping neat Restore bounds.
            if (work.Width <= 1440 || work.Height <= 860)
            {
                WindowState = WindowState.Maximized;
            }
        }

        private void SystemEvents_DisplaySettingsChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                Rect work = SystemParameters.WorkArea;
                if (work.Width <= 0 || work.Height <= 0) return;

                MinWidth = Math.Min(960, Math.Max(760, Math.Floor(work.Width * 0.85)));
                MinHeight = Math.Min(600, Math.Max(500, Math.Floor(work.Height * 0.85)));

                if (WindowState == WindowState.Normal)
                {
                    if (Width > work.Width) Width = Math.Max(MinWidth, Math.Floor(work.Width * 0.94));
                    if (Height > work.Height) Height = Math.Max(MinHeight, Math.Floor(work.Height * 0.92));
                    if (Left < work.Left || Left + Width > work.Right)
                        Left = work.Left + Math.Floor((work.Width - Width) / 2.0);
                    if (Top < work.Top || Top + Height > work.Bottom)
                        Top = work.Top + Math.Floor((work.Height - Height) / 2.0);
                }
            }));
        }

        private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateResponsiveShellLayout(e.NewSize.Width);
        }

        private void UpdateResponsiveShellLayout(double windowWidth)
        {
            if (SidebarColumn == null || MainContentHost == null || TopbarBorder == null) return;

            bool isCompact = windowWidth < 1240;
            bool isVeryCompact = windowWidth < 1080;

            SidebarColumn.Width = new GridLength(isVeryCompact ? 196 : (isCompact ? 212 : 236));
            MainContentHost.Margin = isVeryCompact
                ? new Thickness(12, 10, 12, 10)
                : (isCompact ? new Thickness(15, 12, 15, 12) : new Thickness(20, 16, 20, 16));
            ToastOverlay.Margin = isCompact ? new Thickness(0, 0, 14, 14) : new Thickness(0, 0, 20, 20);
            TopbarBorder.Padding = isCompact ? new Thickness(16, 8, 16, 8) : new Thickness(22, 8, 22, 8);

            TxtPageTitle.FontSize = isVeryCompact ? 15 : (isCompact ? 16 : 17);
            TxtPageSubtitle.Visibility = isVeryCompact ? Visibility.Collapsed : Visibility.Visible;

            XmlHealthPill.Padding = isCompact ? new Thickness(8, 4, 8, 4) : new Thickness(11, 5, 11, 5);
            BtnXmlHealth.Margin = isCompact ? new Thickness(0, 0, 8, 0) : new Thickness(0, 0, 10, 0);
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateResponsiveShellLayout(ActualWidth > 0 ? ActualWidth : Width);
            BindCurrentUser();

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
            SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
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

            string role = SessionContext.CurrentUser.VaiTro ?? "Nhân viên";
            TxtUserRole.Text = SessionContext.IsAdmin ? "Admin • Toàn quyền"
                : (SessionContext.IsQuanLy ? "Quản lý • Vận hành" : "Nhân viên • Thu ngân");
            RoleBadgePill.ToolTip = SessionContext.RoleScopeDescription;

            string avatarKey = SessionContext.IsAdmin ? "PurpleBrush" : (SessionContext.IsQuanLy ? "PrimaryBrush" : "InfoBrush");
            string pillBgKey = SessionContext.IsAdmin ? "PurpleSoftBrush" : (SessionContext.IsQuanLy ? "PrimarySoftBrush" : "InfoSoftBrush");
            string pillFgKey = SessionContext.IsAdmin ? "PurpleTextOnSoftBrush" : (SessionContext.IsQuanLy ? "PrimaryTextOnSoftBrush" : "InfoTextOnSoftBrush");
            UserAvatarBadge.SetResourceReference(Border.BackgroundProperty, avatarKey);
            RoleBadgePill.SetResourceReference(Border.BackgroundProperty, pillBgKey);
            TxtUserRole.SetResourceReference(TextBlock.ForegroundProperty, pillFgKey);

            // Áp dụng phân quyền hiển thị điều hướng
            NavAnalytics.Visibility = SessionContext.CanViewAnalytics ? Visibility.Visible : Visibility.Collapsed;

            string[] parts = hoTen.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            TxtUserInitials.Text = parts.Length >= 2
                ? (parts[0].Substring(0, 1) + parts[parts.Length - 1].Substring(0, 1)).ToUpper()
                : (parts.Length == 1 ? parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpper() : "U");
        }

        private void OnDataChanged(string affectedTable)
        {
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
            if (pageKey == "Analytics" && !SessionContext.CanViewAnalytics)
            {
                ToastOverlay.Show("Hạn chế phân quyền", "Chức năng Thống kê doanh thu & LINQ to XML chỉ dành cho Admin và Quản lý.", ToastKind.Warning);
                return;
            }

            _currentPageKey = pageKey;
            SetActiveNav(pageKey);

            UserControl view;
            switch (pageKey)
            {
                case "Booking":
                    TxtPageTitle.Text = "Quản lý Đặt sân";
                    TxtPageSubtitle.Text = "Danh sách phiếu đặt sân, kiểm tra trùng lịch và giao dịch an toàn (SQL Server)";
                    view = new BookingScheduleView(parameter);
                    break;
                case "PosBilling":
                    TxtPageTitle.Text = "Hóa đơn & Xuất XSLT";
                    TxtPageSubtitle.Text = "Lập hóa đơn thanh toán, ghi nhận dịch vụ và xuất hóa đơn HTML5 bằng XSLT";
                    view = new PosBillingView(parameter);
                    break;
                case "MasterData":
                    TxtPageTitle.Text = "Danh mục hệ thống";
                    TxtPageSubtitle.Text = SessionContext.CanManageAccounts
                        ? "Quản lý sân bóng, khách hàng, dịch vụ và phân quyền tài khoản (Toàn quyền Admin)"
                        : (SessionContext.CanManageCatalog
                            ? "Quản lý sân bóng, khách hàng và dịch vụ (Phạm vi Quản lý)"
                            : "Tra cứu sân bóng/dịch vụ và cập nhật khách hàng (Phạm vi Nhân viên)");
                    view = new MasterDataView();
                    break;
                case "XmlStudio":
                    TxtPageTitle.Text = "XML Studio — Trung tâm Công nghệ XML";
                    TxtPageSubtitle.Text = "SQL ↔ XML (FOR XML AUTO), DOM/LINQ/XPath, XSD/DTD/CDATA, XSLT/CSS, RSS 2.0 & JS/AJAX";
                    view = new XmlStudioView(parameter);
                    break;
                case "Analytics":
                    TxtPageTitle.Text = "Thống kê & Đối chiếu LINQ to XML";
                    TxtPageSubtitle.Text = "So sánh trực tiếp kết quả thống kê giữa LINQ to XML (XDocument) và SQL Server (Stored Procedure)";
                    view = new AnalyticsView();
                    break;
                default:
                    TxtPageTitle.Text = "Tổng quan — Hệ thống Công nghệ XML";
                    TxtPageSubtitle.Text = "Truy cập nhanh các kỹ thuật XML, số liệu tổng quan và trạng thái đồng bộ dữ liệu";
                    view = new DashboardView();
                    break;
            }

            TxtPageTitle.ToolTip = TxtPageTitle.Text;
            TxtPageSubtitle.ToolTip = TxtPageSubtitle.Text;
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
                List<XmlTableSyncInfo> infos = _xmlSyncService.LayTrangThaiDongBoTatCaBang()
                    .Where(x => XmlSyncService.CanAccessTable(x.TableName))
                    .ToList();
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

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            RequestedLogout = true;
            Close();
        }
    }
}
