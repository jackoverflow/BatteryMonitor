# APP_CONTEXT.md - Laptop Battery Charging Reminder

## Document Status
- **Status**: Planned baseline
- **Created**: 2026-11-21
- **Last updated**: 2026-11-21
- **Verified against implementation**: No
- **Next review trigger**: After initial project setup

---

## 1. AI Coding Rules
Write rules future AI assistants must follow:

- Read APP_CONTEXT.md before planning or implementing changes.
- Inspect relevant files before editing.
- Ask for clarification when requirements conflict.
- Do not invent tables, fields, routes, APIs, or configuration.
- Reuse existing patterns and naming.
- Make the smallest safe change.
- Avoid unrelated refactoring.
- Preserve public interfaces unless explicitly asked to change them.
- Add or update tests.
- Run relevant tests after changes.
- Report changed files and test results.
- Mention assumptions.
- Never expose secrets.
- Do not claim success without verification.
- Stop and report if a required dependency, environment variable, or service is unavailable.

---

## 2. Change Workflow
Define this workflow:

1. Understand the request.
2. Read APP_CONTEXT.md.
3. Inspect relevant documentation and source files.
4. Identify existing patterns.
5. List assumptions and ambiguities.
6. Propose a small implementation plan.
7. Wait for approval before making broad changes.
8. Implement the smallest complete change.
9. Add or update tests.
10. Run relevant validation commands.
11. Inspect the diff.
12. Report files changed, tests run, failures, and remaining risks.
13. Update only the affected APP_CONTEXT.md sections.

---

## 3. Context Usage Instructions
Explain that:
- This document is the stable project map.
- Source code and tests are the current source of truth.
- Documentation may become outdated and must be reconciled with the repository.
- The AI must not assume a documented feature is implemented.
- The AI must confirm names and types from current source files before writing code.

---

## 4. Project Overview & Architecture

### App Purpose
A .NET MAUI Blazor Hybrid desktop utility that monitors laptop battery percentage and power state, reminding the user to plug in their charger when the battery drops to or below a configurable threshold.

### Key Behaviors
- **Threshold-Based Alerting**: Triggers a desktop notification when `BatteryLevel <= TargetThreshold` AND `PowerSource == Battery` (discharging).
- **Anti-Spam / Cycle Management**: Prevents repeated notification spam within a single discharge cycle. Once an alert is fired, it will not fire again until the battery is plugged in or charged above the threshold.
- **State Reset**: Automatically resets the alert state when the charger is plugged in (`PowerSource == AC`) or when the battery level rises above the `TargetThreshold`.
- **Background & Startup**: Supports optional launch-at-startup and background-friendly behavior (minimizing to the system tray) to ensure continuous monitoring without UI intrusion.

### Target Platform
- **Primary**: Windows Desktop (Windows 10/11).
- **Secondary**: Cross-platform desktop portability (macOS, Linux) is architecturally supported via .NET MAUI, but Windows-specific notification/tray APIs are prioritized for the initial release.

### Tech Stack
- **Framework & UI**: .NET 8/10 MAUI Blazor Hybrid, C#, Razor Components, HTML5/CSS3.
- **Native Device APIs**: `Microsoft.Maui.Devices.Battery` (`ChargeLevel`, `PowerSource`, `BatteryInfoChanged` event).
- **Local Database**: SQLite (via `sqlite-net-pcl` and `SQLitePCLRaw.bundle_green`).
- **Notifications**: Windows Toast Notifications (via `Microsoft.Toolkit.Uwp.Notifications`).
- **System Tray**: `H.NotifyIcon` v2.4.1 (MAUI-compatible).
  - **Known Limitation**: The v2.x API exposes `ToolTipText`, `IconSource`, and `DoubleClickCommand` but does **not** expose `ContextMenu` or `ContextFlyout`. The app relies on `DoubleClickCommand` to restore the window. Right-click context menu is not available in this version.

### Architectural Layers (Strict Separation of Concerns)

**1. `BatteryReminder.Core` (Plain .NET Class Library, .NET 8)**
- Zero MAUI dependencies.
- Contains the `ReminderStateService` (state machine), `AppSettings` model, `ReminderLog` model, `BatteryState` model, and interfaces: `IReminderStateService`, `IBatteryMonitorService`, `INotificationService`, `IWindowService`, `IStartupService`.
- Enables rapid `xUnit` testing of business logic without hardware emulators or slow MAUI build loops.
- **Folder Structure:**
  - `Models/` — `AppSettings.cs`, `ReminderLog.cs`, `BatteryState.cs`
  - `Services/` — `IReminderStateService.cs`, `ReminderStateService.cs`, `IBatteryMonitorService.cs`, `INotificationService.cs`, `IWindowService.cs`, `IStartupService.cs`

**2. `BatteryReminder.App` (.NET MAUI Blazor Hybrid Project, .NET 10)**
- **UI Layer (Razor Components / CSS):** Live battery status dashboard (`Home.razor`), settings panel (`Settings.razor`).
- **Platform Services:** Concrete implementations of:
  - `IBatteryMonitorService` → `MauiBatteryMonitorService` (using `Microsoft.Maui.Devices.Battery`)
  - `IBatteryMonitorService` → `FakeBatteryMonitorService` (debug simulation via UI slider)
  - `INotificationService` → `WindowsNotificationService` (Windows Toast via `Microsoft.Toolkit.Uwp.Notifications`)
  - `IWindowService` → `WindowsWindowService` (WinUI 3 `AppWindow.Hide()/Show()`)
  - `IStartupService` → `WindowsStartupService` (Registry `HKCU\...\Run`)
- **System Tray:** Initialized in `Platforms/Windows/App.xaml.cs` using `H.NotifyIcon.TaskbarIcon` (native WinUI, no XAML required).
- **Data Layer:** SQLite persistence via `sqlite-net-pcl`, stored in `FileSystem.AppDataDirectory`.
- **Folder Structure:**
  - `Data/` — `IDatabaseService.cs`, `DatabaseService.cs`
  - `Services/` — `MauiBatteryMonitorService.cs`, `FakeBatteryMonitorService.cs`, `WindowsNotificationService.cs`, `IWindowService.cs`, `IStartupService.cs`, `INotificationService.cs`
  - `Platforms/Windows/` — `App.xaml.cs` (Single-instance Mutex, TrayIcon init), `Services/WindowsWindowService.cs`, `Services/WindowsStartupService.cs`
  - `Components/Pages/` — `Home.razor` (Dashboard), `Settings.razor`
  - `Components/Layout/` — `MainLayout.razor`, `NavMenu.razor`
  - `wwwroot/` — `index.html`, `app.css`, `lib/`

---

## 5. Data Schema & Configuration

### `AppSettings` (User Preferences)
```csharp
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
```

### `ReminderLog` (Audit/History)
```csharp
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
```

### `BatteryState` (Runtime State)
```csharp
public class BatteryState
{
    public int ChargeLevel { get; set; }
    public string PowerSource { get; set; } = "Unknown";
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}
```

---

## 6. Edge Cases & Reliability Rules

### Sleep / Hibernation Jumps
- **Scenario:** Laptop sleeps at 28%, wakes up at 9%. The `BatteryInfoChanged` event might not fire for the intermediate drop.
- **Resolution:** Implement a fallback `PeriodicTimer` (e.g., every 60 seconds) that forces a state evaluation. Detect system time jumps; if elapsed time since the last check is significantly larger than the timer interval, trigger an immediate forced evaluation.

### Plug / Unplug Transitions
- **Scenario:** User plugs in at 19%, alert fires. User unplugs at 19.5%.
- **Resolution:** The state machine strictly evaluates `PowerSource`. If `PowerSource == AC`, the `HasAlertedInCurrentCycle` flag is immediately reset to `false`, but no alert is fired. If it drops back to `Battery` and is still `<= Threshold`, the alert can fire again (subject to cooldown).

### Inaccurate or Unavailable Telemetry
- **Scenario:** Desktop PC or VM where `Battery.ChargeLevel` returns `-1` (unsupported).
- **Resolution:** On startup, check `Battery.PowerSource` and `Battery.ChargeLevel`. If telemetry is unavailable, gracefully disable the monitoring service and display a "Hardware Not Supported" message in the UI. Do not crash or throw unhandled exceptions.

### Preventing Duplicate Alerts (State Machine Rules)
An alert is only valid if ALL of the following are true:
1. `IsMonitoringEnabled == true`
2. `BatteryLevel <= ThresholdPercentage`
3. `PowerSource == PowerSource.Battery`
4. `HasAlertedInCurrentCycle == false`
5. `TimeSinceLastAlert >= CooldownMinutes`

**Reset Condition:** `HasAlertedInCurrentCycle` is set to `true` immediately after firing. It is reset to `false` **ONLY** when `PowerSource == PowerSource.AC` OR `BatteryLevel > ThresholdPercentage`.

---

## 7. NuGet Packages & Setup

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
dotnet add package H.NotifyIcon
dotnet add package H.NotifyIcon.Maui
```

### Service Registration (`MauiProgram.cs`)
```csharp
using BatteryReminder.App.Data;
using BatteryReminder.App.Services;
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

        // Data Layer
        builder.Services.AddSingleton<IDatabaseService, DatabaseService>();

        // Application/Service Layer (Core logic)
        builder.Services.AddSingleton<IReminderStateService, ReminderStateService>();

        // Platform Services (App layer)
        builder.Services.AddSingleton<INotificationService, WindowsNotificationService>();
        builder.Services.AddSingleton<IWindowService, Platforms.Windows.Services.WindowsWindowService>();
        builder.Services.AddSingleton<IStartupService, Platforms.Windows.Services.WindowsStartupService>();
        builder.Services.AddTransient<MainPage>();

#if WINDOWS
        builder.Services.AddSingleton<Platforms.Windows.Services.WindowsTrayService>();
#endif

        // Battery Monitor Service Registration:
        // - PRODUCTION: Use MauiBatteryMonitorService (real MAUI Battery API)
        // - DEBUG/TESTING: Use FakeBatteryMonitorService (manual simulation via UI slider)
        builder.Services.AddSingleton<IBatteryMonitorService, MauiBatteryMonitorService>();
        // builder.Services.AddSingleton<IBatteryMonitorService, FakeBatteryMonitorService>();

        return builder.Build();
    }
}
```

---

## 8. Coding & Context Conventions

### Maintaining this Document
- **Single Source of Truth:** `APP_CONTEXT.md` must be updated whenever the architecture, NuGet packages, database schema, or core state machine logic changes.
- **AI Assistants:** When generating code, AI assistants must strictly adhere to the interfaces, namespaces, and state machine rules defined here. Do not invent new architectural layers without updating this file first.

### C# & .NET Conventions
- **Naming:** PascalCase for classes, methods, properties. camelCase for local variables/parameters. `_camelCase` for private fields.
- **Async/Await:** All I/O operations (SQLite, file system) must be asynchronous. Respect `CancellationToken` in long-running services.
- **Dependency Injection:** All services must be injected via interfaces. No static singletons for business logic.

### Testability Guidelines
- Keep `ReminderStateService` completely decoupled from UI and Native APIs. It should accept raw battery data (percentage, power source) as inputs and return state change decisions. This allows for 100% unit test coverage of the state machine without mocking hardware.
- Provide a `FakeBatteryMonitorService` in the App project for UI debugging, allowing manual simulation of battery drain/charge via a debug slider.

### UI / Blazor Conventions
- Keep Razor components (`*.razor`) focused purely on rendering and user interaction.
- Business logic must not exist in `@code` blocks. Delegate all logic to injected C# services.
- Use CSS isolation (`*.razor.css`) for component-specific styling.

### Runtime Conventions
- **Always run the app using `dotnet run --project BatteryReminder.App/BatteryReminder.App.csproj`. Never run `dotnet run` from the solution root.**

---

## 9. Phased Implementation Plan

*AI Assistants: Execute these phases sequentially. Do not skip ahead. Each phase must result in a compiling, verifiable state before proceeding to the next.*

### [x] Phase 0: Foundation & Core Logic (No UI/Hardware) — **COMPLETE**
- **Scope:** Create `BatteryReminder.Core` class library. Implement `AppSettings`, `ReminderLog`, `BatteryState`, interfaces, and the state machine logic. Create `xUnit` tests for the state machine (threshold triggers, cycle reset, cooldowns).
- **Definition of Done:** `dotnet test` passes 100%. No MAUI references exist in the Core project.
- **Verification:** `dotnet test BatteryReminder.Core.Tests/BatteryReminder.Core.Tests.csproj` → 17 passed, 0 failed.

### [x] Phase 1: MAUI Shell & Data Persistence — **COMPLETE**
- **Scope:** Create `BatteryReminder.App`. Set up `sqlite-net-pcl`, `IDatabaseService`, and the basic Blazor layout. Build a Settings UI that reads/writes to SQLite.
- **Definition of Done:** App runs. Settings UI successfully saves and loads the threshold percentage across app restarts.
- **Verification:** 
  - `dotnet build BatteryReminder.App/BatteryReminder.App.csproj -f net10.0-windows10.0.19041.0` → Build succeeded.
  - Manual: Change threshold to 25%, save, close app, reopen → threshold persists at 25%.

### [x] Phase 2: Hardware Integration & Debugging — **COMPLETE**
- **Scope:** Implement `MauiBatteryMonitorService` using `Microsoft.Maui.Devices.Battery.BatteryInfoChanged`. Implement `FakeBatteryMonitorService` with a debug UI slider. Wire the state machine to listen to the battery service. Dashboard UI (`Home.razor`) displays live battery % and power source.
- **Definition of Done:** UI displays live, accurate battery percentage and power state. Simulating a drop below the threshold via the Fake Service correctly triggers the state machine's "Alert Required" flag. Debug panel allows manual battery level (0-100 slider) and power source (Battery/AC dropdown) simulation.
- **Verification:** 
  - `dotnet build` succeeds.
  - Manual (Fake Service): Set slider to 15%, select "Battery", click Apply → Dashboard shows red "⚠ CHARGE YOUR LAPTOP".
  - Manual (Fake Service): Move slider to 10%, click Apply → No second alert (cooldown respected).
  - Manual (Fake Service): Select "AC", click Apply → State resets to green.

### [x] Phase 3: Notification Delivery — **COMPLETE**
- **Scope:** Implement `WindowsNotificationService` using `Microsoft.Toolkit.Uwp.Notifications.ToastContentBuilder`. Connect the state machine's "Alert Required" event to trigger this service. Add "Send Test Notification" button in debug panel.
- **Definition of Done:** When the Fake Service simulates a threshold breach, a native Windows Toast notification appears exactly once per cycle. Toast includes title "⚠ Low Battery", body "Battery is at {level}%. Please plug in your charger.", and app icon. Try-catch wrapper prevents crashes on unpackaged MAUI apps. Test button fires independent toast.
- **Verification:** 
  - `dotnet build` succeeds.
  - Manual: Trigger alert via Fake Service → Windows Toast appears.
  - Manual: Click "📬 Send Test Notification" → "✅ Test Notification" toast appears.

### [x] Phase 4: Background & System Integration — **COMPLETE**
- **Scope:** Single-instance enforcement via `Mutex` in `Platforms/Windows/App.xaml.cs`. Launch-at-startup via Registry (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) in `WindowsStartupService`. Minimize-to-tray via `IWindowService.Hide()/Show()` using WinUI 3 `AppWindow`. System tray icon via `H.NotifyIcon.TaskbarIcon` initialized in `App.xaml.cs.OnLaunched` with `IconSource="ms-appx:///appiconfg.svg"`, `ToolTipText="Battery Monitor"`, `DoubleClickCommand` to restore window. Settings UI binds `MinimizeToTray` and `LaunchAtStartup` to `AppSettings`.
- **Definition of Done:** 
  - Second app launch exits immediately (Mutex held).
  - "Launch at Windows Startup" toggle creates/removes Registry value.
  - Window close hides to tray when `MinimizeToTray=true` (via `CloseRequested` event).
  - Tray icon appears in system notification area; double-click restores window.
  - All Phase 0-3 features remain functional.
- **Verification:**
  - `dotnet build` succeeds.
  - `dotnet test BatteryReminder.Core.Tests/BatteryReminder.Core.Tests.csproj` → 17 passed.
  - Manual: Toggle startup setting → verify in `regedit`.
  - Manual: Close window → verify tray icon persists; double-click → window restores.

---

## 10. Known Issues / Technical Debt

1. **H.NotifyIcon Context Menu**: v2.4.1 does not expose `ContextMenu`/`ContextFlyout`. Users must double-click tray icon to restore window.
2. **Toast Scenario Reminder**: Using `ToastScenario.Reminder` keeps toast visible until dismissed. If sound looping is undesirable, ensure `Audio = null` (default sound plays once) or `Audio = new ToastAudio { Silent = true }`.
3. **AUMID Registration**: Process-level AUMID set via `SetCurrentProcessExplicitAppUserModelID("BatteryReminder.App")`. Start Menu shortcut creation is attempted but may not fully set `System.AppUserModel.ID` on the shortcut property store.
4. **Nullability Warnings**: Several CS8600/CS8602/CS8618/CS8622 warnings exist in the codebase related to nullable reference types. These do not affect runtime behavior but should be addressed in a future cleanup pass.