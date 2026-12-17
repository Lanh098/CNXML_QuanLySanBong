using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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
            Loaded += (s, e) => LoadDashboard();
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
                    TxtKpiPhieuSub.Text = dangDa > 0 ? $"Đang có {dangDa} trận đang diễn ra" : "Chưa có trận đang đá";

                    decimal doanhThu = Convert.ToDecimal(r["TongDoanhThu"]);
                    TxtKpiDoanhThu.Text = string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:N0} đ", doanhThu);
                }

                RenderPitchCards(dtSan, dtPhieu);

                DataTable recent = dtPhieu.Clone();
                foreach (DataRow row in dtPhieu.AsEnumerable().Take(6))
                {
                    recent.ImportRow(row);
                }
                DgRecentBookings.ItemsSource = recent.DefaultView;
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi tải Tổng quan", ex.Message, ToastKind.Error);
            }
        }

        private void RenderPitchCards(DataTable dtSan, DataTable dtPhieu)
        {
            PitchCardsGrid.Children.Clear();

            var activeBookingsBySan = new Dictionary<int, DataRow>();
            foreach (DataRow p in dtPhieu.AsEnumerable().OrderBy(r => Convert.ToDateTime(r["ThoiGianBatDau"])))
            {
                string tt = p["TrangThai"].ToString();
                if (tt == "Đang đá" || tt == "Đã đặt")
                {
                    int maSan = Convert.ToInt32(p["MaSan"]);
                    if (!activeBookingsBySan.ContainsKey(maSan))
                    {
                        activeBookingsBySan[maSan] = p;
                    }
                    else if (tt == "Đang đá" && activeBookingsBySan[maSan]["TrangThai"].ToString() != "Đang đá")
                    {
                        activeBookingsBySan[maSan] = p;
                    }
                }
            }

            foreach (DataRow san in dtSan.Rows)
            {
                int maSan = Convert.ToInt32(san["MaSan"]);
                string tenSan = san["TenSan"].ToString();
                string loaiSan = san["LoaiSan"].ToString();
                decimal donGia = Convert.ToDecimal(san["DonGiaTheoGio"]);
                string trangThai = san["TrangThai"].ToString();
                string ghiChu = san["GhiChu"] == DBNull.Value ? "" : san["GhiChu"].ToString();

                string accentKey = "PrimaryBrush";
                string softKey = "PrimarySoftBrush";
                string textSoftKey = "PrimaryTextOnSoftBrush";

                if (trangThai == "Đang sử dụng")
                {
                    accentKey = "InfoBrush";
                    softKey = "InfoSoftBrush";
                    textSoftKey = "InfoTextOnSoftBrush";
                }
                else if (trangThai == "Bảo trì")
                {
                    accentKey = "WarningBrush";
                    softKey = "WarningSoftBrush";
                    textSoftKey = "WarningTextOnSoftBrush";
                }

                var card = new Border
                {
                    Margin = new Thickness(0, 0, 10, 10),
                    CornerRadius = new CornerRadius(11),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(0)
                };
                card.SetResourceReference(Border.BackgroundProperty, "SurfaceSubtleBrush");
                card.SetResourceReference(Border.BorderBrushProperty, "BorderBrushDefault");

                var cardStack = new StackPanel();

                // Top status strip
                var topStrip = new Border { Height = 4, CornerRadius = new CornerRadius(11, 11, 0, 0) };
                topStrip.SetResourceReference(Border.BackgroundProperty, accentKey);
                cardStack.Children.Add(topStrip);

                var body = new StackPanel { Margin = new Thickness(13, 11, 13, 12) };

                // Header row: Name + Status pill
                var topRow = new DockPanel();
                var pill = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(8, 3, 8, 3), VerticalAlignment = VerticalAlignment.Center };
                pill.SetResourceReference(Border.BackgroundProperty, softKey);
                var pillText = new TextBlock { Text = trangThai, FontSize = 10.5, FontWeight = FontWeights.SemiBold };
                pillText.SetResourceReference(TextBlock.ForegroundProperty, textSoftKey);
                pill.Child = pillText;
                DockPanel.SetDock(pill, Dock.Right);
                topRow.Children.Add(pill);

                var nameTb = new TextBlock { Text = tenSan, FontSize = 15, FontWeight = FontWeights.Bold };
                nameTb.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
                topRow.Children.Add(nameTb);
                body.Children.Add(topRow);

                // Subtitle: type + hourly price
                var metaRow = new DockPanel { Margin = new Thickness(0, 6, 0, 8) };
                var priceTb = new TextBlock
                {
                    Text = string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:N0} đ/h", donGia),
                    FontSize = 12.5,
                    FontWeight = FontWeights.Bold
                };
                priceTb.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryBrush");
                DockPanel.SetDock(priceTb, Dock.Right);
                metaRow.Children.Add(priceTb);

                var typeTb = new TextBlock { Text = loaiSan, FontSize = 12 };
                typeTb.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
                metaRow.Children.Add(typeTb);
                body.Children.Add(metaRow);

                // Match / note info line
                string infoLine = string.IsNullOrWhiteSpace(ghiChu) ? "Mặt cỏ tiêu chuẩn" : ghiChu;
                int? activeBookingId = null;
                if (activeBookingsBySan.TryGetValue(maSan, out DataRow activeRow))
                {
                    activeBookingId = Convert.ToInt32(activeRow["MaDatSan"]);
                    DateTime bd = Convert.ToDateTime(activeRow["ThoiGianBatDau"]);
                    DateTime kt = Convert.ToDateTime(activeRow["ThoiGianKetThuc"]);
                    infoLine = $"{activeRow["TenKhachHang"]} • {bd:dd/MM HH:mm}-{kt:HH:mm}";
                }

                var infoTb = new TextBlock
                {
                    Text = infoLine,
                    FontSize = 11.5,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                infoTb.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
                body.Children.Add(infoTb);

                // Quick action button
                if (trangThai == "Đang sử dụng")
                {
                    var btnPos = new Button
                    {
                        Content = "POS / Thanh toán",
                        Style = (Style)FindResource("InfoButtonStyle"),
                        MinHeight = 31,
                        Padding = new Thickness(10, 4, 10, 4),
                        FontSize = 12
                    };
                    int? targetId = activeBookingId;
                    btnPos.Click += (s, e) => AppEvents.NavigateTo("PosBilling", targetId);
                    body.Children.Add(btnPos);
                }
                else if (trangThai == "Bảo trì")
                {
                    var btnMaint = new Button
                    {
                        Content = "Đang tạm dừng bảo trì",
                        Style = (Style)FindResource("SecondaryButtonStyle"),
                        IsEnabled = false,
                        MinHeight = 31,
                        Padding = new Thickness(10, 4, 10, 4),
                        FontSize = 12
                    };
                    body.Children.Add(btnMaint);
                }
                else
                {
                    var btnBook = new Button
                    {
                        Content = "Đặt sân nhanh",
                        Style = (Style)FindResource("PrimaryButtonStyle"),
                        MinHeight = 31,
                        Padding = new Thickness(10, 4, 10, 4),
                        FontSize = 12
                    };
                    int targetSan = maSan;
                    btnBook.Click += (s, e) => AppEvents.NavigateTo("Booking", targetSan);
                    body.Children.Add(btnBook);
                }

                cardStack.Children.Add(body);
                card.Child = cardStack;
                PitchCardsGrid.Children.Add(card);
            }
        }

        private void BtnOpenXmlStudio_Click(object sender, RoutedEventArgs e) => AppEvents.NavigateTo("XmlStudio");
        private void BtnGoBooking_Click(object sender, RoutedEventArgs e) => AppEvents.NavigateTo("Booking");
    }
}
