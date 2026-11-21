using BatteryReminder.Core.Models;
using BatteryReminder.Core.Services;
using Microsoft.Maui.Devices;

namespace BatteryReminder.App.Services;

public class MauiBatteryMonitorService : IBatteryMonitorService
{
    private bool _isMonitoring;
    private BatteryReminder.Core.Models.BatteryState _currentState;

    public MauiBatteryMonitorService()
    {
        _currentState = new BatteryReminder.Core.Models.BatteryState
        {
            ChargeLevel = (int)(Battery.Default.ChargeLevel * 100),
            PowerSource = MapPowerSource(Battery.Default.PowerSource),
            LastUpdated = DateTime.UtcNow
        };
    }

    public BatteryReminder.Core.Models.BatteryState CurrentState => _currentState;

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

    private void OnBatteryInfoChanged(object sender, BatteryInfoChangedEventArgs e)
    {
        UpdateState(e.ChargeLevel, e.PowerSource);
    }

    private void UpdateState(double chargeLevel, BatteryPowerSource powerSource)
    {
        _currentState = new BatteryReminder.Core.Models.BatteryState
        {
            ChargeLevel = (int)(chargeLevel * 100),
            PowerSource = MapPowerSource(powerSource),
            LastUpdated = DateTime.UtcNow
        };

        StateChanged?.Invoke(this, _currentState);
    }

    private static string MapPowerSource(BatteryPowerSource source)
    {
        return source switch
        {
            BatteryPowerSource.Battery => "Battery",
            BatteryPowerSource.AC => "AC",
            BatteryPowerSource.Usb => "AC",
            BatteryPowerSource.Wireless => "AC",
            _ => "Unknown"
        };
    }

    public void Dispose()
    {
        StopMonitoring();
    }
}