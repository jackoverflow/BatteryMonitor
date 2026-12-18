using BatteryReminder.Core.Services;
using Microsoft.Toolkit.Uwp.Notifications;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace BatteryReminder.App.Services;

public class WindowsNotificationService : INotificationService
{
    public string? LastError { get; private set; }
    private readonly IToastLogger _toastLogger;
    private const string AppUserModelId = "BatteryReminder.App";

    public WindowsNotificationService(IToastLogger toastLogger)
    {
        _toastLogger = toastLogger;
    }

    public void ShowBatteryAlert(int batteryLevel, int threshold, bool playSound)
    {
        try
        {
            LastError = null;
            var toastContent = new ToastContent()
            {
                Scenario = ToastScenario.Reminder,
                Visual = new ToastVisual()
                {
                    BindingGeneric = new ToastBindingGeneric()
                    {
                        Children =
                        {
                            new AdaptiveText { Text = "⚠ Low Battery" },
                            new AdaptiveText { Text = $"Battery is at {batteryLevel}%. Please plug in your charger." }
                        }
                    }
                },
                Audio = playSound ? null : new ToastAudio { Silent = true }
            };
            var toastXml = toastContent.GetXml();
            var toastNotification = new ToastNotification(toastXml);
            var notifier = ToastNotificationManager.CreateToastNotifier(AppUserModelId);
            notifier.Show(toastNotification);
            _toastLogger.Log($"[Notification] Battery alert toast shown (scenario=Reminder, sound={playSound})");
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            _toastLogger.Log($"[Notification] Toast exception: {ex}");
        }
    }

    public void ShowUnplugAlert(int chargeLevel)
    {
        try
        {
            LastError = null;
            var toastContent = new ToastContent()
            {
                Scenario = ToastScenario.Reminder,
                Visual = new ToastVisual()
                {
                    BindingGeneric = new ToastBindingGeneric()
                    {
                        Children =
                        {
                            new AdaptiveText { Text = "Battery Health Alert" },
                            new AdaptiveText { Text = $"Battery at {chargeLevel}% for extended period. Unplug to preserve health." }
                        }
                    }
                },
                Audio = null
            };
            var toastXml = toastContent.GetXml();
            var toastNotification = new ToastNotification(toastXml);
            var notifier = ToastNotificationManager.CreateToastNotifier(AppUserModelId);
            notifier.Show(toastNotification);
            _toastLogger.Log($"[Toast] Unplug Alert shown: {chargeLevel}%");
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            _toastLogger.Log($"[Toast] Unplug Alert failed: {ex}");
        }
    }

    public void ShowTestNotification()
    {
        try
        {
            LastError = null;
            var toastContent = new ToastContent()
            {
                Scenario = ToastScenario.Reminder,
                Visual = new ToastVisual()
                {
                    BindingGeneric = new ToastBindingGeneric()
                    {
                        Children =
                        {
                            new AdaptiveText { Text = "Battery Reminder" },
                            new AdaptiveText { Text = "✅ Test notification." }
                        }
                    }
                },
                Audio = null
            };
            var toastXml = toastContent.GetXml();
            var toastNotification = new ToastNotification(toastXml);
            var notifier = ToastNotificationManager.CreateToastNotifier(AppUserModelId);
            notifier.Show(toastNotification);
            _toastLogger.Log($"[Notification] Test toast shown (scenario=Reminder)");
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            _toastLogger.Log($"[Notification] Toast exception: {ex}");
        }
    }
}