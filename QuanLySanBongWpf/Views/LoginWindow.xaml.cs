using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using QuanLySanBongWpf.DataAccess;
using QuanLySanBongWpf.Models;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Views
{
    public partial class LoginWindow : Window
    {
        private readonly TaiKhoanDal _taiKhoanDal = new TaiKhoanDal();
        private bool _isLoggingIn;

        public LoginWindow()
        {
            InitializeComponent();
            Rect work = SystemParameters.WorkArea;
            if (work.Width > 0 && work.Height > 0)
            {
                if (Width > work.Width - 24) Width = Math.Max(680, work.Width - 24);
                if (Height > work.Height - 24) Height = Math.Max(480, work.Height - 24);
            }
            Loaded += (s, e) =>
            {
                TxtUsername.Text = "admin";
                TxtPassword.Password = "admin123";
                TxtUsername.Focus();
                TxtUsername.SelectAll();
            };
        }

        private void ChipAdmin_Click(object sender, RoutedEventArgs e)
        {
            TxtUsername.Text = "admin";
            TxtPassword.Password = "admin123";
            HideError();
        }

        private void ChipQuanLy_Click(object sender, RoutedEventArgs e)
        {
            TxtUsername.Text = "quanly01";
            TxtPassword.Password = "123456";
            HideError();
        }

        private void ChipStaff_Click(object sender, RoutedEventArgs e)
        {
            TxtUsername.Text = "nhanvien01";
            TxtPassword.Password = "123456";
            HideError();
        }

        private async void Input_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await ThucHienDangNhapAsync();
            }
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e) => await ThucHienDangNhapAsync();

        private async Task ThucHienDangNhapAsync()
        {
            if (_isLoggingIn) return;
            HideError();
            string user = TxtUsername.Text.Trim();
            string pass = TxtPassword.Password;

            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
            {
                ShowError("Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.");
                return;
            }

            _isLoggingIn = true;
            BtnLogin.IsEnabled = false;
            TxtBtnLogin.Text = "Đang kết nối SQL Server...";

            try
            {
                TaiKhoan tk = await Task.Run(() => _taiKhoanDal.DangNhap(user, pass));
                if (tk == null)
                {
                    ShowError("Tên đăng nhập hoặc mật khẩu không chính xác.");
                    return;
                }
                if (!string.Equals(tk.TrangThai, "Hoạt động", StringComparison.OrdinalIgnoreCase))
                {
                    ShowError("Tài khoản này đang bị tạm khóa. Vui lòng liên hệ Quản lý.");
                    return;
                }

                SessionContext.CurrentUser = tk;
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                DbHelper.ResetCachedConnection();
                ShowError("Không thể kết nối SQL Server (kiểm tra App.config hoặc chạy QuanLySanBong.sql): " + ex.Message);
            }
            finally
            {
                _isLoggingIn = false;
                BtnLogin.IsEnabled = true;
                TxtBtnLogin.Text = "Đăng nhập vào hệ thống";
            }
        }

        private void ShowError(string message)
        {
            TxtError.Text = message;
            ErrorBanner.Visibility = Visibility.Visible;
        }

        private void HideError()
        {
            ErrorBanner.Visibility = Visibility.Collapsed;
            TxtError.Text = "";
        }
    }
}
