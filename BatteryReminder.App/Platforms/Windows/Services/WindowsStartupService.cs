using BatteryReminder.Core.Services;
using Microsoft.Win32;
using System.Diagnostics;
using System.Reflection;

namespace BatteryReminder.App.Platforms.Windows.Services;

public class WindowsStartupService : IStartupService
{
    private const string AppName = "BatteryReminder";
    private static readonly string AppPath = GetApplicationPath();

    private static string GetApplicationPath()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var location = assembly.Location;
        return location.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) 
            ? location.Replace(".dll", ".exe", StringComparison.OrdinalIgnoreCase)
            : location;
    }

    public Task SetLaunchAtStartupAsync(bool enable)
    {
        try
        {
            // Validate executable path
            if (string.IsNullOrEmpty(AppPath) || !AppPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine($"[Startup] Invalid executable path: {AppPath}");
                return Task.CompletedTask;
            }

            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
            if (key == null)
            {
                Console.WriteLine("[Startup] Failed to open registry key for startup");
                return Task.CompletedTask;
            }

            if (enable)
            {
                key.SetValue(AppName, $"\"{AppPath}\"");
                Console.WriteLine($"[Startup] Enabled launch at startup: {AppPath}");
            }
            else
            {
                key.DeleteValue(AppName, false);
                Console.WriteLine("[Startup] Disabled launch at startup");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Startup] Error setting launch at startup: {ex.Message}");
        }

        return Task.CompletedTask;
    }
}