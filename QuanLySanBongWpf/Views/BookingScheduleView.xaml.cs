using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using QuanLySanBongWpf.DataAccess;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Views
{
    public partial class BookingScheduleView : UserControl
    {
        private const int OpenHour = 6;
        private const int CloseHour = 22;
        private const int TotalMinutes = (CloseHour - OpenHour) * 60; // 960 mins

        private readonly SanBongDal _sanDal = new SanBongDal();
        private readonly KhachHangDal _khDal = new KhachHangDal();
        private readonly PhieuDatSanDal _phieuDal = new PhieuDatSanDal();

        private readonly int? _initialSanId;
        private int? _editingBookingId;
        private bool _isInitializing = true;
        private readonly Dictionary<int, decimal> _sanPriceMap = new Dictionary<int, decimal>();
        private readonly Dictionary<int, string> _sanStatusMap = new Dictionary<int, string>();
        private DataTable _cachedSan;
        private DataTable _cachedPhieu;

        public BookingScheduleView(object parameter = null)
        {
            InitializeComponent();
            if (parameter is int sanId) _initialSanId = sanId;
            Loaded += BookingScheduleView_Loaded;
            GanttContainer.SizeChanged += (s, e) => { if (!_isInitializing && _cachedSan != null) RenderGantt(reloadFromSql: false); };
        }

        private void BookingScheduleView_Loaded(object sender, RoutedEventArgs e)
        {
            _isInitializing = true;
            PopulateTimeCombos();
            LoadLookupCombos();

            // Choose Today if it has bookings, otherwise default to sample seed date 2026-12-14 so visual Gantt is rich immediately
            DateTime defaultDate = DateTime.Today;
            try
            {
                if (_phieuDal.GetPhieuTheoNgay(defaultDate).Rows.Count == 0)
                {
                    DateTime sampleDate = new DateTime(2026, 12, 14);
                    if (_phieuDal.GetPhieuTheoNgay(sampleDate).Rows.Count > 0)
                    {
                        defaultDate = sampleDate;
                    }
                }
            }
            catch { }

            DpScheduleDate.SelectedDate = defaultDate;
            DpBookingDate.SelectedDate = defaultDate;

            if (_initialSanId.HasValue)
            {
                CboSanBong.SelectedValue = _initialSanId.Value;
            }
            else if (CboSanBong.Items.Count > 0)
            {
                CboSanBong.SelectedIndex = 0;
            }

            if (CboKhachHang.Items.Count > 0) CboKhachHang.SelectedIndex = 0;
            SelectTime(CboStartTime, "17:00");
            SelectTime(CboEndTime, "18:30");

            _isInitializing = false;
            RenderGantt();
            LoadAllBookingsGrid();
            RecalculatePriceAndConflict();
        }

        public void SelectDate(DateTime date)
        {
            DpScheduleDate.SelectedDate = date.Date;
            DpBookingDate.SelectedDate = date.Date;
            RenderGantt();
            RecalculatePriceAndConflict();
        }

        private void PopulateTimeCombos()
        {
            CboStartTime.Items.Clear();
            CboEndTime.Items.Clear();
            for (int m = OpenHour * 60; m < CloseHour * 60; m += 30)
            {
                CboStartTime.Items.Add(FormatMinutes(m));
            }
            for (int m = OpenHour * 60 + 30; m <= CloseHour * 60; m += 30)
            {
                CboEndTime.Items.Add(FormatMinutes(m));
            }
        }

        private void LoadLookupCombos()
        {
            DataTable dtKh = _khDal.GetAll();
            var khItems = dtKh.AsEnumerable().Select(r => new ComboOption
            {
                Value = Convert.ToInt32(r["MaKhachHang"]),
                Display = $"{r["HoTen"]} ({r["SoDienThoai"]})"
            }).ToList();
            CboKhachHang.ItemsSource = khItems;

            DataTable dtSan = _sanDal.GetAll();
            _sanPriceMap.Clear();
            _sanStatusMap.Clear();
            var sanItems = new List<ComboOption>();
            foreach (DataRow r in dtSan.Rows)
            {
                int ma = Convert.ToInt32(r["MaSan"]);
                decimal gia = Convert.ToDecimal(r["DonGiaTheoGio"]);
                string st = r["TrangThai"].ToString();
                _sanPriceMap[ma] = gia;
                _sanStatusMap[ma] = st;
                string suffix = st == "Bảo trì" ? " [Bảo trì]" : "";
                sanItems.Add(new ComboOption
                {
                    Value = ma,
                    Display = $"{r["TenSan"]} — {r["LoaiSan"]} ({gia:N0} đ/h){suffix}"
                });
            }
            CboSanBong.ItemsSource = sanItems;
        }

        private void RenderGantt(bool reloadFromSql = true)
        {
            GanttContainer.Children.Clear();
            GanttContainer.RowDefinitions.Clear();
            GanttContainer.ColumnDefinitions.Clear();

            DateTime date = DpScheduleDate.SelectedDate ?? DateTime.Today;
            string filterLoai = (CboFilterLoaiSan.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tất cả";

            if (reloadFromSql || _cachedSan == null || _cachedPhieu == null)
            {
                _cachedSan = _sanDal.TimKiem("", filterLoai, "");
                _cachedPhieu = _phieuDal.GetPhieuTheoNgay(date);
            }
            DataTable dtSan = _cachedSan;
            DataTable dtPhieu = _cachedPhieu;

            int cancelledCount = dtPhieu.AsEnumerable().Count(r => r["TrangThai"].ToString() == "Đã hủy");
            TxtCancelledNote.Text = cancelledCount > 0
                ? $"Ngày {date:dd/MM/yyyy} có {cancelledCount} phiếu 'Đã hủy' (không chiếm lịch sân)."
                : $"Lịch ngày {date:dd/MM/yyyy} • {dtPhieu.Rows.Count} phiếu đặt sân.";

            GanttContainer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(108) });
            GanttContainer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Header row (Time axis 06:00 -> 22:00)
            GanttContainer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) });

            var cornerHdr = new Border
            {
                BorderThickness = new Thickness(0, 0, 1, 1),
                Padding = new Thickness(8, 0, 8, 0)
            };
            cornerHdr.SetResourceReference(Border.BackgroundProperty, "SurfaceSubtleBrush");
            cornerHdr.SetResourceReference(Border.BorderBrushProperty, "BorderBrushDefault");
            var cornerTb = new TextBlock { Text = "Sân / Khung giờ", FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            cornerTb.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            cornerHdr.Child = cornerTb;
            Grid.SetRow(cornerHdr, 0);
            Grid.SetColumn(cornerHdr, 0);
            GanttContainer.Children.Add(cornerHdr);

            var timeAxisGrid = new Grid();
            for (int h = OpenHour; h < CloseHour; h++)
            {
                timeAxisGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var tick = new Border { BorderThickness = new Thickness(0, 0, 1, 1) };
                tick.SetResourceReference(Border.BackgroundProperty, "SurfaceSubtleBrush");
                tick.SetResourceReference(Border.BorderBrushProperty, "BorderBrushDefault");
                var lbl = new TextBlock
                {
                    Text = $"{h:00}h",
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                lbl.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
                tick.Child = lbl;
                Grid.SetColumn(tick, h - OpenHour);
                timeAxisGrid.Children.Add(tick);
            }
            Grid.SetRow(timeAxisGrid, 0);
            Grid.SetColumn(timeAxisGrid, 1);
            GanttContainer.Children.Add(timeAxisGrid);

            double trackWidth = Math.Max(460, (GanttContainer.ActualWidth > 200 ? GanttContainer.ActualWidth : 640) - 110);

            // Rows per pitch
            for (int i = 0; i < dtSan.Rows.Count; i++)
            {
                DataRow san = dtSan.Rows[i];
                int maSan = Convert.ToInt32(san["MaSan"]);
                string tenSan = san["TenSan"].ToString();
                string loaiSan = san["LoaiSan"].ToString();
                string ttSan = san["TrangThai"].ToString();

                int rowIdx = i + 1;
                GanttContainer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(56) });

                // Pitch label cell
                var pitchCell = new Border
                {
                    BorderThickness = new Thickness(0, 0, 1, 1),
                    Padding = new Thickness(10, 6, 8, 6)
                };
                pitchCell.SetResourceReference(Border.BackgroundProperty, "CardBgBrush");
                pitchCell.SetResourceReference(Border.BorderBrushProperty, "BorderBrushDefault");

                var pitchStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var pName = new TextBlock { Text = tenSan, FontSize = 13, FontWeight = FontWeights.Bold };
                pName.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
                pitchStack.Children.Add(pName);

                var pMeta = new TextBlock { Text = ttSan == "Bảo trì" ? "Đang bảo trì" : loaiSan, FontSize = 11 };
                pMeta.SetResourceReference(TextBlock.ForegroundProperty, ttSan == "Bảo trì" ? "WarningBrush" : "TextMutedBrush");
                pitchStack.Children.Add(pMeta);
                pitchCell.Child = pitchStack;
                Grid.SetRow(pitchCell, rowIdx);
                Grid.SetColumn(pitchCell, 0);
                GanttContainer.Children.Add(pitchCell);

                // Track container (background hour grid + proportional canvas overlay)
                var trackHost = new Grid { ClipToBounds = true };
                var bgGrid = new Grid();
                for (int h = OpenHour; h < CloseHour; h++)
                {
                    bgGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    var cell = new Border
                    {
                        BorderThickness = new Thickness(0, 0, 1, 1),
                        Cursor = ttSan == "Bảo trì" ? Cursors.No : Cursors.Hand,
                        ToolTip = ttSan == "Bảo trì" ? $"{tenSan} đang bảo trì" : $"Bấm để đặt {tenSan} lúc {h:00}:00"
                    };
                    cell.SetResourceReference(Border.BackgroundProperty, ttSan == "Bảo trì" ? "SurfaceSubtleBrush" : (i % 2 == 0 ? "CardBgBrush" : "RowAltBgBrush"));
                    cell.SetResourceReference(Border.BorderBrushProperty, "BorderBrushDefault");

                    if (ttSan != "Bảo trì")
                    {
                        int capturedSan = maSan;
                        int capturedHour = h;
                        cell.MouseLeftButtonDown += (s, ev) =>
                        {
                            Point pos = ev.GetPosition(cell);
                            int halfOffset = (cell.ActualWidth > 0 && pos.X >= cell.ActualWidth / 2.0) ? 30 : 0;
                            PrefillNewSlot(capturedSan, date, capturedHour * 60 + halfOffset);
                        };
                    }
                    Grid.SetColumn(cell, h - OpenHour);
                    bgGrid.Children.Add(cell);
                }
                trackHost.Children.Add(bgGrid);

                // Overlay active bookings proportionally on Canvas
                var overlay = new Canvas { Height = 56, IsHitTestVisible = true };
                var activeBookings = dtPhieu.AsEnumerable()
                    .Where(r => Convert.ToInt32(r["MaSan"]) == maSan && r["TrangThai"].ToString() != "Đã hủy")
                    .ToList();

                foreach (DataRow b in activeBookings)
                {
                    DateTime bd = Convert.ToDateTime(b["ThoiGianBatDau"]);
                    DateTime kt = Convert.ToDateTime(b["ThoiGianKetThuc"]);
                    double startMins = Math.Max(0, (bd - date.Date.AddHours(OpenHour)).TotalMinutes);
                    double endMins = Math.Min(TotalMinutes, (kt - date.Date.AddHours(OpenHour)).TotalMinutes);
                    if (endMins <= startMins) continue;

                    double leftPx = (startMins / TotalMinutes) * trackWidth;
                    double widthPx = Math.Max(46, ((endMins - startMins) / TotalMinutes) * trackWidth - 2);

                    string status = b["TrangThai"].ToString();
                    string bgKey = status == "Đang đá" ? "InfoBrush" : status == "Hoàn thành" ? "TextMutedBrush" : "PrimaryBrush";

                    var block = new Border
                    {
                        Width = widthPx,
                        Height = 42,
                        CornerRadius = new CornerRadius(7),
                        Padding = new Thickness(7, 4, 7, 4),
                        Cursor = Cursors.Hand,
                        ToolTip = $"Phiếu #{b["MaDatSan"]} — {b["TenKhachHang"]} ({b["SoDienThoai"]})\n" +
                                  $"{tenSan} | {bd:HH:mm} – {kt:HH:mm} | {status}\nTiền sân: {Convert.ToDecimal(b["TienSan"]):N0} đ\n(Bấm để chỉnh sửa)"
                    };
                    block.SetResourceReference(Border.BackgroundProperty, bgKey);

                    var blkStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    blkStack.Children.Add(new TextBlock
                    {
                        Text = b["TenKhachHang"].ToString(),
                        Foreground = Brushes.White,
                        FontSize = 11.5,
                        FontWeight = FontWeights.Bold,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                    blkStack.Children.Add(new TextBlock
                    {
                        Text = $"{bd:HH:mm}–{kt:HH:mm}",
                        Foreground = new SolidColorBrush(Color.FromArgb(225, 255, 255, 255)),
                        FontSize = 10.5
                    });
                    block.Child = blkStack;

                    DataRow capturedRow = b;
                    block.MouseLeftButtonDown += (s, ev) =>
                    {
                        ev.Handled = true;
                        PopulateFormFromRow(capturedRow);
                    };

                    Canvas.SetLeft(block, leftPx + 1);
                    Canvas.SetTop(block, 7);
                    overlay.Children.Add(block);
                }

                trackHost.Children.Add(overlay);
                Grid.SetRow(trackHost, rowIdx);
                Grid.SetColumn(trackHost, 1);
                GanttContainer.Children.Add(trackHost);
            }
        }

        private void PrefillNewSlot(int maSan, DateTime date, int startMinsOfDay)
        {
            _editingBookingId = null;
            TxtFormHeading.Text = "Tạo phiếu đặt sân mới";
            TxtFormSub.Text = "Đã chọn khung giờ từ lịch trực quan";
            CboKhachHang.IsEnabled = true;
            CboTrangThai.IsEnabled = false;
            BtnCreateBooking.IsEnabled = true;
            BtnUpdateBooking.IsEnabled = false;
            BtnCancelBooking.IsEnabled = false;
            BtnGoPos.IsEnabled = false;

            int clampedStart = Math.Max(OpenHour * 60, Math.Min((CloseHour * 60) - 30, startMinsOfDay));
            int clampedEnd = Math.Min(CloseHour * 60, clampedStart + 90);
            if (clampedEnd <= clampedStart) clampedEnd = CloseHour * 60;

            _isInitializing = true;
            CboSanBong.SelectedValue = maSan;
            DpBookingDate.SelectedDate = date.Date;
            SelectTime(CboStartTime, FormatMinutes(clampedStart));
            SelectTime(CboEndTime, FormatMinutes(clampedEnd));
            SelectComboItemByText(CboTrangThai, "Đã đặt");
            TxtGhiChu.Text = "";
            _isInitializing = false;

            RecalculatePriceAndConflict();
        }

        private void PopulateFormFromRow(DataRow row)
        {
            _editingBookingId = Convert.ToInt32(row["MaDatSan"]);
            TxtFormHeading.Text = $"Chỉnh sửa Phiếu #{_editingBookingId}";
            TxtFormSub.Text = $"Khách: {row["TenKhachHang"]} • Trạng thái: {row["TrangThai"]}";

            _isInitializing = true;
            CboKhachHang.SelectedValue = Convert.ToInt32(row["MaKhachHang"]);
            CboSanBong.SelectedValue = Convert.ToInt32(row["MaSan"]);
            DateTime bd = Convert.ToDateTime(row["ThoiGianBatDau"]);
            DateTime kt = Convert.ToDateTime(row["ThoiGianKetThuc"]);
            DpBookingDate.SelectedDate = bd.Date;
            SelectTime(CboStartTime, bd.ToString("HH:mm"));
            SelectTime(CboEndTime, kt.ToString("HH:mm"));
            SelectComboItemByText(CboTrangThai, row["TrangThai"].ToString());
            TxtGhiChu.Text = row.Table.Columns.Contains("GhiChu") && row["GhiChu"] != DBNull.Value ? row["GhiChu"].ToString() : "";
            _isInitializing = false;

            string st = row["TrangThai"].ToString();
            CboKhachHang.IsEnabled = false;
            CboTrangThai.IsEnabled = st != "Hoàn thành";
            BtnCreateBooking.IsEnabled = false;
            BtnUpdateBooking.IsEnabled = st != "Hoàn thành";
            BtnCancelBooking.IsEnabled = st != "Đã hủy" && st != "Hoàn thành";
            BtnGoPos.IsEnabled = st == "Đã đặt" || st == "Đang đá";

            RecalculatePriceAndConflict();
        }

        private bool TryGetSelectedRange(out int maSan, out DateTime batDau, out DateTime ketThuc)
        {
            maSan = CboSanBong.SelectedValue != null ? Convert.ToInt32(CboSanBong.SelectedValue) : 0;
            DateTime d = (DpBookingDate.SelectedDate ?? DateTime.Today).Date;
            TimeSpan tsStart = TimeSpan.TryParse(CboStartTime.SelectedItem?.ToString(), out TimeSpan s) ? s : TimeSpan.FromHours(17);
            TimeSpan tsEnd = TimeSpan.TryParse(CboEndTime.SelectedItem?.ToString(), out TimeSpan e) ? e : TimeSpan.FromHours(18.5);
            batDau = d.Add(tsStart);
            ketThuc = d.Add(tsEnd);
            return maSan > 0 && ketThuc > batDau;
        }

        private void RecalculatePriceAndConflict()
        {
            if (_isInitializing) return;

            if (!TryGetSelectedRange(out int maSan, out DateTime batDau, out DateTime ketThuc))
            {
                TxtDurationCalc.Text = "Khung giờ không hợp lệ";
                TxtPriceCalc.Text = "0 đ";
                SetConflictState(true, "Giờ kết thúc phải lớn hơn giờ bắt đầu.");
                return;
            }

            double hours = (ketThuc - batDau).TotalMinutes / 60.0;
            decimal donGia = _sanPriceMap.ContainsKey(maSan) ? _sanPriceMap[maSan] : 0m;
            decimal tien = Math.Round(donGia * (decimal)hours, 0);
            TxtDurationCalc.Text = $"{hours:0.##} giờ × {donGia:N0} đ/h";
            TxtPriceCalc.Text = string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:N0} đ", tien);

            if (_sanStatusMap.TryGetValue(maSan, out string sanSt) &&
                string.Equals(sanSt, "Bảo trì", StringComparison.OrdinalIgnoreCase))
            {
                SetConflictState(true, "Sân đang trong trạng thái 'Bảo trì' — không thể đặt lịch mới.");
                return;
            }

            try
            {
                DataTable conflicts = _phieuDal.KiemTraTrungLich(maSan, batDau, ketThuc, _editingBookingId);
                if (conflicts.Rows.Count > 0)
                {
                    DataRow c = conflicts.Rows[0];
                    DateTime cBd = Convert.ToDateTime(c["ThoiGianBatDau"]);
                    DateTime cKt = Convert.ToDateTime(c["ThoiGianKetThuc"]);
                    string khName = c.Table.Columns.Contains("TenKhachHang") ? c["TenKhachHang"].ToString() : "Khách hàng";
                    SetConflictState(true, $"TRÙNG LỊCH với Phiếu #{c["MaDatSan"]} ({khName} • {cBd:HH:mm}–{cKt:HH:mm}).");
                }
                else
                {
                    SetConflictState(false, "Khung giờ trống • Có thể đặt sân an toàn.");
                }
            }
            catch (Exception ex)
            {
                SetConflictState(true, "Không kiểm tra được lịch: " + ex.Message);
            }
        }

        private void SetConflictState(bool hasConflict, string msg)
        {
            TxtConflictMessage.Text = msg;
            ConflictBanner.SetResourceReference(Border.BackgroundProperty, hasConflict ? "DangerSoftBrush" : "PrimarySoftBrush");
            ConflictBanner.SetResourceReference(Border.BorderBrushProperty, hasConflict ? "DangerBrush" : "PrimaryBrush");
            ConflictIcon.SetResourceReference(System.Windows.Shapes.Path.StrokeProperty, hasConflict ? "DangerBrush" : "PrimaryBrush");
            TxtConflictMessage.SetResourceReference(TextBlock.ForegroundProperty, hasConflict ? "DangerTextOnSoftBrush" : "PrimaryTextOnSoftBrush");
            if (Application.Current?.TryFindResource(hasConflict ? "IconShieldAlert" : "IconCheck") is Geometry g)
            {
                ConflictIcon.Data = g;
            }
        }

        private void LoadAllBookingsGrid()
        {
            string kw = TxtSearchBooking?.Text?.Trim() ?? "";
            string st = (CboSearchStatus?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tất cả";
            DgAllBookings.ItemsSource = _phieuDal.TimKiem(kw, st).DefaultView;
        }

        private void BtnCreateBooking_Click(object sender, RoutedEventArgs e)
        {
            if (CboKhachHang.SelectedValue == null || !TryGetSelectedRange(out int maSan, out DateTime bd, out DateTime kt))
            {
                AppEvents.ShowToast("Thiếu thông tin", "Vui lòng chọn khách hàng, sân và khung giờ hợp lệ.", ToastKind.Warning);
                return;
            }

            try
            {
                int maKh = Convert.ToInt32(CboKhachHang.SelectedValue);
                int maTk = SessionContext.CurrentUser?.MaTaiKhoan ?? 1;
                int newId = _phieuDal.DatSanAnToan(maKh, maSan, maTk, bd, kt, TxtGhiChu.Text);

                AppEvents.RaiseDataChanged("PhieuDatSan");
                AppEvents.ShowToast("Đặt sân thành công", $"Đã tạo Phiếu #{newId} ({bd:dd/MM HH:mm}–{kt:HH:mm}).", ToastKind.Success);
                DpScheduleDate.SelectedDate = bd.Date;
                RenderGantt();
                LoadAllBookingsGrid();
                RecalculatePriceAndConflict();
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Không thể đặt sân", ex.Message, ToastKind.Error);
                RecalculatePriceAndConflict();
            }
        }

        private void BtnUpdateBooking_Click(object sender, RoutedEventArgs e)
        {
            if (!_editingBookingId.HasValue || !TryGetSelectedRange(out int maSan, out DateTime bd, out DateTime kt)) return;
            try
            {
                string st = (CboTrangThai.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Đã đặt";
                _phieuDal.CapNhatPhieu(_editingBookingId.Value, maSan, bd, kt, st, TxtGhiChu.Text);
                AppEvents.RaiseDataChanged("PhieuDatSan");
                AppEvents.ShowToast("Cập nhật thành công", $"Đã cập nhật Phiếu #{_editingBookingId.Value}.", ToastKind.Success);
                RenderGantt();
                LoadAllBookingsGrid();
                RecalculatePriceAndConflict();
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi cập nhật phiếu", ex.Message, ToastKind.Error);
            }
        }

        private void BtnCancelBooking_Click(object sender, RoutedEventArgs e)
        {
            if (!_editingBookingId.HasValue) return;
            if (MessageBox.Show($"Bạn có chắc muốn hủy Phiếu đặt sân #{_editingBookingId.Value}? (Các dịch vụ đã gọi sẽ được tự động hoàn kho.)",
                "Xác nhận hủy phiếu", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            try
            {
                _phieuDal.HuyPhieu(_editingBookingId.Value);
                AppEvents.RaiseDataChanged("ALL");
                AppEvents.ShowToast("Đã hủy phiếu đặt sân", $"Phiếu #{_editingBookingId.Value} đã chuyển sang 'Đã hủy'.", ToastKind.Info);
                BtnResetForm_Click(null, null);
                LoadLookupCombos();
                RenderGantt();
                LoadAllBookingsGrid();
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Không thể hủy phiếu", ex.Message, ToastKind.Error);
            }
        }

        private void BtnGoPos_Click(object sender, RoutedEventArgs e)
        {
            if (_editingBookingId.HasValue) AppEvents.NavigateTo("PosBilling", _editingBookingId.Value);
        }

        private void BtnResetForm_Click(object sender, RoutedEventArgs e)
        {
            _editingBookingId = null;
            TxtFormHeading.Text = "Tạo phiếu đặt sân mới";
            TxtFormSub.Text = "Kiểm tra trùng lịch tức thì qua SQL Server";
            CboKhachHang.IsEnabled = true;
            CboTrangThai.IsEnabled = false;
            BtnCreateBooking.IsEnabled = true;
            BtnUpdateBooking.IsEnabled = false;
            BtnCancelBooking.IsEnabled = false;
            BtnGoPos.IsEnabled = false;
            TxtGhiChu.Text = "";
            SelectComboItemByText(CboTrangThai, "Đã đặt");
            RecalculatePriceAndConflict();
        }

        private void DpScheduleDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            DpBookingDate.SelectedDate = DpScheduleDate.SelectedDate;
            RenderGantt();
        }

        private void CboFilterLoaiSan_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitializing) RenderGantt();
        }

        private void BtnQuickToday_Click(object sender, RoutedEventArgs e) => SelectDate(DateTime.Today);
        private void BtnQuickTomorrow_Click(object sender, RoutedEventArgs e) => SelectDate(DateTime.Today.AddDays(1));
        private void BtnQuickSampleDate_Click(object sender, RoutedEventArgs e) => SelectDate(new DateTime(2026, 12, 14));

        private void BookingInput_Changed(object sender, EventArgs e) => RecalculatePriceAndConflict();
        private void TxtSearchBooking_TextChanged(object sender, TextChangedEventArgs e) { if (!_isInitializing) LoadAllBookingsGrid(); }
        private void CboSearchStatus_SelectionChanged(object sender, SelectionChangedEventArgs e) { if (!_isInitializing) LoadAllBookingsGrid(); }
        private void BtnSearchBooking_Click(object sender, RoutedEventArgs e) => LoadAllBookingsGrid();

        private void DgAllBookings_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgAllBookings.SelectedItem is DataRowView drv)
            {
                PopulateFormFromRow(drv.Row);
            }
        }

        private static string FormatMinutes(int mins) => $"{mins / 60:00}:{mins % 60:00}";

        private static void SelectTime(ComboBox cbo, string hhmm)
        {
            foreach (object item in cbo.Items)
            {
                if (string.Equals(item.ToString(), hhmm, StringComparison.OrdinalIgnoreCase))
                {
                    cbo.SelectedItem = item;
                    return;
                }
            }
            if (!string.IsNullOrWhiteSpace(hhmm) && TimeSpan.TryParse(hhmm, out _))
            {
                cbo.Items.Add(hhmm);
                cbo.SelectedItem = hhmm;
                return;
            }
            if (cbo.Items.Count > 0) cbo.SelectedIndex = 0;
        }

        private static void SelectComboItemByText(ComboBox cbo, string text)
        {
            foreach (object item in cbo.Items)
            {
                string content = (item as ComboBoxItem)?.Content?.ToString() ?? item.ToString();
                if (string.Equals(content, text, StringComparison.OrdinalIgnoreCase))
                {
                    cbo.SelectedItem = item;
                    return;
                }
            }
        }
    }
}
