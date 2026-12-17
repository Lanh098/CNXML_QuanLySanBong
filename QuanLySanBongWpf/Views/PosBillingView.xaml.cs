using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using QuanLySanBongWpf.Business;
using QuanLySanBongWpf.DataAccess;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Views
{
    public partial class PosBillingView : UserControl
    {
        private readonly PhieuDatSanDal _phieuDal = new PhieuDatSanDal();
        private readonly DichVuDal _dichVuDal = new DichVuDal();
        private readonly ChiTietDichVuDal _ctdvDal = new ChiTietDichVuDal();
        private readonly HoaDonDal _hoaDonDal = new HoaDonDal();
        private readonly XsltTransformService _xsltService = new XsltTransformService();

        private readonly int? _initialBookingId;
        private int? _selectedBookingId;
        private decimal _currentPitchFee;
        private decimal _currentServiceFee;
        private int? _lastCreatedInvoiceId;

        public PosBillingView(object parameter = null)
        {
            InitializeComponent();
            if (parameter is int id) _initialBookingId = id;
            Loaded += (s, e) =>
            {
                UpdateResponsiveLayout(ActualWidth);
                RefreshAll(_initialBookingId);
            };
            SizeChanged += (s, e) => UpdateResponsiveLayout(e.NewSize.Width);
        }

        private void UpdateResponsiveLayout(double width)
        {
            if (width <= 0 || PosCheckoutColumn == null) return;
            PosCheckoutColumn.Width = new GridLength(width < 940 ? 335 : (width < 1100 ? 372 : 400));
        }

        private void RefreshAll(int? selectBookingId = null)
        {
            try
            {
                DataTable unpaid = _phieuDal.GetChuaLapHoaDon();
                DgUnpaidBookings.ItemsSource = unpaid.DefaultView;
                DgInvoiceHistory.ItemsSource = _hoaDonDal.GetDanhSachDayDu().DefaultView;
                LoadServiceDropdown();

                if (selectBookingId.HasValue)
                {
                    foreach (DataRowView drv in unpaid.DefaultView)
                    {
                        if (Convert.ToInt32(drv["MaDatSan"]) == selectBookingId.Value)
                        {
                            DgUnpaidBookings.SelectedItem = drv;
                            break;
                        }
                    }
                }
                else if (unpaid.Rows.Count > 0 && DgUnpaidBookings.SelectedItem == null)
                {
                    DgUnpaidBookings.SelectedIndex = 0;
                }
                else if (unpaid.Rows.Count == 0)
                {
                    ClearSelectedBooking();
                }
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi tải dữ liệu hóa đơn", ex.Message, ToastKind.Error);
            }
        }

        private void LoadServiceDropdown()
        {
            DataTable dtDv = _dichVuDal.GetDangKinhDoanh();
            var list = new List<ComboOption>();
            foreach (DataRow r in dtDv.Rows)
            {
                int ma = Convert.ToInt32(r["MaDichVu"]);
                decimal gia = Convert.ToDecimal(r["DonGia"]);
                list.Add(new ComboOption
                {
                    Value = ma,
                    Display = $"{r["TenDichVu"]} — {gia:N0} đ/{r["DonViTinh"]} (Tồn: {r["SoLuongTon"]})"
                });
            }
            CboServiceSelect.ItemsSource = list;
            if (list.Count > 0 && CboServiceSelect.SelectedIndex < 0) CboServiceSelect.SelectedIndex = 0;
        }

        private void BtnAddSelectedService_Click(object sender, RoutedEventArgs e)
        {
            if (!_selectedBookingId.HasValue)
            {
                AppEvents.ShowToast("Chưa chọn phiếu", "Hãy chọn một phiếu đặt sân ở bảng trên trước khi thêm dịch vụ.", ToastKind.Warning);
                return;
            }
            if (CboServiceSelect.SelectedValue == null)
            {
                AppEvents.ShowToast("Chưa chọn dịch vụ", "Vui lòng chọn dịch vụ cần thêm.", ToastKind.Warning);
                return;
            }
            if (!int.TryParse(TxtServiceQty.Text.Trim(), out int qty) || qty <= 0)
            {
                AppEvents.ShowToast("Số lượng không hợp lệ", "Vui lòng nhập số lượng > 0.", ToastKind.Warning);
                return;
            }

            try
            {
                int maDv = Convert.ToInt32(CboServiceSelect.SelectedValue);
                _ctdvDal.ThemChiTiet(_selectedBookingId.Value, maDv, qty);
                AppEvents.RaiseDataChanged("ALL");
                AppEvents.ShowToast("Đã thêm dịch vụ", $"Đã thêm số lượng {qty} vào Phiếu #{_selectedBookingId.Value}.", ToastKind.Success);
                TxtServiceQty.Text = "1";
                RefreshAll(_selectedBookingId.Value);
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Không thể thêm dịch vụ", ex.Message, ToastKind.Error);
            }
        }

        private void DgUnpaidBookings_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgUnpaidBookings.SelectedItem is DataRowView drv)
            {
                _selectedBookingId = Convert.ToInt32(drv["MaDatSan"]);
                _currentPitchFee = Convert.ToDecimal(drv["TienSan"]);
                TxtSelectedBookingTitle.Text = $"Phiếu #{_selectedBookingId} — {drv["TenSan"]}";
                TxtSelectedBookingSub.Text = $"Khách: {drv["TenKhachHang"]} ({drv["SoDienThoai"]})";
                LoadServiceCart(_selectedBookingId.Value);
            }
            else
            {
                ClearSelectedBooking();
            }
        }

        private void ClearSelectedBooking()
        {
            _selectedBookingId = null;
            _currentPitchFee = 0;
            _currentServiceFee = 0;
            TxtSelectedBookingTitle.Text = "Chưa chọn phiếu đặt sân";
            TxtSelectedBookingSub.Text = "Tất cả phiếu hiệu lực đã được lập hóa đơn";
            DgServiceCart.ItemsSource = null;
            UpdateBillTotals();
        }

        private void LoadServiceCart(int maDatSan)
        {
            DataTable cart = _ctdvDal.GetTheoMaDatSan(maDatSan);
            DgServiceCart.ItemsSource = cart.DefaultView;
            _currentServiceFee = _ctdvDal.TinhTongTienDichVu(maDatSan);
            UpdateBillTotals();
        }

        private void UpdateBillTotals()
        {
            decimal giamGia = 0;
            if (!string.IsNullOrWhiteSpace(TxtDiscount?.Text) && AppEvents.ParseMoney(TxtDiscount.Text, out decimal parsed) && parsed >= 0)
            {
                giamGia = parsed;
            }
            decimal tong = Math.Max(0, _currentPitchFee + _currentServiceFee - giamGia);
            var vi = CultureInfo.GetCultureInfo("vi-VN");
            TxtBillPitch.Text = string.Format(vi, "{0:N0} đ", _currentPitchFee);
            TxtBillService.Text = string.Format(vi, "{0:N0} đ", _currentServiceFee);
            TxtBillTotal.Text = string.Format(vi, "{0:N0} đ", tong);
        }

        private void TxtDiscount_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (IsLoaded) UpdateBillTotals();
        }

        private void BtnRemoveServiceLine_Click(object sender, RoutedEventArgs e)
        {
            if (!(DgServiceCart.SelectedItem is DataRowView drv))
            {
                AppEvents.ShowToast("Chọn dòng dịch vụ", "Vui lòng chọn một dòng trong danh sách dịch vụ để xóa.", ToastKind.Warning);
                return;
            }
            if (!ConfirmDialog.ShowConfirm(
                this,
                "Xác nhận xóa dịch vụ",
                $"Bạn có chắc chắn muốn xóa '{drv["TenDichVu"]}' khỏi phiếu hiện tại?",
                confirmText: "Xóa dịch vụ",
                cancelText: "Giữ lại",
                kind: ConfirmDialogKind.Danger,
                detailNote: "Số lượng dịch vụ đã chọn sẽ được tự động hoàn trả lại tồn kho."))
                return;

            try
            {
                int maCt = Convert.ToInt32(drv["MaChiTietDichVu"]);
                _ctdvDal.XoaChiTiet(maCt);
                AppEvents.RaiseDataChanged("ALL");
                AppEvents.ShowToast("Đã xóa dịch vụ", $"Đã xóa '{drv["TenDichVu"]}' và hoàn tồn kho.", ToastKind.Info);
                if (_selectedBookingId.HasValue) RefreshAll(_selectedBookingId.Value);
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi xóa dịch vụ", ex.Message, ToastKind.Error);
            }
        }

        private void BtnCheckout_Click(object sender, RoutedEventArgs e)
        {
            if (!_selectedBookingId.HasValue)
            {
                AppEvents.ShowToast("Chưa chọn phiếu", "Vui lòng chọn một phiếu đặt sân để lập hóa đơn.", ToastKind.Warning);
                return;
            }
            decimal giamGia = 0;
            if (!string.IsNullOrWhiteSpace(TxtDiscount.Text) && (!AppEvents.ParseMoney(TxtDiscount.Text, out giamGia) || giamGia < 0))
            {
                AppEvents.ShowToast("Giảm giá không hợp lệ", "Vui lòng nhập số tiền giảm giá >= 0.", ToastKind.Warning);
                return;
            }
            if (giamGia > _currentPitchFee + _currentServiceFee)
            {
                AppEvents.ShowToast("Giảm giá vượt tổng tiền", $"Giảm giá không được lớn hơn {(_currentPitchFee + _currentServiceFee):N0} đ.", ToastKind.Warning);
                return;
            }

            string method = (CboPayMethod.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tiền mặt";

            try
            {
                int maTk = SessionContext.CurrentUser?.MaTaiKhoan ?? 1;
                int hdId = _hoaDonDal.LapHoaDon(_selectedBookingId.Value, maTk, giamGia, method, "Đã thanh toán");
                _lastCreatedInvoiceId = hdId;
                BtnExportLatestInvoiceXslt.IsEnabled = true;

                AppEvents.RaiseDataChanged("ALL");
                AppEvents.ShowToast("Lập hóa đơn thành công", $"Đã tạo Hóa đơn #{hdId}. Bấm 'Xuất Hóa đơn HTML5 (XSLT)' để xem phiếu in.", ToastKind.Success);
                TxtDiscount.Text = "0";
                RefreshAll(null);
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi lập hóa đơn", ex.Message, ToastKind.Error);
            }
        }

        private void BtnExportLatestInvoiceXslt_Click(object sender, RoutedEventArgs e)
        {
            if (_lastCreatedInvoiceId.HasValue) ExportInvoiceXslt(_lastCreatedInvoiceId.Value);
        }

        private void DgInvoiceHistory_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgInvoiceHistory.SelectedItem is DataRowView drv)
            {
                string st = drv["TrangThaiThanhToan"]?.ToString() ?? "";
                BtnConfirmPaid.Visibility = string.Equals(st, "Chưa thanh toán", StringComparison.OrdinalIgnoreCase)
                    ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                BtnConfirmPaid.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnConfirmPaid_Click(object sender, RoutedEventArgs e)
        {
            if (!(DgInvoiceHistory.SelectedItem is DataRowView drv)) return;
            int maHd = Convert.ToInt32(drv["MaHoaDon"]);
            if (!ConfirmDialog.ShowConfirm(
                this,
                "Xác nhận thu đủ tiền hóa đơn",
                $"Xác nhận đã thu đủ tiền cho Hóa đơn #{maHd} ({drv["TenKhachHang"]})?",
                confirmText: "Xác nhận đã thu",
                cancelText: "Để sau",
                kind: ConfirmDialogKind.Primary,
                detailNote: "Hóa đơn sẽ chuyển sang trạng thái 'Đã thanh toán' và hoàn thành phiếu đặt sân."))
                return;

            try
            {
                _hoaDonDal.XacNhanThanhToan(maHd);
                AppEvents.RaiseDataChanged("ALL");
                AppEvents.ShowToast("Đã xác nhận thanh toán", $"Hóa đơn #{maHd} đã chuyển sang 'Đã thanh toán'.", ToastKind.Success);
                RefreshAll(_selectedBookingId);
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi xác nhận thanh toán", ex.Message, ToastKind.Error);
            }
        }

        private void BtnExportSelectedHistoryXslt_Click(object sender, RoutedEventArgs e)
        {
            if (DgInvoiceHistory.SelectedItem is DataRowView drv)
            {
                ExportInvoiceXslt(Convert.ToInt32(drv["MaHoaDon"]));
            }
            else
            {
                AppEvents.ShowToast("Chưa chọn hóa đơn", "Hãy chọn một hóa đơn trong bảng lịch sử để xuất HTML qua XSLT.", ToastKind.Warning);
            }
        }

        private void ExportInvoiceXslt(int maHoaDon)
        {
            try
            {
                string htmlPath = _xsltService.XuatHoaDonThanhToanHtml(maHoaDon);
                _xsltService.MoTrongTrinhDuyet(htmlPath);
                AppEvents.ShowToast("Xuất hóa đơn XSLT thành công", $"Đã chuyển đổi Hóa đơn #{maHoaDon} sang HTML5 bằng HoaDonThanhToan.xslt.");
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi xuất XSLT", ex.Message, ToastKind.Error);
            }
        }

        private void BtnRefreshPos_Click(object sender, RoutedEventArgs e) => RefreshAll(_selectedBookingId);
    }
}
