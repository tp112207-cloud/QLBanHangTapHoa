using System;
using System.Collections.Generic;
using System.Timers;

namespace QLBanHang.Web.Services
{
    public enum ToastKind { Success, Warning, Error, Info }

    public class ToastItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public ToastKind Kind { get; set; } = ToastKind.Success;
    }

    public class ToastService
    {
        private readonly List<ToastItem> _items = new();
        public IReadOnlyList<ToastItem> Items => _items;
        public event Action OnChange;

        public void Success(string message, string title = "Thành công") => Push(title, message, ToastKind.Success);
        public void Warning(string message, string title = "Lưu ý") => Push(title, message, ToastKind.Warning);
        public void Error(string message, string title = "Lỗi thao tác") => Push(title, message, ToastKind.Error);
        public void Info(string message, string title = "Thông báo") => Push(title, message, ToastKind.Info);

        public void Push(string title, string message, ToastKind kind)
        {
            var item = new ToastItem { Title = title, Message = message ?? string.Empty, Kind = kind };
            lock (_items)
            {
                if (_items.Count >= 4) _items.RemoveAt(0);
                _items.Add(item);
            }
            OnChange?.Invoke();

            var timer = new System.Timers.Timer(2800) { AutoReset = false };
            timer.Elapsed += (_, __) =>
            {
                Remove(item.Id);
                timer.Dispose();
            };
            timer.Start();
        }

        public void Remove(Guid id)
        {
            bool changed;
            lock (_items)
            {
                changed = _items.RemoveAll(x => x.Id == id) > 0;
            }
            if (changed) OnChange?.Invoke();
        }
    }
}
