using BatteryReminder.Core.Models;
using BatteryReminder.Core.Services;
using Xunit;

namespace BatteryReminder.Core.Tests.Services;

public class ReminderStateServiceTests
{
    private readonly ReminderStateService _service;
    private readonly AppSettings _defaultSettings;

    public ReminderStateServiceTests()
    {
        _service = new ReminderStateService();
        _defaultSettings = new AppSettings
        {
            ThresholdPercentage = 20,
            IsMonitoringEnabled = true,
            ShowDesktopNotification = true,
            PlaySound = false,
            CooldownMinutes = 5
        };
    }

    [Fact]
    public void EvaluateState_AlertFires_WhenBatteryDropsToThresholdOnBatteryPower()
    {
        var result = _service.EvaluateState(20, "Battery", _defaultSettings);

        Assert.Equal(EvaluationResult.AlertRequired, result);
    }

    [Fact]
    public void EvaluateState_AlertFires_WhenBatteryBelowThresholdOnBatteryPower()
    {
        var result = _service.EvaluateState(15, "Battery", _defaultSettings);

        Assert.Equal(EvaluationResult.AlertRequired, result);
    }

    [Fact]
    public void EvaluateState_NoAlert_WhenMonitoringDisabled()
    {
        var settings = new AppSettings
        {
            ThresholdPercentage = 20,
            IsMonitoringEnabled = false,
            ShowDesktopNotification = true,
            PlaySound = false,
            CooldownMinutes = 5
        };

        var result = _service.EvaluateState(10, "Battery", settings);

        Assert.Equal(EvaluationResult.NoAction, result);
    }

    [Fact]
    public void EvaluateState_NoAlert_WhenOnACPower()
    {
        var result = _service.EvaluateState(10, "AC", _defaultSettings);

        Assert.Equal(EvaluationResult.NoAction, result);
    }

    [Fact]
    public void EvaluateState_NoAlert_WhenAboveThreshold()
    {
        var result = _service.EvaluateState(25, "Battery", _defaultSettings);

        Assert.Equal(EvaluationResult.NoAction, result);
    }

    [Fact]
    public void EvaluateState_AlreadyAlerting_WhenAlreadyAlertedInCurrentCycle()
    {
        _service.EvaluateState(20, "Battery", _defaultSettings);

        var result = _service.EvaluateState(15, "Battery", _defaultSettings);

        Assert.Equal(EvaluationResult.AlreadyAlerting, result);
    }

    [Fact]
    public void EvaluateState_StateResets_WhenPowerSourceChangesToAC()
    {
        _service.EvaluateState(20, "Battery", _defaultSettings);

        var result = _service.EvaluateState(20, "AC", _defaultSettings);

        Assert.Equal(EvaluationResult.StateReset, result);
    }

    [Fact]
    public void EvaluateState_StateResets_WhenBatteryChargesAboveThreshold()
    {
        _service.EvaluateState(20, "Battery", _defaultSettings);

        var result = _service.EvaluateState(25, "Battery", _defaultSettings);

        Assert.Equal(EvaluationResult.StateReset, result);
    }

    [Fact]
    public void EvaluateState_AlertFiresAgain_AfterResetByACPower()
    {
        _service.EvaluateState(20, "Battery", _defaultSettings);
        _service.EvaluateState(20, "AC", _defaultSettings);

        var result = _service.EvaluateState(15, "Battery", _defaultSettings);

        Assert.Equal(EvaluationResult.AlertRequired, result);
    }

    [Fact]
    public void EvaluateState_AlertFiresAgain_AfterResetByChargingAboveThreshold()
    {
        _service.EvaluateState(20, "Battery", _defaultSettings);
        _service.EvaluateState(25, "Battery", _defaultSettings);

        var result = _service.EvaluateState(15, "Battery", _defaultSettings);

        Assert.Equal(EvaluationResult.AlertRequired, result);
    }

    [Fact]
    public void EvaluateState_CooldownRespected_ReturnsAlreadyAlerting_WhenTimeSinceLastAlertLessThanCooldown()
    {
        var settings = new AppSettings
        {
            ThresholdPercentage = 20,
            IsMonitoringEnabled = true,
            ShowDesktopNotification = true,
            PlaySound = false,
            CooldownMinutes = 10
        };

        _service.EvaluateState(20, "Battery", settings);

        var result = _service.EvaluateState(15, "Battery", settings);

        Assert.Equal(EvaluationResult.AlreadyAlerting, result);
    }

[Fact]
    public void EvaluateState_AlertFiresAfterCooldown_WhenTimeSinceLastAlertExceedsCooldown()
    {
        var settings = new AppSettings
        {
            ThresholdPercentage = 20,
            IsMonitoringEnabled = true,
            ShowDesktopNotification = true,
            PlaySound = false,
            CooldownMinutes = 0
        };

        _service.EvaluateState(20, "Battery", settings);

        var result = _service.EvaluateState(15, "Battery", settings);

        Assert.Equal(EvaluationResult.AlertRequired, result);
    }

    [Fact]
    public void EvaluateState_AlertFiresImmediately_AfterResetByACPower_EvenWithinCooldown()
    {
        var settings = new AppSettings
        {
            ThresholdPercentage = 20,
            IsMonitoringEnabled = true,
            ShowDesktopNotification = true,
            PlaySound = false,
            CooldownMinutes = 10
        };

        // Initial alert
        var result1 = _service.EvaluateState(20, "Battery", settings);
        Assert.Equal(EvaluationResult.AlertRequired, result1);

        // Immediately plug in AC (cycle reset)
        var result2 = _service.EvaluateState(20, "AC", settings);
        Assert.Equal(EvaluationResult.StateReset, result2);

        // Unplug AC within cooldown window - should alert immediately because cycle was reset
        var result3 = _service.EvaluateState(15, "Battery", settings);
        Assert.Equal(EvaluationResult.AlertRequired, result3);
    }

    [Fact]
    public void EvaluateState_CaseInsensitive_PowerSource()
    {
        var result = _service.EvaluateState(20, "battery", _defaultSettings);

        Assert.Equal(EvaluationResult.AlertRequired, result);
    }

    [Fact]
    public void EvaluateState_CaseInsensitive_ACPowerSource()
    {
        _service.EvaluateState(20, "Battery", _defaultSettings);
        var result = _service.EvaluateState(20, "ac", _defaultSettings);

        Assert.Equal(EvaluationResult.StateReset, result);
    }

    [Fact]
    public void ResetState_ClearsInternalState()
    {
        _service.EvaluateState(20, "Battery", _defaultSettings);
        _service.ResetState();

        var result = _service.EvaluateState(15, "Battery", _defaultSettings);

        Assert.Equal(EvaluationResult.AlertRequired, result);
    }

    [Fact]
    public void EvaluateState_NoAction_WhenBatteryLevelNegative()
    {
        var result = _service.EvaluateState(-1, "Battery", _defaultSettings);

        Assert.Equal(EvaluationResult.NoAction, result);
    }

    [Fact]
    public void EvaluateState_UnplugDisabled_ReturnsNoAction()
    {
        var service = new ReminderStateService();
        var settings = new AppSettings { IsMonitoringEnabled = true, UnplugReminderEnabled = false, UnplugThresholdPercentage = 90, UnplugDurationMinutes = 0 };

        var result = service.EvaluateState(100, "AC", settings);

        Assert.Equal(EvaluationResult.NoAction, result);
    }

    [Fact]
    public void EvaluateState_OnBattery_ReturnsNoAction()
    {
        var service = new ReminderStateService();
        var settings = new AppSettings { IsMonitoringEnabled = true, UnplugReminderEnabled = true, UnplugThresholdPercentage = 90, UnplugDurationMinutes = 0 };

        var result = service.EvaluateState(100, "Battery", settings);

        Assert.Equal(EvaluationResult.NoAction, result);
    }

    [Fact]
    public void EvaluateState_BelowThreshold_ReturnsNoAction()
    {
        var service = new ReminderStateService();
        var settings = new AppSettings { IsMonitoringEnabled = true, UnplugReminderEnabled = true, UnplugThresholdPercentage = 90, UnplugDurationMinutes = 0 };

        var result = service.EvaluateState(80, "AC", settings);

        Assert.Equal(EvaluationResult.NoAction, result);
    }

    [Fact]
    public void EvaluateState_DurationMetAndCooldownZero_ReturnsUnplugAlertRequired()
    {
        var service = new ReminderStateService();
        // Set duration to 0 so it alerts immediately on the second call
        var settings = new AppSettings { IsMonitoringEnabled = true, UnplugReminderEnabled = true, UnplugThresholdPercentage = 90, UnplugDurationMinutes = 0, CooldownMinutes = 0 };

        // First call initializes the timer
        service.EvaluateState(100, "AC", settings);
        // Second call evaluates the duration (0 >= 0) and fires the alert
        var result = service.EvaluateState(100, "AC", settings);

        Assert.Equal(EvaluationResult.UnplugAlertRequired, result);
    }

    [Fact]
    public void EvaluateState_UnplugAlertFiredThenCalledAgain_ReturnsNoActionDueToCooldown()
    {
        var service = new ReminderStateService();
        var settings = new AppSettings { IsMonitoringEnabled = true, UnplugReminderEnabled = true, UnplugThresholdPercentage = 90, UnplugDurationMinutes = 0, CooldownMinutes = 5 };

        // First call initializes timer
        service.EvaluateState(100, "AC", settings);
        // Second call fires the alert
        service.EvaluateState(100, "AC", settings);
        // Third call immediately after should be blocked by the 5-minute cooldown
        var result = service.EvaluateState(100, "AC", settings);

        Assert.Equal(EvaluationResult.NoAction, result);
    }
}