using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Controls
{
    public partial class ToastNotification : UserControl
    {
        private readonly DispatcherTimer _timer;

        public ToastNotification()
        {
            InitializeComponent();
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.8) };
            _timer.Tick += (s, e) =>
            {
                _timer.Stop();
                Visibility = Visibility.Collapsed;
            };
        }

        public void Show(string title, string message, ToastKind kind = ToastKind.Success)
        {
            TxtTitle.Text = title ?? "";
            TxtMessage.Text = message ?? "";

            string accentKey = "PrimaryBrush";
            string softKey = "PrimarySoftBrush";
            string iconKey = "IconCheck";

            switch (kind)
            {
                case ToastKind.Info:
                    accentKey = "InfoBrush";
                    softKey = "InfoSoftBrush";
                    iconKey = "IconXmlCode";
                    break;
                case ToastKind.Warning:
                    accentKey = "WarningBrush";
                    softKey = "WarningSoftBrush";
                    iconKey = "IconAlert";
                    break;
                case ToastKind.Error:
                    accentKey = "DangerBrush";
                    softKey = "DangerSoftBrush";
                    iconKey = "IconShieldAlert";
                    break;
            }

            AccentBar.SetResourceReference(Border.BackgroundProperty, accentKey);
            IconBadge.SetResourceReference(Border.BackgroundProperty, softKey);
            IconPath.SetResourceReference(System.Windows.Shapes.Path.StrokeProperty, accentKey);
            if (Application.Current != null && Application.Current.TryFindResource(iconKey) is Geometry g)
            {
                IconPath.Data = g;
            }

            Visibility = Visibility.Visible;
            _timer.Stop();
            _timer.Start();
        }
    }
}
