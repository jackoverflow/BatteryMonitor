using System.ComponentModel;
using SQLite;

namespace BatteryReminder.Core.Models;

[Table("AppSettings")]
public class AppSettings
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [DefaultValue(20)]
    public int ThresholdPercentage { get; set; }

    [DefaultValue(true)]
    public bool IsMonitoringEnabled { get; set; }

    [DefaultValue(true)]
    public bool ShowDesktopNotification { get; set; }

    [DefaultValue(false)]
    public bool PlaySound { get; set; }

    [DefaultValue(5)]
    public int CooldownMinutes { get; set; }

    [DefaultValue(true)]
    public bool MinimizeToTray { get; set; }

    [DefaultValue(false)]
    public bool LaunchAtStartup { get; set; }
}