using BatteryReminder.Core.Models;
using BatteryReminder.Core.Services;
using Microsoft.Maui.Devices;

namespace BatteryReminder.App.Services;

public class MauiBatteryMonitorService : IBatteryMonitorService
{
    private bool _isMonitoring;

    public MauiBatteryMonitorService()
    {
    }

    public BatteryReminder.Core.Models.BatteryState CurrentState
    {
        get
        {
            try
            {
                int level = (int)Math.Round(Battery.Default.ChargeLevel * 100.0);
                string powerSource = Battery.Default.PowerSource switch
                {
                    BatteryPowerSource.AC => "AC",
                    BatteryPowerSource.Usb => "AC",
                    _ => "Battery"
                };
                return new BatteryReminder.Core.Models.BatteryState
                {
                    ChargeLevel = level,
                    PowerSource = powerSource,
                    LastUpdated = DateTime.Now
                };
            }
            catch (FeatureNotSupportedException)
            {
                // Return -1 to signal unsupported hardware (e.g., desktop/VM)
                return new BatteryReminder.Core.Models.BatteryState
                {
                    ChargeLevel = -1,
                    PowerSource = "Unsupported",
                    LastUpdated = DateTime.Now
                };
            }
        }
    }

    public event EventHandler<BatteryReminder.Core.Models.BatteryState> StateChanged;

    public void StartMonitoring()
    {
        if (_isMonitoring) return;

        Battery.BatteryInfoChanged += OnBatteryInfoChanged;
        _isMonitoring = true;
    }

    public void StopMonitoring()
    {
        if (!_isMonitoring) return;

        Battery.BatteryInfoChanged -= OnBatteryInfoChanged;
        _isMonitoring = false;
    }

    private void OnBatteryInfoChanged(object? sender, BatteryInfoChangedEventArgs e)
    {
        var s = CurrentState;
        StateChanged?.Invoke(this, s);
    }

    public void Dispose()
    {
        StopMonitoring();
    }
}