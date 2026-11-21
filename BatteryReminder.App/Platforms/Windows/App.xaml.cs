using Microsoft.UI.Xaml;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading;
using BatteryReminder.App.Platforms.Windows.Services;
using H.NotifyIcon;
using Microsoft.UI.Xaml.Controls;

namespace BatteryReminder.App.WinUI;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : MauiWinUIApplication
{
    private static Mutex? _singleInstanceMutex;
    private WindowsTrayService? _trayService;
    private TaskbarIcon? _trayIcon;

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

        // Initialize the native H.NotifyIcon TaskbarIcon (basic version without context menu)
        InitializeNativeTrayIcon();
    }

    private void InitializeNativeTrayIcon()
    {
        try
        {
            _trayIcon = new TaskbarIcon
            {
                ToolTipText = "Battery Monitor",
                IconSource = "ms-appx:///appiconfg.svg"
            };

            _trayIcon.DoubleClickCommand = new Microsoft.Maui.Controls.Command(() => 
            {
                var services = IPlatformApplication.Current?.Services;
                var windowService = services?.GetService<BatteryReminder.Core.Services.IWindowService>();
                windowService?.Show();
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TrayIcon] Failed to initialize: {ex.Message}");
        }
    }
}