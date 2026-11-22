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

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _isLoading = true;
            await LoadSettingsAsync();

            BatteryService.StateChanged += OnBatteryStateChanged;
            var current = BatteryService.CurrentState;
            if (current != null)
            {
                OnBatteryStateChanged(this, current);
            }
        }
        catch (Exception ex)
        {
            _initError = ex.Message;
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

    private void OnBatteryStateChanged(object? sender, CoreModels.BatteryState state)
    {
        _batteryState = state;
        _currentLevel = state.ChargeLevel;
        _isPluggedIn = state.PowerSource == "AC";
        _lastUpdated = state.LastUpdated;
        _isAlertState = _currentLevel <= (_settings?.ThresholdPercentage ?? 20) && !_isPluggedIn;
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
        BatteryService.StateChanged -= OnBatteryStateChanged;
    }
}
