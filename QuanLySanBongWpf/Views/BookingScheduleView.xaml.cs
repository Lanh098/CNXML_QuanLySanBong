using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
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

        private readonly SanBongDal _sanDal = new SanBongDal();
        private readonly KhachHangDal _khDal = new KhachHangDal();
        private readonly PhieuDatSanDal _phieuDal = new PhieuDatSanDal();

        private readonly int? _initialSanId;
        private int? _editingBookingId;
        private bool _isInitializing = true;
        private readonly Dictionary<int, decimal> _sanPriceMap = new Dictionary<int, decimal>();
        private readonly Dictionary<int, string> _sanStatusMap = new Dictionary<int, string>();

        public BookingScheduleView(object parameter = null)
        {
            InitializeComponent();
            if (parameter is int sanId) _initialSanId = sanId;
            Loaded += BookingScheduleView_Loaded;
            SizeChanged += (s, e) => UpdateResponsiveColumns(e.NewSize.Width);
        }

        private void UpdateResponsiveColumns(double width)
        {
            if (BookingFormColumn == null || width <= 0) return;
            BookingFormColumn.Width = new GridLength(width < 940 ? 316 : (width < 1100 ? 344 : 368));
        }

        private void BookingScheduleView_Loaded(object sender, RoutedEventArgs e)
        {
            _isInitializing = true;
            UpdateResponsiveColumns(ActualWidth);
            PopulateTimeCombos();
            LoadLookupCombos();

            DpBookingDate.SelectedDate = DateTime.Today;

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
            LoadAllBookingsGrid();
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
            CboKhachHang.ItemsSource = dtKh.AsEnumerable().Select(r => new ComboOption
            {
                Value = Convert.ToInt32(r["MaKhachHang"]),
                Display = $"{r["HoTen"]} ({r["SoDienThoai"]})"
            }).ToList();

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

        private void LoadAllBookingsGrid()
        {
            try
            {
                string kw = TxtSearchBooking?.Text?.Trim() ?? "";
                string st = (CboSearchStatus?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tất cả";
                DgAllBookings.ItemsSource = _phieuDal.TimKiem(kw, st).DefaultView;
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi tải danh sách phiếu", ex.Message, ToastKind.Error);
            }
        }

        private void PopulateFormFromRow(DataRow row)
        {
            _isInitializing = true;
            _editingBookingId = Convert.ToInt32(row["MaDatSan"]);
            string st = row["TrangThai"].ToString();
            TxtFormHeading.Text = $"Chỉnh sửa Phiếu #{_editingBookingId}";
            TxtFormSub.Text = $"Khách: {row["TenKhachHang"]} • Trạng thái: {st}";

            CboKhachHang.SelectedValue = Convert.ToInt32(row["MaKhachHang"]);
            CboKhachHang.IsEnabled = false;
            CboSanBong.SelectedValue = Convert.ToInt32(row["MaSan"]);

            DateTime bd = Convert.ToDateTime(row["ThoiGianBatDau"]);
            DateTime kt = Convert.ToDateTime(row["ThoiGianKetThuc"]);
            DpBookingDate.SelectedDate = bd.Date;
            SelectTime(CboStartTime, $"{bd.Hour:00}:{bd.Minute:00}");
            SelectTime(CboEndTime, $"{kt.Hour:00}:{kt.Minute:00}");
            SelectComboItemByText(CboTrangThai, st);
            TxtGhiChu.Text = row["GhiChu"] == DBNull.Value ? "" : row["GhiChu"].ToString();

            bool editable = st != "Hoàn thành" && st != "Đã hủy";
            CboTrangThai.IsEnabled = editable;
            BtnCreateBooking.IsEnabled = false;
            BtnUpdateBooking.IsEnabled = editable;
            BtnCancelBooking.IsEnabled = editable;
            BtnGoPos.IsEnabled = st != "Đã hủy";

            _isInitializing = false;
            RecalculatePriceAndConflict();
        }

        private bool TryGetSelectedRange(out int maSan, out DateTime bd, out DateTime kt)
        {
            maSan = 0; bd = DateTime.MinValue; kt = DateTime.MinValue;
            if (CboSanBong.SelectedValue == null || !DpBookingDate.SelectedDate.HasValue ||
                CboStartTime.SelectedItem == null || CboEndTime.SelectedItem == null)
                return false;

            maSan = Convert.ToInt32(CboSanBong.SelectedValue);
            DateTime day = DpBookingDate.SelectedDate.Value.Date;
            TimeSpan t1 = TimeSpan.Parse(CboStartTime.SelectedItem.ToString());
            TimeSpan t2 = TimeSpan.Parse(CboEndTime.SelectedItem.ToString());
            bd = day.Add(t1);
            kt = day.Add(t2);
            return true;
        }

        private void RecalculatePriceAndConflict()
        {
            if (_isInitializing) return;
            if (!TryGetSelectedRange(out int maSan, out DateTime bd, out DateTime kt)) return;

            double hours = (kt - bd).TotalHours;
            decimal rate = _sanPriceMap.TryGetValue(maSan, out decimal g) ? g : 0;

            if (hours <= 0)
            {
                TxtDurationCalc.Text = "Giờ không hợp lệ";
                TxtPriceCalc.Text = "0 đ";
                SetConflictState(isError: true, "Giờ kết thúc phải lớn hơn giờ bắt đầu.");
                return;
            }

            decimal total = Math.Round((rate * (decimal)(kt - bd).TotalMinutes) / 60m, 0);
            TxtDurationCalc.Text = $"{hours:0.##} giờ × {rate:N0} đ/h";
            TxtPriceCalc.Text = string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:N0} đ", total);

            if (_sanStatusMap.TryGetValue(maSan, out string stSan) && stSan == "Bảo trì")
            {
                SetConflictState(isError: true, "Sân đang trong trạng thái bảo trì — không thể đặt.");
                return;
            }

            try
            {
                DataTable conflicts = _phieuDal.KiemTraTrungLich(maSan, bd, kt, _editingBookingId);
                if (conflicts.Rows.Count > 0)
                {
                    DataRow c = conflicts.Rows[0];
                    DateTime cBd = Convert.ToDateTime(c["ThoiGianBatDau"]);
                    DateTime cKt = Convert.ToDateTime(c["ThoiGianKetThuc"]);
                    SetConflictState(isError: true,
                        $"TRÙNG LỊCH với Phiếu #{c["MaDatSan"]} ({c["TenKhachHang"]}, {cBd:HH:mm}–{cKt:HH:mm}).");
                }
                else
                {
                    SetConflictState(isError: false, "Khung giờ trống • Có thể đặt sân an toàn (SERIALIZABLE).");
                }
            }
            catch (Exception ex)
            {
                SetConflictState(isError: true, "Không thể kiểm tra lịch: " + ex.Message);
            }
        }

        private void SetConflictState(bool isError, string text)
        {
            TxtConflictMessage.Text = text;
            ConflictBanner.SetResourceReference(Border.BackgroundProperty, isError ? "DangerSoftBrush" : "PrimarySoftBrush");
            ConflictBanner.SetResourceReference(Border.BorderBrushProperty, isError ? "DangerBrush" : "PrimaryBrush");
            ConflictIcon.SetResourceReference(System.Windows.Shapes.Path.StrokeProperty, isError ? "DangerBrush" : "PrimaryBrush");
            TxtConflictMessage.SetResourceReference(TextBlock.ForegroundProperty, isError ? "DangerTextOnSoftBrush" : "PrimaryTextOnSoftBrush");
            if (Application.Current?.TryFindResource(isError ? "IconAlert" : "IconCheck") is Geometry g)
            {
                ConflictIcon.Data = g;
            }
        }

        private void BtnCreateBooking_Click(object sender, RoutedEventArgs e)
        {
            if (CboKhachHang.SelectedValue == null)
            {
                AppEvents.ShowToast("Thiếu thông tin", "Vui lòng chọn khách hàng.", ToastKind.Warning);
                return;
            }
            if (!TryGetSelectedRange(out int maSan, out DateTime bd, out DateTime kt) || kt <= bd)
            {
                AppEvents.ShowToast("Khung giờ không hợp lệ", "Giờ kết thúc phải lớn hơn giờ bắt đầu.", ToastKind.Warning);
                return;
            }

            try
            {
                int maKh = Convert.ToInt32(CboKhachHang.SelectedValue);
                int maTk = SessionContext.CurrentUser?.MaTaiKhoan ?? 1;
                int newId = _phieuDal.DatSanAnToan(maKh, maSan, maTk, bd, kt, TxtGhiChu.Text);
                AppEvents.RaiseDataChanged("PhieuDatSan");
                AppEvents.ShowToast("Đặt sân thành công", $"Đã tạo Phiếu #{newId} ({bd:dd/MM HH:mm}–{kt:HH:mm}).", ToastKind.Success);
                LoadAllBookingsGrid();
                RecalculatePriceAndConflict();
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Không thể đặt sân", ex.Message, ToastKind.Error);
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
            if (!ConfirmDialog.ShowConfirm(
                this,
                "Xác nhận hủy phiếu đặt sân",
                $"Bạn có chắc chắn muốn hủy Phiếu đặt sân #{_editingBookingId.Value}?",
                confirmText: "Xác nhận hủy",
                cancelText: "Giữ lại",
                kind: ConfirmDialogKind.Danger,
                detailNote: "Các dịch vụ đã gọi trong phiếu sẽ được tự động hoàn trả lại tồn kho và khung giờ sẽ được giải phóng."))
                return;
            try
            {
                _phieuDal.HuyPhieu(_editingBookingId.Value);
                AppEvents.RaiseDataChanged("ALL");
                AppEvents.ShowToast("Đã hủy phiếu đặt sân", $"Phiếu #{_editingBookingId.Value} đã chuyển sang 'Đã hủy'.", ToastKind.Info);
                BtnResetForm_Click(null, null);
                LoadLookupCombos();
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
            DgAllBookings.SelectedItem = null;
            SelectComboItemByText(CboTrangThai, "Đã đặt");
            RecalculatePriceAndConflict();
        }

        private void BtnRefreshBookings_Click(object sender, RoutedEventArgs e)
        {
            LoadLookupCombos();
            LoadAllBookingsGrid();
        }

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
