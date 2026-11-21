**Yes, absolutely.** Adding a phased implementation plan to `APP_CONTEXT.md` is one of the highest-leverage changes you can make when working with AI coding assistants (especially free-tier models). 

Without phases, an AI will attempt to generate the database, Blazor UI, hardware interop, notifications, and system tray logic all at once. This guarantees a non-compiling, hallucinated mess. With phases, you force the AI to work in **small, independently verifiable, compiling chunks**.

Below is the **updated `APP_CONTEXT.md`**. I have made two critical architectural refinements based on our previous discussion to ensure AI success:
1. Explicitly defined the **`Core` (plain .NET) vs. `App` (MAUI)** split in Section 2.
2. Added **`H.NotifyIcon`** to the NuGet packages, as MAUI has no built-in system tray, and free models will otherwise hallucinate WinForms/WPF tray code.
3. Added **Section 8: Phased Implementation Plan**, complete with "Definition of Done" for each step.

---

# APP_CONTEXT.md - Laptop Battery Charging Reminder

## 1. App Overview & Core Purpose

This application is a desktop utility built with **.NET MAUI Blazor Hybrid** that monitors real-time laptop battery percentage and power state. Its primary purpose is to remind the user to plug in their charger when the battery drops to or below a configurable threshold (e.g., 20% or 30%).

### Key Behaviors
*   **Threshold-Based Alerting:** Triggers a desktop notification when `BatteryLevel <= TargetThreshold` AND `PowerSource == Battery` (discharging).
*   **Anti-Spam / Cycle Management:** Prevents repeated notification spam within a single discharge cycle. Once an alert is fired, it will not fire again until the battery is plugged in or charged above the threshold.
*   **State Reset:** Automatically resets the alert state when the charger is plugged in (`PowerSource == AC`) or when the battery level rises above the `TargetThreshold`.
*   **Background & Startup:** Supports optional launch-at-startup and background-friendly behavior (minimizing to the system tray) to ensure continuous monitoring without UI intrusion.

---

## 2. Target Platform & Architecture

### Target Platform
*   **Primary:** Windows Desktop (Windows 10/11).
*   **Secondary:** Cross-platform desktop portability (macOS, Linux) is architecturally supported via .NET MAUI, but Windows-specific notification/tray APIs will be prioritized for the initial release.

### Architectural Layers (Strict Separation of Concerns)
To ensure fast, deterministic AI-assisted development and testability, the solution is split into two distinct projects:

1.  **`BatteryReminder.Core` (Plain .NET Class Library, .NET 8):**
    *   **Zero MAUI dependencies.** 
    *   Contains the `ReminderStateService` (state machine), `AppSettings` model, `ReminderLog` model, and `IReminderStateService` interface.
    *   Enables rapid `xUnit` testing of business logic without hardware emulators or slow MAUI build loops.
    *   **Folder Structure:**
        *   `Models/` — `AppSettings.cs`, `ReminderLog.cs`
        *   `Services/` — `IReminderStateService.cs`, `ReminderStateService.cs`

2.  **`BatteryReminder.App` (.NET MAUI Blazor Hybrid Project, .NET 10):**
    *   **UI Layer (Razor Components / CSS):** Live battery status dashboard, settings panel, reminder history.
    *   **Platform Services:** Concrete implementations of `IBatteryMonitorService` (using `Microsoft.Maui.Devices.Battery`), `INotificationService` (Windows Toasts), and System Tray management.
    *   **Data Layer:** SQLite persistence via `sqlite-net-pcl`, stored in the app's designated data directory.
    *   **Folder Structure:**
        *   `Data/` — `IDatabaseService.cs`, `DatabaseService.cs`
        *   `Components/Pages/` — `Settings.razor`, `Home.razor`, `Counter.razor`, `Weather.razor`
        *   `Components/Layout/` — `MainLayout.razor`, `NavMenu.razor`
        *   `wwwroot/` — `index.html`, `app.css`, `lib/`

---

## 3. Tech Stack

*   **Framework & UI:** .NET 8/10 MAUI Blazor Hybrid, C#, Razor Components, HTML5/CSS3.
*   **Native Device APIs:** `Microsoft.Maui.Devices.Battery` (`ChargeLevel`, `PowerSource`, `BatteryInfoChanged` event).
*   **Local Database:** SQLite (via `sqlite-net-pcl` and `SQLitePCLRaw.bundle_green`).
*   **Notifications:** Windows Toast Notifications (via `Microsoft.Toolkit.Uwp.Notifications` or modern WinRT equivalents).
*   **System Tray:** `H.NotifyIcon` (MAUI-compatible, prevents AI from hallucinating WinForms/WPF `NotifyIcon`).

---

## 4. Required .NET / NuGet Packages & Setup

### NuGet Packages

**In `BatteryReminder.Core`:**
```bash
dotnet add package xunit
dotnet add package xunit.runner.visualstudio
dotnet add package Microsoft.NET.Test.Sdk
dotnet add package sqlite-net-pcl
```

**In `BatteryReminder.App` (MAUI Project):**
```bash
dotnet add package sqlite-net-pcl
dotnet add package SQLitePCLRaw.bundle_green
dotnet add package Microsoft.Toolkit.Uwp.Notifications
dotnet add package H.NotifyIcon.Maui # For system tray functionality (Phase 4)
```

### Service Registration & Initialization (`MauiProgram.cs`)

```csharp
using BatteryReminder.App.Data;
using BatteryReminder.Core.Services;
using Microsoft.Extensions.Logging;

namespace BatteryReminder.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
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
        builder.Services.AddSingleton<IDatabaseService, DatabaseService>();

        // Register Application/Service Layer (Core logic)
        builder.Services.AddSingleton<IReminderStateService, ReminderStateService>();
        
        // Register Platform Services (App layer) - Phase 2+
        // builder.Services.AddSingleton<IBatteryMonitorService, WindowsBatteryMonitorService>();
        // builder.Services.AddSingleton<INotificationService, WindowsNotificationService>();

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
    public string? PowerSource { get; set; } // "Battery" or "AC"
    public string? Action { get; set; } // e.g., "AlertTriggered", "StateReset"
}
```

---

## 6. Edge Cases & Reliability Rules

### Sleep / Hibernation Jumps
*   **Scenario:** Laptop sleeps at 28%, wakes up at 9%. The `BatteryInfoChanged` event might not fire for the intermediate drop.
*   **Resolution:** Implement a fallback `PeriodicTimer` (e.g., every 60 seconds) that forces a state evaluation. Detect system time jumps; if elapsed time since the last check is significantly larger than the timer interval, trigger an immediate forced evaluation.

### Plug / Unplug Transitions
*   **Scenario:** User plugs in at 19%, alert fires. User unplugs at 19.5%.
*   **Resolution:** The state machine strictly evaluates `PowerSource`. If `PowerSource == AC`, the `HasAlertedInCurrentCycle` flag is immediately reset to `false`, but no alert is fired. If it drops back to `Battery` and is still `<= Threshold`, the alert can fire again (subject to cooldown).

### Inaccurate or Unavailable Telemetry
*   **Scenario:** Desktop PC or VM where `Battery.ChargeLevel` returns `-1` (unsupported).
*   **Resolution:** On startup, check `Battery.PowerSource` and `Battery.ChargeLevel`. If telemetry is unavailable, gracefully disable the monitoring service and display a "Hardware Not Supported" message in the UI. Do not crash or throw unhandled exceptions.

### Preventing Duplicate Alerts (State Machine Rules)
An alert is only valid if ALL of the following are true:
1. `IsMonitoringEnabled == true`
2. `BatteryLevel <= ThresholdPercentage`
3. `PowerSource == PowerSource.Battery`
4. `HasAlertedInCurrentCycle == false`
5. `TimeSinceLastAlert >= CooldownMinutes`

**Reset Condition:** `HasAlertedInCurrentCycle` is set to `true` immediately after firing. It is reset to `false` **ONLY** when `PowerSource == PowerSource.AC` OR `BatteryLevel > ThresholdPercentage`.

---

## 7. Coding & Context Conventions

### Maintaining this Document
*   **Single Source of Truth:** `APP_CONTEXT.md` must be updated whenever the architecture, NuGet packages, database schema, or core state machine logic changes.
*   **AI Assistants:** When generating code, AI assistants must strictly adhere to the interfaces, namespaces, and state machine rules defined here. Do not invent new architectural layers without updating this file first.

### C# & .NET Conventions
*   **Naming:** PascalCase for classes, methods, properties. camelCase for local variables/parameters. `_camelCase` for private fields.
*   **Async/Await:** All I/O operations (SQLite, file system) must be asynchronous. Respect `CancellationToken` in long-running services.
*   **Dependency Injection:** All services must be injected via interfaces. No static singletons for business logic.

### Testability Guidelines
*   Keep `ReminderStateService` completely decoupled from UI and Native APIs. It should accept raw battery data (percentage, power source) as inputs and return state change decisions. This allows for 100% unit test coverage of the state machine without mocking hardware.
*   Provide a `FakeBatteryMonitorService` in the App project for UI debugging, allowing manual simulation of battery drain/charge via a debug slider.

### UI / Blazor Conventions
*   Keep Razor components (`*.razor`) focused purely on rendering and user interaction. 
*   Business logic must not exist in `@code` blocks. Delegate all logic to injected C# services.
*   Use CSS isolation (`*.razor.css`) for component-specific styling.

### Runtime Conventions
*   **Always run the app using `dotnet run --project BatteryReminder.App/BatteryReminder.App.csproj`. Never run `dotnet run` from the solution root.**

---

## 8. Phased Implementation Plan

*AI Assistants: Execute these phases sequentially. Do not skip ahead. Each phase must result in a compiling, verifiable state before proceeding to the next.*

### [x] Phase 0: Foundation & Core Logic (No UI/Hardware) — **COMPLETE**
*   **Scope:** Create `BatteryReminder.Core` class library. Implement `AppSettings`, `ReminderLog`, `IReminderStateService`, and the state machine logic. Create `xUnit` tests for the state machine (threshold triggers, cycle reset, cooldowns).
*   **Definition of Done:** `dotnet test` passes 100%. No MAUI references exist in the Core project.
*   **Verification:** `dotnet test BatteryReminder.Core.Tests/BatteryReminder.Core.Tests.csproj` → 17 passed, 0 failed.

### [x] Phase 1: MAUI Shell & Data Persistence — **COMPLETE**
*   **Scope:** Create `BatteryReminder.App`. Set up `sqlite-net-pcl`, `IDatabaseService`, and the basic Blazor layout. Build a Settings UI that reads/writes to SQLite. 
*   **Definition of Done:** App runs. Settings UI successfully saves and loads the threshold percentage across app restarts.
*   **Verification:** 
    *   `dotnet build BatteryReminder.App/BatteryReminder.App.csproj -f net10.0-windows10.0.19041.0` → Build succeeded.
    *   Manual: Change threshold to 25%, save, close app, reopen → threshold persists at 25%.

### Phase 2: Hardware Integration & Debugging
*   **Scope:** Implement `WindowsBatteryMonitorService` using `Microsoft.Maui.Devices.Battery`. Implement `FakeBatteryMonitorService` with a debug UI slider. Wire the state machine to listen to the battery service.
*   **Definition of Done:** UI displays live, accurate battery percentage and power state. Simulating a drop below the threshold via the Fake Service correctly triggers the state machine's "Alert Required" flag.

### Phase 3: Notification Delivery
*   **Scope:** Implement `WindowsNotificationService` using `Microsoft.Toolkit.Uwp.Notifications`. Connect the state machine's "Alert Required" event to trigger this service.
*   **Definition of Done:** When the Fake Service simulates a threshold breach, a native Windows Toast notification appears exactly once per cycle.

### Phase 4: Background & System Integration
*   **Scope:** Integrate `H.NotifyIcon.Maui`. Implement "minimize to tray" behavior. Configure Windows launch-at-startup (via Registry or StartupTask, depending on MSIX/unpackaged decision). Enforce single-instance execution.
*   **Definition of Done:** App minimizes to tray (not taskbar). Right-clicking tray icon shows "Exit" and "Settings". App survives a system reboot if "Launch at Startup" is enabled.

---

### Why this phased approach works with AI:
1. **Prevents Context Overload:** The AI only has to hold ~2-3 files in context per phase.
2. **Fast Feedback Loop:** Phase 0 relies on `xUnit`, which runs in milliseconds, allowing the AI to self-correct logic errors instantly without waiting for a MAUI build.
3. **Isolates Failure Modes:** If the Windows Toast notification fails (Phase 3), you know the Core logic and SQLite (Phases 0-2) are already solid and don't need to be rewritten.