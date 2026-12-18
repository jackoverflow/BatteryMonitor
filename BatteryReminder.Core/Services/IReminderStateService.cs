using BatteryReminder.Core.Models;

namespace BatteryReminder.Core.Services;

public enum EvaluationResult
{
    NoAction,
    AlertRequired,
    UnplugAlertRequired,
    StateReset,
    AlreadyAlerting
}

public interface IReminderStateService
{
    EvaluationResult EvaluateState(int batteryLevel, string powerSource, AppSettings settings);
    void ResetState();
}