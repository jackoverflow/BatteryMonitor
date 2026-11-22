using BatteryReminder.Core.Models;

namespace BatteryReminder.App.Services;

public interface ISettingsCache
{
    AppSettings? Current { get; }
    void Update(AppSettings settings);
}