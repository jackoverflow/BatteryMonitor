using System.Threading;
using CoreModels = BatteryReminder.Core.Models;
using BatteryReminder.Core.Services;
using BatteryReminder.App.Services;
using BatteryReminder.App.Data;
using Microsoft.AspNetCore.Components;

namespace BatteryReminder.App.Components.Pages;

public partial class Home : IDisposable
{
    private CoreModels.BatteryState? _batteryState;
    private int _currentLevel;
    private bool _isPluggedIn;
    private DateTime _lastUpdated;
    private bool _isAlertState;
    private CoreModels.AppSettings? _settings;
    private bool _isLoading;
    private bool _isSaving;
    private CoreModels.AppSettings? _lastSavedReadback;
    private string _notificationError = string.Empty;
    private string _initError = string.Empty;
    private bool _showSuccessMessage;
    private string _currentPowerSource = "AC";
    private bool _isInitialized;
    private CancellationTokenSource? _pollTimerCts;
    private PeriodicTimer? _pollTimer;
    private bool _isUnplugAlerting; // <-- ADDED: Missing field declaration

    protected override async Task OnInitializedAsync()
    {
        if (_isInitialized) return; // W2: Prevent re-entrant leaks
        _isInitialized = true;

        try
        {
            _isLoading = true;
            await LoadSettingsAsync();

            BatteryService.StateChanged += OnBatteryStateChanged;
            BatteryService.StartMonitoring();

            // C7: Test hardware support before starting the loop
            var initialState = BatteryService.CurrentState;
            if (initialState.ChargeLevel < 0)
            {
                _initError = "Battery hardware not supported on this device.";
                return;
            }

            OnBatteryStateChanged(this, initialState);

            _pollTimerCts = new CancellationTokenSource();
            _pollTimer = new PeriodicTimer(TimeSpan.FromSeconds(60)); // W5: Match APP_CONTEXT.md 60s spec
            _ = PollLoopAsync(_pollTimerCts.Token);
        }
        catch (Exception ex)
        {
            _initError = $"Failed to initialize monitoring: {ex.Message}";
            ToastLogger.Log("[Init] " + ex);
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task LoadSettingsAsync()
    {
        _settings = await DatabaseService.GetSettingsAsync();
        SettingsCache.Update(_settings!);
    }

    private void OnBatteryStateChanged(object? sender, CoreModels.BatteryState s)
    {
        if (s.ChargeLevel < 0)
        {
            InvokeAsync(StateHasChanged);
            return;
        }

        // C2: Marshal all updates
        InvokeAsync(() =>
        {
            _batteryState = s;
            _currentLevel = s.ChargeLevel;
            _currentPowerSource = s.PowerSource;
            _isPluggedIn = s.PowerSource == "AC";
            _lastUpdated = s.LastUpdated;
            _isAlertState = _currentLevel <= (_settings?.ThresholdPercentage ?? 20) && !_isPluggedIn;

            if (_settings != null && _settings.IsMonitoringEnabled && _settings.ShowDesktopNotification)
            {
                var result = ReminderService.EvaluateState(s.ChargeLevel, s.PowerSource, _settings);
                if (result == EvaluationResult.AlertRequired)
                {
                    NotificationService.ShowBatteryAlert(s.ChargeLevel, _settings.ThresholdPercentage, _settings.PlaySound);
                }
                if (result == EvaluationResult.UnplugAlertRequired)
                {
                    _isUnplugAlerting = true;
                    if (NotificationService is WindowsNotificationService wns)
                    {
                        wns.ShowUnplugAlert(s.ChargeLevel);
                    }
                }
                else
                {
                    _isUnplugAlerting = false; // <-- ADDED: Clear flag when no unplug alert
                }
            }

            StateHasChanged(); // Still update the UI percentage/pill
        });
    }

    private async Task PollLoopAsync(CancellationToken ct)
    {
        try
        {
            while (await _pollTimer!.WaitForNextTickAsync(ct))
            {
                if (ct.IsCancellationRequested) break; // W3: Use CT instead of volatile bool

                try
                {
                    var s = BatteryService.CurrentState;

                    // C6: Handle unsupported hardware mid-flight
                    if (s.ChargeLevel < 0)
                    {
                        await InvokeAsync(StateHasChanged);
                        break;
                    }

                    // C5: Gate evaluation entirely if monitoring or notifications are disabled
                    if (_settings != null && _settings.IsMonitoringEnabled && _settings.ShowDesktopNotification)
                    {
                        var result = ReminderService.EvaluateState(s.ChargeLevel, s.PowerSource, _settings);
                        if (result == EvaluationResult.AlertRequired)
                        {
                            NotificationService.ShowBatteryAlert(s.ChargeLevel, _settings.ThresholdPercentage, _settings.PlaySound);
                        }
                        if (result == EvaluationResult.UnplugAlertRequired)
                        {
                            _isUnplugAlerting = true; // <-- ADDED: Set flag when unplug alert fires
                            if (NotificationService is WindowsNotificationService windowsNotificationService)
                            {
                                windowsNotificationService.ShowUnplugAlert(s.ChargeLevel);
                            }
                        }
                        else
                        {
                            _isUnplugAlerting = false; // <-- ADDED: Clear flag when no unplug alert
                        }
                    }

                    // C2: Marshal ALL state mutations inside InvokeAsync to prevent torn reads
                    await InvokeAsync(() =>
                    {
                        // W4: guarded assignments, one render per tick (the
                        // "Last updated" timestamp is displayed, so it must refresh).
                        if (_currentLevel != s.ChargeLevel) _currentLevel = s.ChargeLevel;
                        if (_currentPowerSource != s.PowerSource) _currentPowerSource = s.PowerSource;
                        _batteryState = s;
                        _isPluggedIn = s.PowerSource == "AC";
                        _lastUpdated = DateTime.Now;
                        _isAlertState = _currentLevel <= (_settings?.ThresholdPercentage ?? 20) && !_isPluggedIn;

                        StateHasChanged();
                    });
                }
                catch (OperationCanceledException) { break; } // W1: Clean exit
                catch (Exception ex) { ToastLogger.Log("[PollTick] " + ex); } // Swallow and continue
            }
        }
        catch (OperationCanceledException) { /* Normal shutdown */ }
        catch (Exception ex) { ToastLogger.Log("[PollLoop] " + ex); }
    }

    private void OnMonitoringEnabledChanged(ChangeEventArgs e)
    {
        if (_settings != null)
        {
            _settings.IsMonitoringEnabled = (bool?)e.Value == true;
        }
    }

    private void OnDesktopNotificationsChanged(ChangeEventArgs e)
    {
        if (_settings != null)
        {
            _settings.ShowDesktopNotification = (bool?)e.Value == true;
        }
    }

    private void OnPlaySoundChanged(ChangeEventArgs e)
    {
        if (_settings != null)
        {
            _settings.PlaySound = (bool?)e.Value == true;
        }
    }

    private void OnMinimizeToTrayChanged(ChangeEventArgs e)
    {
        if (_settings != null)
        {
            _settings.MinimizeToTray = (bool?)e.Value == true;
        }
    }

    private void OnLaunchAtStartupChanged(ChangeEventArgs e)
    {
        if (_settings != null)
        {
            _settings.LaunchAtStartup = (bool?)e.Value == true;
        }
    }

    private void OnUnplugReminderEnabledChanged(ChangeEventArgs e) // <-- ADDED: Handler for new toggle
    {
        if (_settings != null)
        {
            _settings.UnplugReminderEnabled = (bool?)e.Value == true;
        }
    }

    private async Task HandleSave()
    {
        if (_settings == null) return;

        _isSaving = true;
        try
        {
            await DatabaseService.SaveSettingsAsync(_settings);
            SettingsCache.Update(_settings);

            await StartupService.SetLaunchAtStartupAsync(_settings.LaunchAtStartup);

            _lastSavedReadback = new CoreModels.AppSettings
            {
                MinimizeToTray = _settings.MinimizeToTray,
                LaunchAtStartup = _settings.LaunchAtStartup
            };
            _showSuccessMessage = true;
        }
        catch (Exception ex)
        {
            _notificationError = ex.Message;
        }
        finally
        {
            _isSaving = false;
        }
    }

    private void DismissSuccessMessage()
    {
        _showSuccessMessage = false;
    }

    public void Dispose()
    {
        // C3: DO NOT call BatteryService.StopMonitoring(). It's a singleton and other components may need it.
        _pollTimerCts?.Cancel();
        _pollTimerCts?.Dispose();
        _pollTimer?.Dispose();
        BatteryService.StateChanged -= OnBatteryStateChanged;
    }
}