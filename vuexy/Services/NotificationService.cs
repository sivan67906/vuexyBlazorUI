
using System;

namespace vuexy.Services
{
    public class NotificationService
    {
        public event Action<string, string>? OnNotify; // title, message

        public void Notify(string title, string message)
        {
            OnNotify?.Invoke(title, message);
        }
    }
}
