using BL_E_Order_Auto.Shared.Enums;

namespace BL_E_Order_Auto.Client.Services
{
    /// <summary>
    /// Service managing volatile notification toast states and timing triggers across the client UI framework.
    /// </summary>
    public class ToastService
    {
        public List<ToastMessage> ActiveToasts { get; } = new();

        public event Action? OnToastAdded;
        public event Action? OnToastRemoved;

        public void ShowSuccess(string message, ToastPosition position = ToastPosition.TopRight, string cssClass = "bg-success text-white")
        {
            AddToast(message, "Success", cssClass, position);
        }

        public void ShowError(string message, ToastPosition position = ToastPosition.TopRight, string cssClass = "bg-danger text-white")
        {
            AddToast(message, "Error", cssClass, position);
        }
        public void ShowWarning(string message, ToastPosition position = ToastPosition.TopRight, string cssClass = "bg-warning text-dark")
        {
            AddToast(message, "Warning", cssClass, position);
        }

        public void ShowInfo(string message, ToastPosition position = ToastPosition.TopRight, string cssClass = "bg-info text-dark")
        {
            AddToast(message, "Information", cssClass, position);
        }

        private void AddToast(string message, string title, string cssClass, ToastPosition position, int durationMs = 4000)
        {
            var toast = new ToastMessage
            {
                Message = message,
                Title = title,
                CssClass = cssClass,
                Position = position,
                DurationMs = durationMs
            };

            ActiveToasts.Add(toast);
            OnToastAdded?.Invoke();

            _ = RemoveToastAfterDelayAsync(toast, durationMs);
        }

        private async Task RemoveToastAfterDelayAsync(ToastMessage toast, int delayMs)
        {
            await Task.Delay(delayMs);
            if (ActiveToasts.Contains(toast))
            {
                ActiveToasts.Remove(toast);
                OnToastRemoved?.Invoke();
            }
        }

        public void ClearToast(Guid id)
        {
            var toast = ActiveToasts.FirstOrDefault(t => t.Id == id);
            if (toast != null)
            {
                ActiveToasts.Remove(toast);
                OnToastRemoved?.Invoke();
            }
        }

        public class ToastMessage
        {
            public Guid Id { get; set; } = Guid.NewGuid();
            public string Title { get; set; } = "Notification";
            public string Message { get; set; } = string.Empty;
            public string CssClass { get; set; } = "bg-primary text-white";
            public ToastPosition Position { get; set; } = ToastPosition.TopRight;
            public int DurationMs { get; set; } = 4000;
            public DateTime Timestamp { get; set; } = DateTime.Now;
        }
    }
}
