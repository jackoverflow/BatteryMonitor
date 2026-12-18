using BatteryReminder.Core.Models;

namespace BatteryReminder.Core.Services;

public class ReminderStateService : IReminderStateService
{
    private bool _hasAlertedInCurrentCycle;
    private DateTime? _lastAlertTime;
    private DateTime? _unplugTimerStart;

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
        bool isUnplugQualifying = settings.UnplugReminderEnabled
            && string.Equals(powerSource, "AC", StringComparison.OrdinalIgnoreCase)
            && batteryLevel >= settings.UnplugThresholdPercentage;

        bool shouldResetState = (!isOnBattery || !isBelowThreshold) && !isUnplugQualifying;

        if (shouldResetState)
        {
            _unplugTimerStart = null;
            if (_hasAlertedInCurrentCycle)
            {
                _hasAlertedInCurrentCycle = false;
                _lastAlertTime = null;
                return EvaluationResult.StateReset;
            }
            return EvaluationResult.NoAction;
        }

        if (isOnBattery && isBelowThreshold)
        {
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

        // --- Unplug Reminder Logic ---
        if (settings.UnplugReminderEnabled && string.Equals(powerSource, "AC", StringComparison.OrdinalIgnoreCase) && batteryLevel >= settings.UnplugThresholdPercentage)
        {
            if (_unplugTimerStart == null)
            {
                _unplugTimerStart = DateTime.UtcNow;
            }
            else
            {
                var elapsedMinutes = (DateTime.UtcNow - _unplugTimerStart.Value).TotalMinutes;
                if (elapsedMinutes >= settings.UnplugDurationMinutes)
                {
                    // Check cooldown
                    if (_lastAlertTime == null || (DateTime.UtcNow - _lastAlertTime.Value).TotalMinutes >= settings.CooldownMinutes)
                    {
                        _lastAlertTime = DateTime.UtcNow;
                        return EvaluationResult.UnplugAlertRequired;
                    }
                }
            }
        }
        else
        {
            // Reset timer if conditions are not met (unplugged or dropped below threshold)
            _unplugTimerStart = null;
        }
        // --------------------------------

        return EvaluationResult.NoAction;
    }

    public void ResetState()
    {
        _hasAlertedInCurrentCycle = false;
        _lastAlertTime = null;
        _unplugTimerStart = null;
    }
}