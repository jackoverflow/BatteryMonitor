# APP_CONTEXT.md - Laptop Battery Charging Reminder

## 1. App Overview & Core Purpose

This application is a desktop utility built with **Blazor Hybrid** (.NET MAUI) that monitors real-time laptop battery percentage and power state. Its primary purpose is to remind the user to plug in their charger when the battery drops to or below a configurable threshold (e.g., 20% or 30%).

### Key Behaviors
*   **Threshold-Based Alerting:** Triggers a desktop notification when `BatteryLevel <= TargetThreshold` AND `PowerSource == Battery` (discharging).
*   **Anti-Spam / Cycle Management:** Prevents repeated notification spam within a single discharge cycle. Once an alert is fired, it will not fire again until the battery is plugged in or charged above the threshold.
*   **State Reset:** Automatically resets the alert state when the charger is plugged in (`PowerSource == AC`) or when the battery level rises above the `TargetThreshold`.
*   **Background & Startup:** Supports optional launch-at-startup and background-friendly behavior (minimizing to the system tray or running as a hidden background window) to ensure continuous monitoring without UI intrusion.

---

## 2. Target Platform & Architecture

### Target Platform
*   **Primary:** Windows Desktop (Windows 10/11).
*   **Secondary:** Cross-platform desktop portability (macOS, Linux) is architecturally supported via .NET MAUI, but Windows-specific notification APIs will be prioritized for the initial release.

### Architectural Layers
The application strictly enforces a separation of concerns:

1.  **UI Layer (Razor Components / CSS):**
    *   Live battery status dashboard (percentage, charging state, time estimates).
    *   Settings panel (threshold configuration, notification toggles, sound preferences).
    *   Reminder history/log view.
2.  **Application / Service Layer (C#):**
    *   **Battery Monitoring Service:** Listens to native battery events and manages fallback polling.
    *   **Reminder State Machine:** Evaluates battery state against rules, manages cooldowns, and prevents duplicate alerts.
    *   **Notification Dispatcher:** Abstracts the underlying OS notification APIs (Windows Toasts, etc.).
3.  **Data / Persistence Layer (SQLite):**
    *   Stores user preferences (thresholds, toggles).
    *   Stores optional audit/history logs of battery events and reminder triggers.

---

## 3. Tech Stack

*   **Framework & UI:** .NET 8/9 MAUI Blazor Hybrid, C#, Razor Components, HTML5/CSS3.
*   **Native Device APIs:** 
    *   `Microsoft.Maui.Devices.Battery` (`ChargeLevel`, `PowerSource`, `EnergySaverStatus`, `BatteryInfoChanged` event).
    *   `Microsoft.Maui.ApplicationModel` (for lifecycle and startup management).
*   **Local Database:** **SQLite** (via `sqlite-net-pcl`), stored locally in the app's designated data directory.
*   **Notifications:** Windows Toast Notifications (via `Microsoft.Toolkit.Uwp.Notifications`).

---

## 4. Required .NET / NuGet Packages & Setup

### NuGet Packages
Run the following commands in the root of the MAUI project:

```bash
# SQLite for local data persistence
dotnet add package sqlite-net-pcl
dotnet add package SQLitePCLRaw.bundle_green

# Windows Toast Notifications (Desktop)
dotnet add package Microsoft.Toolkit.Uwp.Notifications

# Community Toolkit for MAUI (Optional, for advanced UI/Tray behaviors)
dotnet add package CommunityToolkit.Maui
```

### Service Registration & Initialization (`MauiProgram.cs`)

```csharp
using Microsoft.Extensions.Logging;
using BatteryReminder.Services;
using BatteryReminder.Data;

namespace BatteryReminder;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        // Register Data Layer
        builder.Services.AddSingleton<DatabaseService>();

        // Register Application/Service Layer
        builder.Services.AddSingleton<IBatteryMonitorService, BatteryMonitorService>();
        builder.Services.AddSingleton<IReminderStateService, ReminderStateService>();
        builder.Services.AddSingleton<INotificationService, WindowsNotificationService>();

        return builder.Build();
    }
}
```

---

## 5. Data Schema & Configuration

The SQLite database is initialized on first run. Below are the entity definitions.

### `AppSettings` (User Preferences)
Stores the core configuration. Only one active record is expected.

```csharp
[Table("AppSettings")]
public class AppSettings
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    
    [DefaultValue(20)]
    public int ThresholdPercentage { get; set; } // e.g., 20 for 20%
    
    [DefaultValue(true)]
    public bool IsMonitoringEnabled { get; set; }
    
    [DefaultValue(true)]
    public bool ShowDesktopNotification { get; set; }
    
    [DefaultValue(false)]
    public bool PlaySound { get; set; }
    
    [DefaultValue(5)]
    public int CooldownMinutes { get; set; } // Minimum time between alerts if state fluctuates
}
```

### `ReminderLog` (Audit/History)
Optional table to track when alerts were fired and battery state at that time.

```csharp
[Table("ReminderLog")]
public class ReminderLog
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    
    public DateTime Timestamp { get; set; }
    
    public int BatteryLevel { get; set; }
    
    public string PowerSource { get; set; } // "Battery" or "AC"
    
    public string Action { get; set; } // e.g., "AlertTriggered", "StateReset"
}
```

---

## 6. Edge Cases & Reliability Rules

### Sleep / Hibernation Jumps
*   **Scenario:** Laptop sleeps at 28%, wakes up at 9%. The `BatteryInfoChanged` event might not fire for the intermediate drop.
*   **Resolution:** Implement a fallback `PeriodicTimer` (e.g., every 60 seconds) that forces a state evaluation. Additionally, detect system time jumps; if the elapsed time between the last check and current time is significantly larger than the timer interval, trigger an immediate forced evaluation.

### Plug / Unplug Transitions
*   **Scenario:** User plugs in at 19%, alert fires. User unplugs at 19.5%.
*   **Resolution:** The state machine must strictly evaluate `PowerSource`. If `PowerSource == AC`, the `HasAlertedInCurrentCycle` flag is immediately reset to `false`, but no alert is fired. If it drops back to `Battery` and is still `<= Threshold`, the alert can fire again (subject to cooldown).

### Inaccurate or Unavailable Telemetry
*   **Scenario:** Desktop PC or VM where `Battery.ChargeLevel` returns `-1` (unsupported).
*   **Resolution:** On startup, check `Battery.PowerSource` and `Battery.ChargeLevel`. If telemetry is unavailable, gracefully disable the monitoring service and display a "Hardware Not Supported" message in the UI. Do not crash or throw unhandled exceptions.

### Preventing Duplicate Alerts
*   **Rule:** An alert is only valid if:
    1. `IsMonitoringEnabled == true`
    2. `BatteryLevel <= ThresholdPercentage`
    3. `PowerSource == PowerSource.Battery`
    4. `HasAlertedInCurrentCycle == false`
    5. `TimeSinceLastAlert >= CooldownMinutes`
*   **Reset Condition:** `HasAlertedInCurrentCycle` is set to `true` immediately after firing. It is reset to `false` ONLY when `PowerSource == PowerSource.AC` OR `BatteryLevel > ThresholdPercentage`.

---

## 7. Coding & Context Conventions

### Maintaining this Document
*   **Single Source of Truth:** `APP_CONTEXT.md` must be updated whenever the architecture, NuGet packages, database schema, or core state machine logic changes.
*   **AI Assistants:** When generating code, AI assistants must strictly adhere to the interfaces, namespaces, and state machine rules defined in this document. Do not invent new architectural layers without updating this file first.

### C# & .NET Conventions
*   **Naming:** Use PascalCase for classes, methods, and properties. Use camelCase for local variables and method parameters. Use `_camelCase` for private fields.
*   **Async/Await:** All I/O operations (SQLite reads/writes, file system access) must be asynchronous. Always pass and respect `CancellationToken` in long-running services (like the battery monitor).
*   **Dependency Injection:** All services must be injected via interfaces (e.g., `IBatteryMonitorService`) to ensure testability. Do not use static singletons for business logic.

### Testability Guidelines
*   Keep the `ReminderStateService` completely decoupled from UI and Native APIs. It should accept raw battery data (percentage, power source) as inputs and return state change decisions. This allows for 100% unit test coverage of the state machine without mocking hardware.
*   Abstract the SQLite database behind an `IDatabaseService` interface so in-memory SQLite or mock repositories can be used during testing.

### UI / Blazor Conventions
*   Keep Razor components (`*.razor`) focused purely on rendering and user interaction. 
*   Business logic must not exist in `@code` blocks within Razor files. Delegate all logic to injected C# services.
*   Use CSS isolation (`*.razor.css`) for component-specific styling to prevent global CSS leakage.