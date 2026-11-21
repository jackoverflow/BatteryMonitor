using SQLite;

namespace BatteryReminder.Core.Models;

[Table("ReminderLog")]
public class ReminderLog
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public DateTime Timestamp { get; set; }

    public int BatteryLevel { get; set; }

    public string? PowerSource { get; set; }

    public string? Action { get; set; }
}