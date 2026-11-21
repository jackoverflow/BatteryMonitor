using BatteryReminder.Core.Services;
using BatteryReminder.App.Data;
using Microsoft.Maui.Controls;
using MauiWindow = Microsoft.Maui.Controls.Window;

namespace BatteryReminder.App.Platforms.Windows.Services;

public class WindowsTrayService : IDisposable
{
    private readonly IWindowService _windowService;
    private readonly IDatabaseService _databaseService;
    private readonly IStartupService _startupService;
    private MauiWindow? _window;

    public WindowsTrayService(
        IWindowService windowService,
        IDatabaseService databaseService,
        IStartupService startupService)
    {
        _windowService = windowService;
        _databaseService = databaseService;
        _startupService = startupService;
    }

    public void Initialize(MauiWindow window)
    {
        _window = window;
        // Tray icon is initialized in App.xaml.cs using native H.NotifyIcon
    }

    public void Dispose()
    {
        // Cleanup if needed
    }
}