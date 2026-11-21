using BatteryReminder.Core.Models;
using SQLite;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace BatteryReminder.App.Data;

public class DatabaseService : IDatabaseService
{
    private readonly SQLiteAsyncConnection _database;

    public DatabaseService()
    {
        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "batteryreminder.db3");
        _database = new SQLiteAsyncConnection(dbPath);
        _database.CreateTableAsync<AppSettings>().Wait();
        _database.CreateTableAsync<ReminderLog>().Wait();
    }

    public async Task<AppSettings> GetSettingsAsync()
    {
        var settings = await _database.Table<AppSettings>().FirstOrDefaultAsync();
        if (settings == null)
        {
            settings = new AppSettings
            {
                ThresholdPercentage = 20,
                IsMonitoringEnabled = true,
                ShowDesktopNotification = true,
                PlaySound = false,
                CooldownMinutes = 5
            };
            await _database.InsertAsync(settings);
        }
        return settings;
    }

    public async Task SaveSettingsAsync(AppSettings settings)
    {
        if (settings.Id == 0)
        {
            await _database.InsertAsync(settings);
        }
        else
        {
            await _database.UpdateAsync(settings);
        }
    }

    public async Task AddLogAsync(ReminderLog log)
    {
        await _database.InsertAsync(log);
    }

    public async Task<List<ReminderLog>> GetLogsAsync(int limit = 100)
    {
        return await _database.Table<ReminderLog>()
            .OrderByDescending(l => l.Timestamp)
            .Take(limit)
            .ToListAsync();
    }
}