using Microsoft.UI.Xaml;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading;
using BatteryReminder.App.Platforms.Windows.Services;

namespace BatteryReminder.App.WinUI;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : MauiWinUIApplication
{
    private static Mutex? _singleInstanceMutex;
    private WindowsTrayService? _trayService;

    /// <summary>
    /// Initializes the singleton application object.  This is the first line of authored code
    /// executed, and as such is the logical equivalent of main() or WinMain().
    /// </summary>
    public App()
    {
        // Single Instance Enforcement
        const string mutexName = "Global\\BattMon_SingleInstance";
        bool createdNew;

        _singleInstanceMutex = new Mutex(true, mutexName, out createdNew);

        if (!createdNew)
        {
            // Another instance is already running
            System.Diagnostics.Process.GetCurrentProcess().Kill();
            return;
        }

        this.InitializeComponent();
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        base.OnLaunched(args);

        // Initialize tray service after the main window is created
        var mauiWindow = Microsoft.Maui.Controls.Application.Current?.Windows[0];
        if (mauiWindow != null)
        {
            var services = IPlatformApplication.Current?.Services;
            if (services != null)
            {
                _trayService = services.GetRequiredService<WindowsTrayService>();
                _trayService.Initialize(mauiWindow);
            }
        }
    }
}