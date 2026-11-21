using BatteryReminder.Core.Models;

namespace BatteryReminder.Core.Services;

public class ReminderStateService : IReminderStateService
{
    private bool _hasAlertedInCurrentCycle;
    private DateTime? _lastAlertTime;

    public EvaluationResult EvaluateState(int batteryLevel, string powerSource, AppSettings settings)
    {
        if (!settings.IsMonitoringEnabled)
        {
            return EvaluationResult.NoAction;
        }

        if (batteryLevel < 0)
        {
            return EvaluationResult.NoAction;
        }

        bool isOnBattery = string.Equals(powerSource, "Battery", StringComparison.OrdinalIgnoreCase);
        bool isBelowThreshold = batteryLevel <= settings.ThresholdPercentage;

        bool shouldResetState = !isOnBattery || !isBelowThreshold;

        if (shouldResetState)
        {
            if (_hasAlertedInCurrentCycle)
            {
                _hasAlertedInCurrentCycle = false;
                _lastAlertTime = null;
                return EvaluationResult.StateReset;
            }
            return EvaluationResult.NoAction;
        }

        if (_hasAlertedInCurrentCycle)
        {
            if (_lastAlertTime.HasValue)
            {
                var timeSinceLastAlert = DateTime.UtcNow - _lastAlertTime.Value;
                if (timeSinceLastAlert.TotalMinutes < settings.CooldownMinutes)
                {
                    return EvaluationResult.AlreadyAlerting;
                }
            }

            _lastAlertTime = DateTime.UtcNow;
            return EvaluationResult.AlertRequired;
        }

        _hasAlertedInCurrentCycle = true;
        _lastAlertTime = DateTime.UtcNow;
        return EvaluationResult.AlertRequired;
    }

    public void ResetState()
    {
        _hasAlertedInCurrentCycle = false;
        _lastAlertTime = null;
    }
}