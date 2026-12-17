using System;
using System.Windows;
using System.Windows.Markup;
using QuanLySanBongWpf.Business;
using QuanLySanBongWpf.Utilities;
using QuanLySanBongWpf.Views;

namespace QuanLySanBongWpf
{
    public partial class App : Application
    {
        protected override void OnExit(ExitEventArgs e)
        {
            LocalXmlHttpServer.Instance.Stop();
            base.OnExit(e);
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            FrameworkElement.LanguageProperty.OverrideMetadata(
                typeof(FrameworkElement),
                new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("vi-VN")));
            AppPaths.EnsureDirectories();

            DispatcherUnhandledException += (s, ex) =>
            {
                try
                {
                    ConfirmDialog.ShowAlert(
                        MainWindow,
                        "Thông báo hệ thống",
                        "Đã xảy ra lỗi không mong muốn:\n" + ex.Exception.Message,
                        okText: "Đóng",
                        kind: ConfirmDialogKind.Warning);
                }
                catch
                {
                    MessageBox.Show("Đã xảy ra lỗi không mong muốn:\n" + ex.Exception.Message,
                        "Thông báo hệ thống", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                ex.Handled = true;
            };

            RunSessionLoop();
        }

        private void RunSessionLoop()
        {
            while (true)
            {
                SessionContext.Clear();
                var login = new LoginWindow();
                bool? ok = login.ShowDialog();
                if (ok != true || !SessionContext.IsLoggedIn)
                {
                    Shutdown();
                    return;
                }

                var main = new MainWindow();
                MainWindow = main;
                main.ShowDialog();

                if (!main.RequestedLogout)
                {
                    Shutdown();
                    return;
                }
            }
        }
    }
}
