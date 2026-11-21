using BatteryReminder.Core.Services;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.Maui.Controls;
using WinRT.Interop;
using Win32Interop = Microsoft.UI.Win32Interop;
using MauiWindow = Microsoft.Maui.Controls.Window;
using WinUIWindow = Microsoft.UI.Xaml.Window;

namespace BatteryReminder.App.Platforms.Windows.Services;

public class WindowsWindowService : IWindowService
{
    private AppWindow? _appWindow;

    private AppWindow GetAppWindow()
    {
        if (_appWindow != null)
            return _appWindow;

        var mauiWindow = Microsoft.Maui.Controls.Application.Current?.Windows[0];
        if (mauiWindow?.Handler?.PlatformView is WinUIWindow nativeWindow)
        {
            var hWnd = WindowNative.GetWindowHandle(nativeWindow);
            var windowId = Win32Interop.GetWindowIdFromWindow(hWnd);
            _appWindow = AppWindow.GetFromWindowId(windowId);
        }

        return _appWindow;
    }

    public void Hide()
    {
        var appWindow = GetAppWindow();
        appWindow?.Hide();
    }

    public void Show()
    {
        var appWindow = GetAppWindow();
        if (appWindow != null)
        {
            appWindow.Show();
            var presenter = appWindow.Presenter as OverlappedPresenter;
            presenter?.SetBorderAndTitleBar(true, true);
        }
    }
}