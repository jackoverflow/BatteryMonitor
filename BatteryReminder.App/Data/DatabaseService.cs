using BatteryReminder.Core.Models;
using SQLite;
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
        
        // FIX 1: Idempotent column migration - run after table creation
        MigrateSchema();
    }

    private void MigrateSchema()
    {
        try
        {
            _database.ExecuteAsync("ALTER TABLE AppSettings ADD COLUMN MinimizeToTray INTEGER NOT NULL DEFAULT 1").Wait();
            Console.WriteLine("[DB] Migration added MinimizeToTray column");
        }
        catch (SQLite.SQLiteException ex) when (ex.Message.Contains("duplicate column"))
        {
            // Column already exists - swallow
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DB] Migration failed for MinimizeToTray: {ex.Message}");
        }

        try
        {
            _database.ExecuteAsync("ALTER TABLE AppSettings ADD COLUMN LaunchAtStartup INTEGER NOT NULL DEFAULT 0").Wait();
            Console.WriteLine("[DB] Migration added LaunchAtStartup column");
        }
        catch (SQLite.SQLiteException ex) when (ex.Message.Contains("duplicate column"))
        {
            // Column already exists - swallow
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DB] Migration failed for LaunchAtStartup: {ex.Message}");
        }

        // FIX 2: Catching generic Exception because .Wait() wraps errors in AggregateException
        try
        {
            _database.ExecuteAsync("ALTER TABLE AppSettings ADD COLUMN UnplugReminderEnabled INTEGER NOT NULL DEFAULT 1").Wait();
        }
        catch (Exception)
        {
            // Swallow duplicate column or AggregateException
        }

        try
        {
            _database.ExecuteAsync("ALTER TABLE AppSettings ADD COLUMN UnplugThresholdPercentage INTEGER NOT NULL DEFAULT 90").Wait();
        }
        catch (Exception)
        {
            // Swallow duplicate column or AggregateException
        }

        try
        {
            _database.ExecuteAsync("ALTER TABLE AppSettings ADD COLUMN UnplugDurationMinutes INTEGER NOT NULL DEFAULT 120").Wait();
        }
        catch (Exception)
        {
            // Swallow duplicate column or AggregateException
        }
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
                CooldownMinutes = 5,
                MinimizeToTray = true,
                LaunchAtStartup = false,
                // Explicitly setting defaults for the new Phase 5 properties
                UnplugReminderEnabled = true,
                UnplugThresholdPercentage = 90,
                UnplugDurationMinutes = 120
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
}