namespace BatteryReminder.Core.Services;

public interface IStartupService
{
    Task SetLaunchAtStartupAsync(bool enable);
}