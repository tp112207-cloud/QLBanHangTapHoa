using System;

namespace QLBanHang.Web.Services
{
    public class UiPreferenceState
    {
        public bool IsDarkMode { get; private set; }
        public bool SoundEnabled { get; private set; } = true;
        public string ShopName { get; private set; } = "Tạp Hóa Thanh Trúc";
        public bool ChatOpen { get; set; }
        public bool ChangePasswordOpen { get; set; }
        public string PageTitle { get; private set; } = "Tổng quan hoạt động cửa hàng";

        public event Action OnChange;

        public void SetTheme(bool isDark)
        {
            if (IsDarkMode == isDark) return;
            IsDarkMode = isDark;
            Notify();
        }

        public void SetSound(bool enabled)
        {
            if (SoundEnabled == enabled) return;
            SoundEnabled = enabled;
            Notify();
        }

        public void SetShopName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            if (ShopName == name.Trim()) return;
            ShopName = name.Trim();
            Notify();
        }

        public void SetPageTitle(string title)
        {
            if (PageTitle == title) return;
            PageTitle = title ?? "Tạp Hóa Thanh Trúc";
            Notify();
        }

        public void ToggleChat(bool? open = null)
        {
            ChatOpen = open ?? !ChatOpen;
            Notify();
        }

        public void Notify() => OnChange?.Invoke();
    }
}
