using BatteryReminder.Core.Services;
using Microsoft.Toolkit.Uwp.Notifications;

namespace BatteryReminder.App.Services;

public class WindowsNotificationService : INotificationService
{
    public void ShowBatteryAlert(int batteryLevel, int threshold)
    {
        try
        {
            new ToastContentBuilder()
                .AddArgument("action", "battery-alert")
                .AddArgument("batteryLevel", batteryLevel)
                .AddArgument("threshold", threshold)
                .AddText("⚠ Low Battery")
                .AddText($"Battery is at {batteryLevel}%. Please plug in your charger.")
                .AddAppLogoOverride(new Uri("ms-appx:///Assets/Square44x44Logo.png"), ToastGenericAppLogoCrop.Circle)
                .Show();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Notification] Failed to show battery alert: {ex.Message}");
        }
    }

    public void ShowTestNotification()
    {
        try
        {
            new ToastContentBuilder()
                .AddArgument("action", "test-notification")
                .AddText("✅ Test Notification")
                .AddText("BatteryReminder notification system is working correctly.")
                .AddAppLogoOverride(new Uri("ms-appx:///Assets/Square44x44Logo.png"), ToastGenericAppLogoCrop.Circle)
                .Show();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Notification] Failed to show test notification: {ex.Message}");
        }
    }
}