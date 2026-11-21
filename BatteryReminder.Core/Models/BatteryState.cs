namespace BatteryReminder.Core.Models;

public class BatteryState
{
    public int ChargeLevel { get; set; }
    public string PowerSource { get; set; } = "Unknown";
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}