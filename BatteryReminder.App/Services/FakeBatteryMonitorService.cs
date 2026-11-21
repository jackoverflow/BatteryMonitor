using BatteryReminder.Core.Models;
using BatteryReminder.Core.Services;

namespace BatteryReminder.App.Services;

public class FakeBatteryMonitorService : IBatteryMonitorService
{
    private BatteryReminder.Core.Models.BatteryState _currentState;

    public FakeBatteryMonitorService()
    {
        _currentState = new BatteryReminder.Core.Models.BatteryState
        {
            ChargeLevel = 100,
            PowerSource = "AC",
            LastUpdated = DateTime.UtcNow
        };
    }

    public BatteryReminder.Core.Models.BatteryState CurrentState => _currentState;

    public event EventHandler<BatteryReminder.Core.Models.BatteryState> StateChanged;

    public void StartMonitoring()
    {
        // No-op for fake service
    }

    public void StopMonitoring()
    {
        // No-op for fake service
    }

    public void SimulateStateChange(int newChargeLevel, string newPowerSource)
    {
        if (newChargeLevel < 0) newChargeLevel = 0;
        if (newChargeLevel > 100) newChargeLevel = 100;

        _currentState = new BatteryReminder.Core.Models.BatteryState
        {
            ChargeLevel = newChargeLevel,
            PowerSource = newPowerSource,
            LastUpdated = DateTime.UtcNow
        };

        StateChanged?.Invoke(this, _currentState);
    }

    public void Dispose()
    {
        // No-op for fake service
    }
}