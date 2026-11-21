using BatteryReminder.Core.Services;
using Microsoft.Toolkit.Uwp.Notifications;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace BatteryReminder.App.Services;

public class WindowsNotificationService : INotificationService
{
    public string? LastError { get; private set; }
    private const string AppUserModelId = "BatteryReminder.App";

    public void ShowBatteryAlert(int batteryLevel, int threshold, bool playSound)
    {
        LastError = null;
        try
        {
            var content = new ToastContentBuilder()
                .AddArgument("action", "battery-alert")
                .AddArgument("batteryLevel", batteryLevel)
                .AddArgument("threshold", threshold)
                .AddText("⚠ Low Battery")
                .AddText($"Battery is at {batteryLevel}%. Please plug in your charger.")
                .AddAppLogoOverride(new Uri("ms-appx:///Assets/Square44x44Logo.png"), ToastGenericAppLogoCrop.Circle);

            if (playSound)
            {
                // Use default notification sound (no audio config = default sound)
            }
            else
            {
                // Explicitly silence the toast
                content.AddAudio(new ToastAudio { Silent = true });
            }

            // Build the toast XML and create notification with explicit AUMID
            var toastXml = content.GetToastContent().GetXml();
            var toastNotification = new ToastNotification(toastXml);
            
            // Explicitly create a notifier with the AppUserModelID
            var notifier = ToastNotificationManager.CreateToastNotifier(AppUserModelId);
            notifier.Show(toastNotification);
        }
        catch (Exception ex)
        {
            LastError = $"Toast failed: {ex.Message}";
            Console.WriteLine($"[Notification] {LastError}");
        }
    }

    public void ShowTestNotification()
    {
        LastError = null;
        try
        {
            var content = new ToastContentBuilder()
                .AddArgument("action", "test-notification")
                .AddText("✅ Test Notification")
                .AddText("BatteryReminder notification system is working correctly.")
                .AddAppLogoOverride(new Uri("ms-appx:///Assets/Square44x44Logo.png"), ToastGenericAppLogoCrop.Circle);

            // Build the toast XML and create notification with explicit AUMID
            var toastXml = content.GetToastContent().GetXml();
            var toastNotification = new ToastNotification(toastXml);
            
            // Explicitly create a notifier with the AppUserModelID
            var notifier = ToastNotificationManager.CreateToastNotifier(AppUserModelId);
            notifier.Show(toastNotification);
        }
        catch (Exception ex)
        {
            LastError = $"Toast failed: {ex.Message}";
            Console.WriteLine($"[Notification] {LastError}");
        }
    }
}