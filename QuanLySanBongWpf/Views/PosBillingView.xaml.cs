using System;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using QuanLySanBongWpf.Business;
using QuanLySanBongWpf.DataAccess;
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
            Loaded += (s, e) => RefreshAll(_initialBookingId);
        }

        private void RefreshAll(int? selectBookingId = null)
        {
            try
            {
                DataTable unpaid = _phieuDal.GetChuaLapHoaDon();
                DgUnpaidBookings.ItemsSource = unpaid.DefaultView;
                DgInvoiceHistory.ItemsSource = _hoaDonDal.GetDanhSachDayDu().DefaultView;
                RenderServiceTiles();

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
                AppEvents.ShowToast("Lỗi tải dữ liệu POS", ex.Message, ToastKind.Error);
            }
        }

        private void RenderServiceTiles()
        {
            ServiceTilesGrid.Children.Clear();
            DataTable dtDv = _dichVuDal.GetDangKinhDoanh();
            foreach (DataRow r in dtDv.Rows)
            {
                int maDv = Convert.ToInt32(r["MaDichVu"]);
                string ten = r["TenDichVu"].ToString();
                string dvt = r["DonViTinh"].ToString();
                decimal gia = Convert.ToDecimal(r["DonGia"]);
                int ton = Convert.ToInt32(r["SoLuongTon"]);

                var tile = new Border
                {
                    Margin = new Thickness(0, 0, 8, 8),
                    CornerRadius = new CornerRadius(10),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(11, 9, 11, 9)
                };
                tile.SetResourceReference(Border.BackgroundProperty, "SurfaceSubtleBrush");
                tile.SetResourceReference(Border.BorderBrushProperty, "BorderBrushDefault");

                var stack = new StackPanel();
                var nameTb = new TextBlock
                {
                    Text = ten,
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                nameTb.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
                stack.Children.Add(nameTb);

                var metaRow = new DockPanel { Margin = new Thickness(0, 4, 0, 8) };
                var stockTb = new TextBlock { Text = $"Tồn: {ton}", FontSize = 11 };
                stockTb.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
                DockPanel.SetDock(stockTb, Dock.Right);
                metaRow.Children.Add(stockTb);

                var priceTb = new TextBlock
                {
                    Text = $"{gia:N0} đ/{dvt}",
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold
                };
                priceTb.SetResourceReference(TextBlock.ForegroundProperty, "PrimaryBrush");
                metaRow.Children.Add(priceTb);
                stack.Children.Add(metaRow);

                var btnAdd = new Button
                {
                    Content = "+ Thêm vào phiếu",
                    Style = (Style)FindResource("SecondaryButtonStyle"),
                    MinHeight = 29,
                    Padding = new Thickness(8, 3, 8, 3),
                    FontSize = 11.5
                };
                btnAdd.Click += (s, e) => QuickAddService(maDv, ten);
                stack.Children.Add(btnAdd);

                tile.Child = stack;
                ServiceTilesGrid.Children.Add(tile);
            }
        }

        private void QuickAddService(int maDichVu, string tenDv)
        {
            if (!_selectedBookingId.HasValue)
            {
                AppEvents.ShowToast("Chưa chọn phiếu", "Hãy chọn một phiếu đặt sân ở bảng trên trước khi gọi dịch vụ.", ToastKind.Warning);
                return;
            }
            int qty = 1;
            if (CboQuickQty.SelectedItem is ComboBoxItem ci && int.TryParse(ci.Content?.ToString(), out int parsed)) qty = parsed;

            try
            {
                _ctdvDal.ThemChiTiet(_selectedBookingId.Value, maDichVu, qty);
                AppEvents.RaiseDataChanged("ALL");
                AppEvents.ShowToast("Đã thêm dịch vụ POS", $"+{qty} {tenDv} vào Phiếu #{_selectedBookingId.Value}.", ToastKind.Success);
                int currentId = _selectedBookingId.Value;
                RefreshAll(currentId);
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
            decimal giam = decimal.TryParse(TxtDiscount.Text.Replace(",", "").Replace(".", "").Trim(), out decimal g) && g >= 0 ? g : 0;
            decimal total = Math.Max(0, _currentPitchFee + _currentServiceFee - giam);
            var vi = CultureInfo.GetCultureInfo("vi-VN");
            TxtBillPitch.Text = string.Format(vi, "{0:N0} đ", _currentPitchFee);
            TxtBillService.Text = string.Format(vi, "{0:N0} đ", _currentServiceFee);
            TxtBillTotal.Text = string.Format(vi, "{0:N0} đ", total);
        }

        private void TxtDiscount_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (IsLoaded) UpdateBillTotals();
        }

        private void BtnRemoveServiceLine_Click(object sender, RoutedEventArgs e)
        {
            if (!(DgServiceCart.SelectedItem is DataRowView drv))
            {
                AppEvents.ShowToast("Chọn dòng dịch vụ", "Vui lòng chọn một dòng trong giỏ dịch vụ để xóa.", ToastKind.Warning);
                return;
            }
            if (MessageBox.Show($"Bạn có chắc muốn xóa '{drv["TenDichVu"]}' khỏi phiếu và hoàn lại tồn kho?",
                "Xác nhận xóa dịch vụ", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                int maCt = Convert.ToInt32(drv["MaChiTietDichVu"]);
                _ctdvDal.XoaChiTiet(maCt);
                AppEvents.RaiseDataChanged("ALL");
                AppEvents.ShowToast("Đã xóa & hoàn kho", $"Đã xóa '{drv["TenDichVu"]}' và hoàn tồn kho.", ToastKind.Info);
                if (_selectedBookingId.HasValue)
                {
                    RefreshAll(_selectedBookingId.Value);
                }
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
                AppEvents.ShowToast("Chưa chọn phiếu", "Vui lòng chọn một phiếu đặt sân để thanh toán.", ToastKind.Warning);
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
            string status = (CboPayStatus.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Đã thanh toán";

            try
            {
                int maTk = SessionContext.CurrentUser?.MaTaiKhoan ?? 1;
                int hdId = _hoaDonDal.LapHoaDon(_selectedBookingId.Value, maTk, giamGia, method, status);
                _lastCreatedInvoiceId = hdId;
                BtnExportLatestInvoiceXslt.IsEnabled = true;

                AppEvents.RaiseDataChanged("ALL");
                AppEvents.ShowToast("Lập hóa đơn thành công", $"Đã tạo Hóa đơn #{hdId}. Bạn có thể xuất HTML qua XSLT ngay!", ToastKind.Success);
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
            if (!_lastCreatedInvoiceId.HasValue) return;
            ExportInvoiceXslt(_lastCreatedInvoiceId.Value);
        }

        private void DgInvoiceHistory_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgInvoiceHistory.SelectedItem is DataRowView drv)
            {
                string st = drv["TrangThaiThanhToan"]?.ToString() ?? "";
                BtnConfirmPaid.IsEnabled = string.Equals(st, "Chưa thanh toán", StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                BtnConfirmPaid.IsEnabled = false;
            }
        }

        private void BtnConfirmPaid_Click(object sender, RoutedEventArgs e)
        {
            if (!(DgInvoiceHistory.SelectedItem is DataRowView drv)) return;
            int maHd = Convert.ToInt32(drv["MaHoaDon"]);
            if (MessageBox.Show($"Xác nhận đã thu đủ tiền cho Hóa đơn #{maHd} ({drv["TenKhachHang"]})?",
                "Xác nhận thanh toán", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                _hoaDonDal.XacNhanThanhToan(maHd);
                AppEvents.RaiseDataChanged("ALL");
                AppEvents.ShowToast("Đã xác nhận thanh toán", $"Hóa đơn #{maHd} đã chuyển sang 'Đã thanh toán' và hoàn thành phiếu đặt.", ToastKind.Success);
                RefreshAll(_selectedBookingId);
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi xác nhận thanh toán", ex.Message, ToastKind.Error);
            }
        }

        private void BtnExportSelectedHistoryXslt_Click(object sender, RoutedEventArgs e)
        {
            if (!(DgInvoiceHistory.SelectedItem is DataRowView drv))
            {
                AppEvents.ShowToast("Chọn hóa đơn", "Vui lòng chọn một hóa đơn trong bảng lịch sử.", ToastKind.Warning);
                return;
            }
            ExportInvoiceXslt(Convert.ToInt32(drv["MaHoaDon"]));
        }

        private void ExportInvoiceXslt(int maHoaDon)
        {
            try
            {
                string htmlPath = _xsltService.XuatHoaDonThanhToanHtml(maHoaDon);
                _xsltService.MoTrongTrinhDuyet(htmlPath);
                AppEvents.ShowToast("Xuất XSLT → HTML thành công", $"Đã xuất Hóa đơn #{maHoaDon} bằng HoaDonThanhToan.xslt.", ToastKind.Success);
            }
            catch (Exception ex)
            {
                AppEvents.ShowToast("Lỗi xuất hóa đơn XSLT", ex.Message, ToastKind.Error);
            }
        }

        private void BtnRefreshPos_Click(object sender, RoutedEventArgs e) => RefreshAll(_selectedBookingId);
    }
}
