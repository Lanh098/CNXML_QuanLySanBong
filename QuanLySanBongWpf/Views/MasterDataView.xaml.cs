using System;
using System.Data;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using QuanLySanBongWpf.DataAccess;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Views
{
    public partial class MasterDataView : UserControl
    {
        private readonly SanBongDal _sanDal = new SanBongDal();
        private readonly KhachHangDal _khDal = new KhachHangDal();
        private readonly DichVuDal _dvDal = new DichVuDal();
        private readonly TaiKhoanDal _tkDal = new TaiKhoanDal();

        private int? _selSanId;
        private int? _selKhId;
        private int? _selDvId;
        private int? _selTkId;
        private bool _loaded;

        public MasterDataView()
        {
            InitializeComponent();
            Loaded += (s, e) =>
            {
                UpdateResponsiveColumns(ActualWidth);
                ApplyRolePermissions();
                LoadSanBong();
                LoadKhachHang();
                LoadDichVu();
                if (SessionContext.CanManageAccounts) LoadTaiKhoan();
                _loaded = true;
            };
            SizeChanged += (s, e) => UpdateResponsiveColumns(e.NewSize.Width);
        }

        private void ApplyRolePermissions()
        {
            // Tab Tài khoản chỉ dành cho Admin
            TabTaiKhoan.Visibility = SessionContext.CanManageAccounts ? Visibility.Visible : Visibility.Collapsed;

            // Sân bóng & Dịch vụ: Admin & Quản lý có toàn quyền CRUD; Nhân viên chỉ xem
            bool canCatalog = SessionContext.CanManageCatalog;
            BannerSanReadOnly.Visibility = canCatalog ? Visibility.Collapsed : Visibility.Visible;
            TxtSanTen.IsReadOnly = !canCatalog;
            TxtSanGia.IsReadOnly = !canCatalog;
            TxtSanGhiChu.IsReadOnly = !canCatalog;
            CboSanLoai.IsEnabled = canCatalog;
            CboSanTrangThai.IsEnabled = canCatalog;
            BtnSanAdd.IsEnabled = canCatalog;
            BtnSanUpdate.IsEnabled = canCatalog;
            BtnSanDelete.IsEnabled = canCatalog;
            SanEditActionsRow1.Visibility = canCatalog ? Visibility.Visible : Visibility.Collapsed;
            BtnSanDelete.Visibility = canCatalog ? Visibility.Visible : Visibility.Collapsed;

            BannerDvReadOnly.Visibility = canCatalog ? Visibility.Collapsed : Visibility.Visible;
            TxtDvTen.IsReadOnly = !canCatalog;
            TxtDvDvt.IsReadOnly = !canCatalog;
            TxtDvGia.IsReadOnly = !canCatalog;
            TxtDvTon.IsReadOnly = !canCatalog;
            CboDvTrangThai.IsEnabled = canCatalog;
            BtnDvAdd.IsEnabled = canCatalog;
            BtnDvUpdate.IsEnabled = canCatalog;
            BtnDvDelete.IsEnabled = canCatalog;
            DvEditActionsRow1.Visibility = canCatalog ? Visibility.Visible : Visibility.Collapsed;
            BtnDvDelete.Visibility = canCatalog ? Visibility.Visible : Visibility.Collapsed;

            // Khách hàng: Nhân viên được thêm/sửa nhưng không được xóa
            bool canDelKh = SessionContext.CanDeleteCustomer;
            BannerKhDeleteLocked.Visibility = canDelKh ? Visibility.Collapsed : Visibility.Visible;
            BtnKhDelete.IsEnabled = canDelKh;
            BtnKhDelete.Visibility = canDelKh ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateResponsiveColumns(double width)
        {
            if (width <= 0) return;
            var colWidth = new GridLength(width < 940 ? 290 : (width < 1100 ? 316 : 340));
            if (SanFormCol != null) SanFormCol.Width = colWidth;
            if (KhFormCol != null) KhFormCol.Width = colWidth;
            if (DvFormCol != null) DvFormCol.Width = colWidth;
            if (TkFormCol != null) TkFormCol.Width = colWidth;
        }

        // === SAN BONG ===
        private void LoadSanBong()
        {
            string kw = TxtSearchSan?.Text?.Trim() ?? "";
            string loai = (CboFilterSanType?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tất cả";
            string tt = (CboFilterSanStatus?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Tất cả";
            DgSanBong.ItemsSource = _sanDal.TimKiem(kw, loai, tt).DefaultView;
        }

        private void SanFilter_Changed(object sender, EventArgs e) { if (_loaded) LoadSanBong(); }

        private void DgSanBong_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgSanBong.SelectedItem is DataRowView r)
            {
                _selSanId = Convert.ToInt32(r["MaSan"]);
                TxtSanTen.Text = r["TenSan"].ToString();
                SelectCombo(CboSanLoai, r["LoaiSan"].ToString());
                TxtSanGia.Text = Convert.ToDecimal(r["DonGiaTheoGio"]).ToString("0");
                SelectCombo(CboSanTrangThai, r["TrangThai"].ToString());
                TxtSanGhiChu.Text = r["GhiChu"] == DBNull.Value ? "" : r["GhiChu"].ToString();
            }
        }

        private void BtnSanAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanManageCatalog) { AppEvents.ShowToast("Không có quyền", "Chỉ Admin hoặc Quản lý mới được thêm sân bóng.", ToastKind.Warning); return; }
            if (!TryReadSan(out SanBong san)) return;
            try
            {
                int id = _sanDal.Them(san);
                AppEvents.RaiseDataChanged("SanBong");
                AppEvents.ShowToast("Thêm sân thành công", $"Đã thêm '{san.TenSan}' (Mã #{id}).");
                LoadSanBong(); BtnSanReset_Click(null, null);
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi thêm sân", ex.Message, ToastKind.Error); }
        }

        private void BtnSanUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanManageCatalog) { AppEvents.ShowToast("Không có quyền", "Chỉ Admin hoặc Quản lý mới được cập nhật sân bóng.", ToastKind.Warning); return; }
            if (!_selSanId.HasValue) { AppEvents.ShowToast("Chưa chọn sân", "Hãy chọn một sân trong bảng.", ToastKind.Warning); return; }
            if (!TryReadSan(out SanBong san)) return;
            san.MaSan = _selSanId.Value;
            try
            {
                _sanDal.CapNhat(san);
                AppEvents.RaiseDataChanged("SanBong");
                AppEvents.ShowToast("Cập nhật sân thành công", $"Đã lưu thông tin '{san.TenSan}'.");
                LoadSanBong();
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi cập nhật sân", ex.Message, ToastKind.Error); }
        }

        private void BtnSanDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanManageCatalog) { AppEvents.ShowToast("Không có quyền", "Chỉ Admin hoặc Quản lý mới được xóa sân bóng.", ToastKind.Warning); return; }
            if (!_selSanId.HasValue) { AppEvents.ShowToast("Chưa chọn sân", "Hãy chọn một sân trong bảng để xóa.", ToastKind.Warning); return; }
            if (!ConfirmDialog.ShowConfirm(
                this,
                "Xác nhận xóa sân bóng",
                $"Bạn có chắc chắn muốn xóa sân bóng #{_selSanId.Value} ('{TxtSanTen.Text.Trim()}')?",
                confirmText: "Xóa sân",
                cancelText: "Hủy bỏ",
                kind: ConfirmDialogKind.Danger,
                detailNote: "Thao tác này không thể hoàn tác. Các sân đã có lịch đặt không thể xóa trực tiếp.")) return;
            try
            {
                _sanDal.Xoa(_selSanId.Value);
                AppEvents.RaiseDataChanged("SanBong");
                AppEvents.ShowToast("Đã xóa sân bóng", $"Đã xóa mã sân #{_selSanId.Value}.", ToastKind.Info);
                LoadSanBong(); BtnSanReset_Click(null, null);
            }
            catch (Exception ex) { AppEvents.ShowToast("Không thể xóa sân", ex.Message, ToastKind.Warning); }
        }

        private void BtnSanReset_Click(object sender, RoutedEventArgs e)
        {
            _selSanId = null; TxtSanTen.Text = ""; TxtSanGia.Text = "300000"; TxtSanGhiChu.Text = "";
            DgSanBong.SelectedItem = null;
        }

        private bool TryReadSan(out SanBong san)
        {
            san = null;
            if (string.IsNullOrWhiteSpace(TxtSanTen.Text) || !AppEvents.ParseMoney(TxtSanGia.Text, out decimal gia) || gia <= 0)
            {
                AppEvents.ShowToast("Dữ liệu chưa hợp lệ", "Nhập tên sân và đơn giá/giờ > 0.", ToastKind.Warning);
                return false;
            }
            san = new SanBong
            {
                TenSan = TxtSanTen.Text.Trim(),
                LoaiSan = (CboSanLoai.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Sân 5 người",
                DonGiaTheoGio = gia,
                TrangThai = (CboSanTrangThai.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Sẵn sàng",
                GhiChu = TxtSanGhiChu.Text.Trim()
            };
            return true;
        }

        // === KHACH HANG ===
        private void LoadKhachHang() => DgKhachHang.ItemsSource = _khDal.TimKiem(TxtSearchKh?.Text?.Trim() ?? "").DefaultView;
        private void TxtSearchKh_TextChanged(object sender, TextChangedEventArgs e) { if (_loaded) LoadKhachHang(); }
        private void BtnSearchKh_Click(object sender, RoutedEventArgs e) => LoadKhachHang();

        private void DgKhachHang_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgKhachHang.SelectedItem is DataRowView r)
            {
                _selKhId = Convert.ToInt32(r["MaKhachHang"]);
                TxtKhTen.Text = r["HoTen"].ToString();
                TxtKhSdt.Text = r["SoDienThoai"].ToString();
                TxtKhEmail.Text = r["Email"] == DBNull.Value ? "" : r["Email"].ToString();
                TxtKhDiaChi.Text = r["DiaChi"] == DBNull.Value ? "" : r["DiaChi"].ToString();
            }
        }

        private static readonly Regex PhoneXsdRegex = new Regex(@"^[0-9]{9,15}$", RegexOptions.Compiled);

        private void BtnKhAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateKhachHangInput()) return;
            try
            {
                int id = _khDal.Them(new KhachHang { HoTen = TxtKhTen.Text, SoDienThoai = TxtKhSdt.Text, Email = TxtKhEmail.Text, DiaChi = TxtKhDiaChi.Text });
                AppEvents.RaiseDataChanged("KhachHang");
                AppEvents.ShowToast("Thêm khách hàng thành công", $"Đã thêm '{TxtKhTen.Text.Trim()}' (Mã #{id}).");
                LoadKhachHang(); BtnKhReset_Click(null, null);
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi thêm khách hàng", ex.Message, ToastKind.Error); }
        }

        private void BtnKhUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (!_selKhId.HasValue) { AppEvents.ShowToast("Chưa chọn khách hàng", "Hãy chọn một khách hàng trong bảng.", ToastKind.Warning); return; }
            if (!ValidateKhachHangInput()) return;
            try
            {
                _khDal.CapNhat(new KhachHang { MaKhachHang = _selKhId.Value, HoTen = TxtKhTen.Text, SoDienThoai = TxtKhSdt.Text, Email = TxtKhEmail.Text, DiaChi = TxtKhDiaChi.Text });
                AppEvents.RaiseDataChanged("KhachHang");
                AppEvents.ShowToast("Cập nhật thành công", $"Đã cập nhật khách hàng #{_selKhId.Value}.");
                LoadKhachHang();
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi cập nhật", ex.Message, ToastKind.Error); }
        }

        private bool ValidateKhachHangInput()
        {
            if (string.IsNullOrWhiteSpace(TxtKhTen.Text))
            {
                AppEvents.ShowToast("Thiếu thông tin", "Vui lòng nhập họ tên khách hàng.", ToastKind.Warning);
                return false;
            }
            if (!PhoneXsdRegex.IsMatch(TxtKhSdt.Text.Trim()))
            {
                AppEvents.ShowToast("Số điện thoại sai chuẩn XSD", "Số điện thoại phải gồm 9–15 chữ số (0–9).", ToastKind.Warning);
                return false;
            }
            return true;
        }

        private void BtnKhDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanDeleteCustomer) { AppEvents.ShowToast("Không có quyền", "Chỉ Admin hoặc Quản lý mới được xóa khách hàng.", ToastKind.Warning); return; }
            if (!_selKhId.HasValue) { AppEvents.ShowToast("Chưa chọn khách hàng", "Hãy chọn một khách hàng trong bảng để xóa.", ToastKind.Warning); return; }
            if (!ConfirmDialog.ShowConfirm(
                this,
                "Xác nhận xóa khách hàng",
                $"Bạn có chắc chắn muốn xóa khách hàng #{_selKhId.Value} ('{TxtKhTen.Text.Trim()}')?",
                confirmText: "Xóa khách hàng",
                cancelText: "Hủy bỏ",
                kind: ConfirmDialogKind.Danger,
                detailNote: "Thao tác này không thể hoàn tác.")) return;
            try
            {
                _khDal.Xoa(_selKhId.Value);
                AppEvents.RaiseDataChanged("KhachHang");
                AppEvents.ShowToast("Đã xóa khách hàng", $"Đã xóa mã #{_selKhId.Value}.", ToastKind.Info);
                LoadKhachHang(); BtnKhReset_Click(null, null);
            }
            catch (Exception ex) { AppEvents.ShowToast("Không thể xóa", ex.Message, ToastKind.Warning); }
        }

        private void BtnKhReset_Click(object sender, RoutedEventArgs e)
        {
            _selKhId = null; TxtKhTen.Text = ""; TxtKhSdt.Text = ""; TxtKhEmail.Text = ""; TxtKhDiaChi.Text = "";
            DgKhachHang.SelectedItem = null;
        }

        // === DICH VU ===
        private void LoadDichVu() => DgDichVu.ItemsSource = _dvDal.GetAll().DefaultView;

        private void DgDichVu_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgDichVu.SelectedItem is DataRowView r)
            {
                _selDvId = Convert.ToInt32(r["MaDichVu"]);
                TxtDvTen.Text = r["TenDichVu"].ToString();
                TxtDvDvt.Text = r["DonViTinh"].ToString();
                TxtDvGia.Text = Convert.ToDecimal(r["DonGia"]).ToString("0");
                TxtDvTon.Text = r["SoLuongTon"].ToString();
                SelectCombo(CboDvTrangThai, r["TrangThai"].ToString());
            }
        }

        private void BtnDvAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanManageCatalog) { AppEvents.ShowToast("Không có quyền", "Chỉ Admin hoặc Quản lý mới được thêm dịch vụ.", ToastKind.Warning); return; }
            if (!TryReadDv(out DichVu dv)) return;
            try
            {
                int id = _dvDal.Them(dv);
                AppEvents.RaiseDataChanged("DichVu");
                AppEvents.ShowToast("Thêm dịch vụ thành công", $"Đã thêm '{dv.TenDichVu}' (Mã #{id}).");
                LoadDichVu(); BtnDvReset_Click(null, null);
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi thêm dịch vụ", ex.Message, ToastKind.Error); }
        }

        private void BtnDvUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanManageCatalog) { AppEvents.ShowToast("Không có quyền", "Chỉ Admin hoặc Quản lý mới được cập nhật dịch vụ.", ToastKind.Warning); return; }
            if (!_selDvId.HasValue) { AppEvents.ShowToast("Chưa chọn dịch vụ", "Hãy chọn một dịch vụ trong bảng.", ToastKind.Warning); return; }
            if (!TryReadDv(out DichVu dv)) return;
            dv.MaDichVu = _selDvId.Value;
            try
            {
                _dvDal.CapNhat(dv);
                AppEvents.RaiseDataChanged("DichVu");
                AppEvents.ShowToast("Cập nhật dịch vụ", $"Đã cập nhật '{dv.TenDichVu}'.");
                LoadDichVu();
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi cập nhật", ex.Message, ToastKind.Error); }
        }

        private void BtnDvDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanManageCatalog) { AppEvents.ShowToast("Không có quyền", "Chỉ Admin hoặc Quản lý mới được xóa dịch vụ.", ToastKind.Warning); return; }
            if (!_selDvId.HasValue) { AppEvents.ShowToast("Chưa chọn dịch vụ", "Hãy chọn một dịch vụ trong bảng để xóa.", ToastKind.Warning); return; }
            if (!ConfirmDialog.ShowConfirm(
                this,
                "Xác nhận xóa dịch vụ",
                $"Bạn có chắc chắn muốn xóa dịch vụ #{_selDvId.Value} ('{TxtDvTen.Text.Trim()}')?",
                confirmText: "Xóa dịch vụ",
                cancelText: "Hủy bỏ",
                kind: ConfirmDialogKind.Danger,
                detailNote: "Dịch vụ đã phát sinh trong hóa đơn/phiếu đặt không thể xóa — hãy chuyển sang 'Ngừng kinh doanh'.")) return;
            try
            {
                _dvDal.Xoa(_selDvId.Value);
                AppEvents.RaiseDataChanged("DichVu");
                AppEvents.ShowToast("Đã xóa dịch vụ", $"Đã xóa mã #{_selDvId.Value}.", ToastKind.Info);
                LoadDichVu(); BtnDvReset_Click(null, null);
            }
            catch (Exception ex) { AppEvents.ShowToast("Không thể xóa", ex.Message, ToastKind.Warning); }
        }

        private void BtnDvReset_Click(object sender, RoutedEventArgs e)
        {
            _selDvId = null; TxtDvTen.Text = ""; TxtDvDvt.Text = "Chai"; TxtDvGia.Text = "15000"; TxtDvTon.Text = "50";
            DgDichVu.SelectedItem = null;
        }

        private bool TryReadDv(out DichVu dv)
        {
            dv = null;
            if (string.IsNullOrWhiteSpace(TxtDvTen.Text) || string.IsNullOrWhiteSpace(TxtDvDvt.Text) ||
                !AppEvents.ParseMoney(TxtDvGia.Text, out decimal gia) || gia < 0 ||
                !int.TryParse(TxtDvTon.Text.Trim(), out int ton) || ton < 0)
            {
                AppEvents.ShowToast("Dữ liệu chưa hợp lệ", "Kiểm tra tên, đơn vị tính, giá >= 0 và tồn kho >= 0.", ToastKind.Warning);
                return false;
            }
            dv = new DichVu
            {
                TenDichVu = TxtDvTen.Text.Trim(),
                DonViTinh = TxtDvDvt.Text.Trim(),
                DonGia = gia,
                SoLuongTon = ton,
                TrangThai = (CboDvTrangThai.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Đang kinh doanh"
            };
            return true;
        }

        // === TAI KHOAN ===
        private void LoadTaiKhoan() => DgTaiKhoan.ItemsSource = _tkDal.GetAll().DefaultView;

        private void DgTaiKhoan_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgTaiKhoan.SelectedItem is DataRowView r)
            {
                _selTkId = Convert.ToInt32(r["MaTaiKhoan"]);
                TxtTkUser.Text = r["TenDangNhap"].ToString();
                TxtTkUser.IsEnabled = false;
                TxtTkPass.Password = "";
                TxtTkHoTen.Text = r["HoTen"].ToString();
                TxtTkSdt.Text = r["SoDienThoai"] == DBNull.Value ? "" : r["SoDienThoai"].ToString();
                TxtTkEmail.Text = r["Email"] == DBNull.Value ? "" : r["Email"].ToString();
                SelectCombo(CboTkVaiTro, r["VaiTro"].ToString());
                SelectCombo(CboTkTrangThai, r["TrangThai"].ToString());
            }
        }

        private void BtnTkAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanManageAccounts) { AppEvents.ShowToast("Không có quyền", "Chỉ tài khoản Admin mới được quản lý tài khoản.", ToastKind.Warning); return; }
            string user = TxtTkUser.Text.Trim();
            if (user.Length < 3 || string.IsNullOrWhiteSpace(TxtTkPass.Password) || string.IsNullOrWhiteSpace(TxtTkHoTen.Text))
            { AppEvents.ShowToast("Thiếu thông tin", "Tên đăng nhập (>= 3 ký tự), mật khẩu và họ tên là bắt buộc.", ToastKind.Warning); return; }
            if (!string.IsNullOrWhiteSpace(TxtTkSdt.Text) && !PhoneXsdRegex.IsMatch(TxtTkSdt.Text.Trim()))
            { AppEvents.ShowToast("SĐT sai chuẩn XSD", "Số điện thoại phải gồm 9–15 chữ số (hoặc để trống).", ToastKind.Warning); return; }
            try
            {
                var tk = new TaiKhoan
                {
                    TenDangNhap = user,
                    HoTen = TxtTkHoTen.Text.Trim(),
                    SoDienThoai = TxtTkSdt.Text.Trim(),
                    Email = TxtTkEmail.Text.Trim(),
                    VaiTro = (CboTkVaiTro.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Nhân viên",
                    TrangThai = (CboTkTrangThai.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Hoạt động"
                };
                int id = _tkDal.Them(tk, TxtTkPass.Password);
                AppEvents.RaiseDataChanged("TaiKhoan");
                AppEvents.ShowToast("Thêm tài khoản thành công", $"Đã tạo tài khoản '{tk.TenDangNhap}' (Mã #{id}).");
                LoadTaiKhoan(); BtnTkReset_Click(null, null);
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi thêm tài khoản", ex.Message, ToastKind.Error); }
        }

        private void BtnTkUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanManageAccounts) { AppEvents.ShowToast("Không có quyền", "Chỉ tài khoản Admin mới được cập nhật tài khoản.", ToastKind.Warning); return; }
            if (!_selTkId.HasValue) { AppEvents.ShowToast("Chưa chọn tài khoản", "Hãy chọn một tài khoản trong bảng.", ToastKind.Warning); return; }
            if (string.IsNullOrWhiteSpace(TxtTkHoTen.Text))
            { AppEvents.ShowToast("Thiếu họ tên", "Họ tên tài khoản không được để trống.", ToastKind.Warning); return; }
            if (!string.IsNullOrWhiteSpace(TxtTkSdt.Text) && !PhoneXsdRegex.IsMatch(TxtTkSdt.Text.Trim()))
            { AppEvents.ShowToast("SĐT sai chuẩn XSD", "Số điện thoại phải gồm 9–15 chữ số (hoặc để trống).", ToastKind.Warning); return; }

            string vaiTro = (CboTkVaiTro.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Nhân viên";
            string trangThai = (CboTkTrangThai.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Hoạt động";
            if (SessionContext.CurrentUser != null && _selTkId.Value == SessionContext.CurrentUser.MaTaiKhoan)
            {
                if (trangThai == "Tạm khóa")
                { AppEvents.ShowToast("Không thể tự khóa", "Bạn không thể tự khóa tài khoản đang đăng nhập.", ToastKind.Warning); return; }
                if (!string.Equals(vaiTro, "Admin", StringComparison.OrdinalIgnoreCase))
                { AppEvents.ShowToast("Không thể tự hạ quyền", "Bạn không thể tự hạ quyền tài khoản Admin đang đăng nhập.", ToastKind.Warning); return; }
            }

            try
            {
                var tk = new TaiKhoan
                {
                    MaTaiKhoan = _selTkId.Value,
                    HoTen = TxtTkHoTen.Text.Trim(),
                    SoDienThoai = TxtTkSdt.Text.Trim(),
                    Email = TxtTkEmail.Text.Trim(),
                    VaiTro = vaiTro,
                    TrangThai = trangThai
                };
                _tkDal.CapNhat(tk, string.IsNullOrWhiteSpace(TxtTkPass.Password) ? null : TxtTkPass.Password);
                if (SessionContext.CurrentUser != null && _selTkId.Value == SessionContext.CurrentUser.MaTaiKhoan)
                {
                    SessionContext.CurrentUser.HoTen = tk.HoTen;
                    SessionContext.CurrentUser.VaiTro = tk.VaiTro;
                    AppEvents.RaiseUserProfileChanged();
                }
                AppEvents.RaiseDataChanged("TaiKhoan");
                AppEvents.ShowToast("Cập nhật tài khoản", $"Đã lưu tài khoản #{_selTkId.Value}.");
                LoadTaiKhoan();
            }
            catch (Exception ex) { AppEvents.ShowToast("Lỗi cập nhật", ex.Message, ToastKind.Error); }
        }

        private void BtnTkDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionContext.CanManageAccounts) { AppEvents.ShowToast("Không có quyền", "Chỉ tài khoản Admin mới được xóa tài khoản.", ToastKind.Warning); return; }
            if (!_selTkId.HasValue) { AppEvents.ShowToast("Chưa chọn tài khoản", "Hãy chọn một tài khoản trong bảng để xóa.", ToastKind.Warning); return; }
            if (SessionContext.CurrentUser != null && _selTkId.Value == SessionContext.CurrentUser.MaTaiKhoan)
            { AppEvents.ShowToast("Không thể tự xóa", "Bạn không thể xóa tài khoản đang đăng nhập.", ToastKind.Warning); return; }
            if (!ConfirmDialog.ShowConfirm(
                this,
                "Xác nhận xóa tài khoản",
                $"Bạn có chắc chắn muốn xóa tài khoản #{_selTkId.Value} ('{TxtTkUser.Text.Trim()}')?",
                confirmText: "Xóa tài khoản",
                cancelText: "Hủy bỏ",
                kind: ConfirmDialogKind.Danger,
                detailNote: "Nếu tài khoản đã lập phiếu hoặc hóa đơn, hãy chuyển trạng thái sang 'Tạm khóa'.")) return;
            try
            {
                _tkDal.Xoa(_selTkId.Value);
                AppEvents.RaiseDataChanged("TaiKhoan");
                AppEvents.ShowToast("Đã xóa tài khoản", $"Đã xóa mã #{_selTkId.Value}.", ToastKind.Info);
                LoadTaiKhoan(); BtnTkReset_Click(null, null);
            }
            catch (Exception ex) { AppEvents.ShowToast("Không thể xóa", ex.Message, ToastKind.Warning); }
        }

        private void BtnTkReset_Click(object sender, RoutedEventArgs e)
        {
            _selTkId = null; TxtTkUser.Text = ""; TxtTkUser.IsEnabled = true; TxtTkPass.Password = "";
            TxtTkHoTen.Text = ""; TxtTkSdt.Text = ""; TxtTkEmail.Text = ""; DgTaiKhoan.SelectedItem = null;
        }

        private static void SelectCombo(ComboBox cbo, string text)
        {
            foreach (object item in cbo.Items)
            {
                if (string.Equals((item as ComboBoxItem)?.Content?.ToString(), text, StringComparison.OrdinalIgnoreCase))
                {
                    cbo.SelectedItem = item;
                    return;
                }
            }
        }
    }
}
