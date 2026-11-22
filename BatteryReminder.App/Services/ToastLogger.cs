using Microsoft.Maui.Storage;

namespace BatteryReminder.App.Services;

public static class ToastLogger
{
    private static readonly string _logPath = Path.Combine(FileSystem.AppDataDirectory, "toast_log.txt");
    private static readonly object _lock = new();

    public static string LogPath => _logPath;

    public static void Log(string message)
    {
        try
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var logEntry = $"[{timestamp}] {message}{Environment.NewLine}";
            
            lock (_lock)
            {
                File.AppendAllText(_logPath, logEntry);
            }
            
            Console.WriteLine($"[ToastLogger] {message}");
        }
        catch
        {
            // Fail silently - logging should never crash the app
        }
    }
}