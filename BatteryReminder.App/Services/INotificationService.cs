namespace BatteryReminder.Core.Services;

public interface INotificationService
{
    void ShowBatteryAlert(int batteryLevel, int threshold);
    void ShowTestNotification();
}