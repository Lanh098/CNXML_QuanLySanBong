using System;
using System.Globalization;

namespace QuanLySanBongWpf.Utilities
{
    public enum ToastKind
    {
        Success,
        Info,
        Warning,
        Error
    }

    public static class AppEvents
    {
        public static event Action<string> DataChanged;
        public static event Action<string, string, ToastKind> ToastRequested;
        public static event Action<string, object> NavigationRequested;
        public static event Action XmlStateChanged;
        public static event Action UserProfileChanged;

        public static void RaiseDataChanged(string affectedTable)
        {
            DataChanged?.Invoke(affectedTable);
        }

        public static void RaiseXmlStateChanged()
        {
            XmlStateChanged?.Invoke();
        }

        public static void RaiseUserProfileChanged()
        {
            UserProfileChanged?.Invoke();
        }

        public static void ShowToast(string title, string message, ToastKind kind = ToastKind.Success)
        {
            ToastRequested?.Invoke(title, message, kind);
        }

        public static void NavigateTo(string pageKey, object parameter = null)
        {
            NavigationRequested?.Invoke(pageKey, parameter);
        }

        /// <summary>
        /// Chuyển đổi chuỗi tiền VNĐ an toàn không phụ thuộc Culture hệ điều hành
        /// (VD: "250.000", "250,000", "250 000" đều hiểu đúng là 250000).
        /// </summary>
        public static bool ParseMoney(string raw, out decimal value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string cleaned = raw.Replace(".", "").Replace(",", "").Replace(" ", "").Replace("đ", "").Replace("Đ", "").Trim();
            return decimal.TryParse(cleaned, NumberStyles.Integer | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
        }
    }
}
