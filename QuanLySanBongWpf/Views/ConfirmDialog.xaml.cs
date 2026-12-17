using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace QuanLySanBongWpf.Views
{
    public enum ConfirmDialogKind
    {
        Danger,
        Warning,
        Primary,
        Info
    }

    public partial class ConfirmDialog : Window
    {
        public ConfirmDialog()
        {
            InitializeComponent();
            PreviewKeyDown += ConfirmDialog_PreviewKeyDown;
        }

        private void ConfirmDialog_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                DialogResult = false;
                Close();
                e.Handled = true;
            }
        }

        private void Configure(string title, string message, string confirmText, string cancelText,
            ConfirmDialogKind kind, string detailNote, bool alertOnly)
        {
            Title = title;
            TxtTitle.Text = title;
            TxtMessage.Text = message;

            if (!string.IsNullOrWhiteSpace(detailNote))
            {
                TxtNote.Text = detailNote;
                NoteBorder.Visibility = Visibility.Visible;
            }
            else
            {
                NoteBorder.Visibility = Visibility.Collapsed;
            }

            BtnConfirm.Content = string.IsNullOrWhiteSpace(confirmText) ? "Xác nhận" : confirmText;
            BtnCancel.Content = string.IsNullOrWhiteSpace(cancelText) ? "Hủy bỏ" : cancelText;
            BtnCancel.Visibility = alertOnly ? Visibility.Collapsed : Visibility.Visible;

            if (alertOnly)
            {
                BtnConfirm.IsDefault = true;
                BtnConfirm.Margin = new Thickness(0);
            }
            else
            {
                // Avoid accidental Enter confirmation on destructive actions
                BtnConfirm.IsDefault = kind == ConfirmDialogKind.Primary || kind == ConfirmDialogKind.Info;
            }

            ApplyVisualStyle(kind);

            // Clamp dialog width to fit even very narrow screens cleanly
            Rect work = SystemParameters.WorkArea;
            Width = Math.Min(476, Math.Max(320, work.Width - 24));
        }

        private void ApplyVisualStyle(ConfirmDialogKind kind)
        {
            string accentKey;
            string softKey;
            string iconKey;
            string buttonStyleKey;

            switch (kind)
            {
                case ConfirmDialogKind.Primary:
                    accentKey = "PrimaryBrush";
                    softKey = "PrimarySoftBrush";
                    iconKey = "IconCheck";
                    buttonStyleKey = "PrimaryButtonStyle";
                    break;
                case ConfirmDialogKind.Info:
                    accentKey = "InfoBrush";
                    softKey = "InfoSoftBrush";
                    iconKey = "IconShieldCheck";
                    buttonStyleKey = "InfoButtonStyle";
                    break;
                case ConfirmDialogKind.Warning:
                    accentKey = "WarningBrush";
                    softKey = "WarningSoftBrush";
                    iconKey = "IconAlert";
                    buttonStyleKey = "PrimaryButtonStyle";
                    break;
                default:
                    accentKey = "DangerBrush";
                    softKey = "DangerSoftBrush";
                    iconKey = "IconAlert";
                    buttonStyleKey = "DangerButtonStyle";
                    break;
            }

            AccentTopBar.SetResourceReference(Border.BackgroundProperty, accentKey);
            IconContainer.SetResourceReference(Border.BackgroundProperty, softKey);
            IconPath.SetResourceReference(System.Windows.Shapes.Path.StrokeProperty, accentKey);

            if (TryFindResource(iconKey) is Geometry g)
            {
                IconPath.Data = g;
            }

            if (TryFindResource(buttonStyleKey) is Style btnStyle)
            {
                BtnConfirm.Style = btnStyle;
            }
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                try { DragMove(); } catch { }
            }
        }

        private void BtnConfirm_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private static Window ResolveOwner(DependencyObject ownerSource)
        {
            Window owner = ownerSource != null ? Window.GetWindow(ownerSource) : null;
            if (owner == null && Application.Current != null)
            {
                foreach (Window w in Application.Current.Windows)
                {
                    if (w != null && w.IsVisible && w.IsActive)
                    {
                        owner = w;
                        break;
                    }
                }
                if (owner == null && Application.Current.MainWindow != null && Application.Current.MainWindow.IsVisible)
                {
                    owner = Application.Current.MainWindow;
                }
            }
            return owner;
        }

        public static bool ShowConfirm(
            DependencyObject ownerSource,
            string title,
            string message,
            string confirmText = "Xác nhận",
            string cancelText = "Hủy bỏ",
            ConfirmDialogKind kind = ConfirmDialogKind.Danger,
            string detailNote = null)
        {
            Window owner = ResolveOwner(ownerSource);
            var dlg = new ConfirmDialog();
            dlg.Configure(title, message, confirmText, cancelText, kind, detailNote, alertOnly: false);

            if (owner != null && owner.IsVisible)
            {
                dlg.Owner = owner;
                dlg.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                dlg.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            var mainWin = owner as MainWindow;
            try
            {
                mainWin?.SetModalDim(true);
                return dlg.ShowDialog() == true;
            }
            finally
            {
                mainWin?.SetModalDim(false);
            }
        }

        public static void ShowAlert(
            DependencyObject ownerSource,
            string title,
            string message,
            string okText = "Đóng",
            ConfirmDialogKind kind = ConfirmDialogKind.Warning)
        {
            Window owner = ResolveOwner(ownerSource);
            var dlg = new ConfirmDialog();
            dlg.Configure(title, message, okText, null, kind, detailNote: null, alertOnly: true);

            if (owner != null && owner.IsVisible)
            {
                dlg.Owner = owner;
                dlg.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                dlg.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            var mainWin = owner as MainWindow;
            try
            {
                mainWin?.SetModalDim(true);
                dlg.ShowDialog();
            }
            finally
            {
                mainWin?.SetModalDim(false);
            }
        }
    }
}
