using BatteryReminder.Core.Models;

namespace BatteryReminder.Core.Services;

public interface IBatteryMonitorService : IDisposable
{
    BatteryState CurrentState { get; }
    event EventHandler<BatteryState> StateChanged;
    void StartMonitoring();
    void StopMonitoring();
}