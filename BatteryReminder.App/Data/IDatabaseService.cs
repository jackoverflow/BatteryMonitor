using BatteryReminder.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BatteryReminder.App.Data;

public interface IDatabaseService
{
    Task<AppSettings> GetSettingsAsync();
    Task SaveSettingsAsync(AppSettings settings);
    Task AddLogAsync(ReminderLog log);
    Task<List<ReminderLog>> GetLogsAsync(int limit = 100);
}