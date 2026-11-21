using BatteryReminder.Core.Models;
using BatteryReminder.Core.Services;
using BatteryReminder.App.Data;
using Microsoft.Maui.Controls;

namespace BatteryReminder.App;

public partial class MainPage : ContentPage
{
    private readonly IWindowService? _windowService;
    private readonly IDatabaseService? _databaseService;
    private readonly IStartupService? _startupService;

    // Parameterless constructor for fallback
    public MainPage() : this(null, null, null)
    {
    }

    public MainPage(
        IWindowService? windowService,
        IDatabaseService? databaseService,
        IStartupService? startupService)
    {
        InitializeComponent();

        _windowService = windowService;
        _databaseService = databaseService;
        _startupService = startupService;

        Loaded += OnLoaded;
    }

    private async void OnLoaded(object? sender, EventArgs e)
    {
        Loaded -= OnLoaded;
        
        if (_databaseService != null && _startupService != null)
        {
            var settings = await _databaseService.GetSettingsAsync();
            await _startupService.SetLaunchAtStartupAsync(settings.LaunchAtStartup);
        }
    }
}