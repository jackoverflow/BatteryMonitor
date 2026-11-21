using BatteryReminder.App.Data;
using BatteryReminder.Core.Services;
using Microsoft.Maui.Controls;

namespace BatteryReminder.App.Platforms.Windows.Services;

public class WindowsTrayService : IDisposable
{
    private readonly IWindowService _windowService;
    private readonly IDatabaseService _databaseService;
    private readonly IStartupService _startupService;
    private Window? _window;

    public WindowsTrayService(
        IWindowService windowService,
        IDatabaseService databaseService,
        IStartupService startupService)
    {
        _windowService = windowService;
        _databaseService = databaseService;
        _startupService = startupService;
    }

    public void Initialize(Window window)
    {
        _window = window;
        // TODO: Implement system tray with H.NotifyIcon when API is clarified
        // For now, the window hide/show and startup features work
    }

    public void Dispose()
    {
        // Cleanup tray icon when implemented
    }
}