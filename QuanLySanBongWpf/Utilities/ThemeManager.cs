using System;
using System.Linq;
using System.Windows;

namespace QuanLySanBongWpf.Utilities
{
    public static class ThemeManager
    {
        public static bool IsDark { get; private set; } = false;

        public static event Action<bool> ThemeChanged;

        public static void ApplyTheme(bool dark)
        {
            IsDark = dark;
            if (Application.Current == null) return;

            var merged = Application.Current.Resources.MergedDictionaries;
            string targetSource = dark
                ? "pack://application:,,,/QuanLySanBongWpf;component/Themes/DarkTheme.xaml"
                : "pack://application:,,,/QuanLySanBongWpf;component/Themes/LightTheme.xaml";

            var existing = merged.FirstOrDefault(d =>
                d.Source != null &&
                (d.Source.OriginalString.EndsWith("LightTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
                 d.Source.OriginalString.EndsWith("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase)));

            var newDict = new ResourceDictionary { Source = new Uri(targetSource, UriKind.Absolute) };

            if (existing != null)
            {
                int idx = merged.IndexOf(existing);
                merged.RemoveAt(idx);
                merged.Insert(idx, newDict);
            }
            else
            {
                merged.Insert(0, newDict);
            }

            ThemeChanged?.Invoke(IsDark);
        }

        public static void ToggleTheme() => ApplyTheme(!IsDark);
    }
}
