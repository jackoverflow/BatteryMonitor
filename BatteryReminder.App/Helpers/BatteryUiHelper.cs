namespace BatteryReminder.App.Helpers;

public static class BatteryUiHelper
{
    public static string GetFillClass(int level, int threshold)
    {
        if (level <= threshold) return "bad";
        if (level <= threshold + 10) return "warn";
        return "";
    }
}