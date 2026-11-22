namespace BatteryReminder.App.Services;

public interface IToastLogger
{
    string LogPath { get; }
    void Log(string message);
}