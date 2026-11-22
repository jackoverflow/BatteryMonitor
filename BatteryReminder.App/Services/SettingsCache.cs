using BatteryReminder.Core.Models;

namespace BatteryReminder.App.Services;

public sealed class SettingsCache : ISettingsCache
{
    public AppSettings? Current { get; private set; }

    public void Update(AppSettings settings)
    {
        Current = settings;
    }
}