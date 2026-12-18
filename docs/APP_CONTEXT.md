# Application Context

## 1. Document Purpose

This document provides a verified baseline context for AI coding assistants working on the BattMon project. It defines the project's architecture, conventions, and rules for safe, consistent changes. Future AI assistants must read this document before proposing or implementing any changes.

## 2. Project Identity

| Property | Value |
|----------|-------|
| **Project Name** | BattMon (BatteryReminder) |
| **Description** | A .NET MAUI Blazor Hybrid desktop utility that monitors laptop battery percentage and power state, reminding users to plug in their charger when battery drops to or below a configurable threshold. |
| **Primary Business Problem** | Laptop users need automated, configurable low-battery reminders with anti-spam logic, startup/tray integration, and persistent settings. |
| **Primary Users** | Windows 10/11 laptop users (single-user local desktop utility). |
| **Current Status** | v1.1.0 shipped. Core functionality + Unplug Reminder (Battery Health Preservation) implemented and tested. |
| **Repository Root** | `C:\Users\piole\source\repos\BattMon` |

## 3. Technology Stack

| Area | Technology | Version | Evidence or Location |
|------|------------|---------|---------------------|
| Language | C# | 12+ (nullable enabled) | `BatteryReminder.Core.csproj`, `BatteryReminder.App.csproj` |
| Framework | .NET MAUI Blazor Hybrid | .NET 10 (App), .NET 8 (Core) | `BatteryReminder.App.csproj`, `BatteryReminder.Core.csproj` |
| UI | Razor Components, HTML5/CSS3 | Pure CSS (no frameworks) | `wwwroot/app.css`, `Components/Pages/Home.razor` |
| Backend/API | N/A (local desktop app) | N/A | No API layer |
| Database | SQLite | `sqlite-net-pcl` 1.11.285 | `BatteryReminder.App.csproj`, `Data/DatabaseService.cs` |
| Authentication | None | N/A | No auth implementation |
| Testing | xUnit | 2.5.3 | `BatteryReminder.Core.Tests.csproj` |
| Build Tools | MSBuild, MAUI XAML Source Gen | `MauiXamlInflator=SourceGen` | `BatteryReminder.App.csproj` |
| Hosting/Deployment | Windows unpackaged desktop | Windows 10.0.17763+ | `BatteryReminder.App.csproj` |

## 4. Repository Structure

```
BattMon/
├── BatteryReminder.Core/              # Plain .NET 8 Class Library (zero MAUI deps)
│   ├── Models/                        # AppSettings, BatteryState, ReminderLog
│   ├── Services/                      # IReminderStateService, ReminderStateService, IBatteryMonitorService
│   └── BatteryReminder.Core.csproj
├── BatteryReminder.Core.Tests/        # xUnit test project (net8.0)
│   └── Services/ReminderStateServiceTests.cs
├── BatteryReminder.App/               # MAUI Blazor Hybrid Project (net10.0)
│   ├── Data/                          # IDatabaseService, DatabaseService (SQLite)
│   ├── Services/                      # Platform implementations (MauiBatteryMonitorService, WindowsNotificationService, etc.)
│   ├── Platforms/Windows/             # WinUI-specific: App.xaml.cs, WindowsWindowService, WindowsStartupService, WindowsTrayService
│   ├── Components/
│   │   ├── Layout/MainLayout.razor    # App header + two-column CSS grid
│   │   └── Pages/Home.razor           # Single-page dashboard + settings
│   ├── wwwroot/
│   │   ├── app.css                    # Fluent-inspired CSS (design tokens)
│   │   └── index.html                 # Blazor WebView host
│   ├── MauiProgram.cs                 # DI container setup
│   ├── App.xaml.cs                    # Window title = "Battery Reminder"
│   └── BatteryReminder.App.csproj
├── docs/APP_CONTEXT.md                # This document
├── BatteryReminder.Core.csproj
├── BatteryReminder.App.csproj
├── BatteryReminder.Core.Tests.csproj
└── BattMon.slnx                       # Solution file (BatteryReminder.App + Core + Core.Tests)
```

**Note**: Duplicate `Platforms/`, `App.xaml.cs`, `MauiProgram.cs`, `Components/`, `wwwroot/`, and `Resources/` exist at root level as a complete legacy MAUI template app (`BattMon.csproj`, `RootNamespace=BattMon`). `BatteryReminder.App/` versions are the active ones. `BattMon.slnx` references only `BatteryReminder.App`, `BatteryReminder.Core`, and `BatteryReminder.Core.Tests`; `BattMon.csproj` remains on disk but is no longer built by the solution.

## 5. Architecture Overview

### Overall Architecture
Clean separation between platform-agnostic core logic (`.NET 8` class library) and MAUI platform implementation (`.NET 10` Blazor Hybrid app).

### Major Layers and Modules
1. **Core** (`BatteryReminder.Core`): State machine, models, interfaces — zero MAUI dependencies
2. **App** (`BatteryReminder.App`): MAUI Blazor Hybrid, platform services, UI components, DI setup
3. **Platform** (`Platforms/Windows`): WinUI window sizing, AUMID, tray icon, registry startup

### UI-to-Backend Communication
- Blazor components inject services via DI
- Services communicate via events (`StateChanged`) and direct method calls
- No HTTP API layer

### Data Flow
```
Battery.BatteryInfoChanged (MAUI) 
  → MauiBatteryMonitorService.CurrentState (live getter) 
  → StateChanged event 
  → Home.razor.OnBatteryStateChanged() 
  → ReminderStateService.EvaluateState() 
  → EvaluationResult 
  → WindowsNotificationService.ShowBatteryAlert() 
  → ToastNotificationManager (AUMID)
```

### Business Rule Location
- **Core**: `ReminderStateService.EvaluateState()` — anti-spam, cooldown, cycle management
- **App**: inline `PowerSource` switch expression in `MauiBatteryMonitorService.CurrentState` — MAUI enum to `"AC"`/`"Battery"` mapping (no `MapPowerSource()` method exists)

### Validation Location
- **Core**: State machine enforces alert conditions
- **App**: `Home.razor` guards nulls, `DatabaseService` creates defaults

### Authentication and Authorization Flow
None implemented. Single-user local desktop utility.

### External Services
- Windows Toast Notification system (via `ToastNotificationManager`)
- Windows Registry (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`)
- MAUI Essentials Battery API

### Background Jobs or Scheduled Processes
- Battery monitoring via `Battery.BatteryInfoChanged` event (system-driven)
- **Implemented**: 60-second `PeriodicTimer` fallback in Home.razor PollLoopAsync for sleep/wake jumps

## 6. Core Domain Concepts

### AppSettings
- **Purpose**: User preferences persisted to SQLite
- **Definition**: `BatteryReminder.Core/Models/AppSettings.cs`
- **Relationships**: Single active record (Id PK)
- **Business Rules**: 
  - `ThresholdPercentage` default 20, range 5-50 per UI slider
  - `CooldownMinutes` default 5, range 1-30 (0 prevented to avoid toast spam) per UI slider
  - `UnplugReminderEnabled` default true
  - `UnplugThresholdPercentage` default 90, range 80-100
  - `UnplugDurationMinutes` default 120, range 30-360
  - Boolean flags for feature toggles
- **Status Values**: N/A (configuration only)
- **Constraints**: SQLite `[DefaultValue]` attributes; no validation attributes on model

### ReminderLog (Removed)

The `ReminderLog` entity was removed as it was unused. The audit trail feature was not implemented.

### BatteryState
- **Purpose**: Runtime battery telemetry
- **Definition**: `BatteryReminder.Core/Models/BatteryState.cs`
- **Relationships**: Transient runtime object from battery service
- **Business Rules**: 
  - `ChargeLevel`: 0-100 (from MAUI 0.0-1.0)
  - `PowerSource`: `"AC"` or `"Battery"` only — `MauiBatteryMonitorService` collapses `BatteryPowerSource.AC` and `Usb` to `"AC"` and every other value, including `Unknown` and `Unsupported`, to `"Battery"`
  - The `FeatureNotSupportedException` path (desktop/VM with no battery) bypasses the mapping and returns `"Unsupported"` with `ChargeLevel = -1`
  - `"Unknown"` is only the `BatteryState` property initializer default; `MauiBatteryMonitorService` always overwrites it, so no runtime value reaches the UI as `"Unknown"`
  - `LastUpdated`: Local timestamp (DateTime.Now)
- **Constraints**: Plain C# class, no persistence attributes

### EvaluationResult (Enum)
- **Purpose**: State machine decision output
- **Definition**: `BatteryReminder.Core/Services/IReminderStateService.cs`
- **Values**: 
  - `NoAction` — conditions not met
  - `AlertRequired` — fire notification (new alert)
  - `UnplugAlertRequired` — fire unplug reminder notification
  - `AlreadyAlerting` — in cooldown, suppress
  - `StateReset` — cycle ended (AC plugged or charged above threshold)

### ReminderStateService (State Machine)
- **Purpose**: Anti-spam alert logic with cycle management
- **Definition**: `BatteryReminder.Core/Services/ReminderStateService.cs`
- **Internal State**: `_hasAlertedInCurrentCycle` (bool), `_lastAlertTime` (DateTime?)
- **Rules**:
  1. Alert only if: monitoring enabled AND level ≤ threshold AND on battery AND not already alerted AND cooldown elapsed
  2. Reset cycle when: AC plugged OR level > threshold
  3. Cooldown: configurable minutes between alerts during same cycle

## 7. Main Workflows

### Workflow: Battery Monitoring & Alerting
- **Actor**: System (battery hardware) → User
- **Starting Condition**: App running, monitoring enabled
- **Main Steps**:
  1. MAUI `Battery.BatteryInfoChanged` fires
  2. `MauiBatteryMonitorService` maps to `BatteryState`, fires `StateChanged`
  3. `Home.razor` calls `ReminderStateService.EvaluateState()`
  4. State machine returns `EvaluationResult`
  5. If `AlertRequired`: `WindowsNotificationService.ShowBatteryAlert()`
  6. Toast appears via explicit `ToastNotifier` with AUMID
- **Expected Result**: Toast notification appears once per discharge cycle when threshold breached
- **Important Validations**: 
  - Monitoring enabled
  - Level ≤ threshold
  - Power source == Battery
  - Not already alerted this cycle
  - Cooldown elapsed
- **Failure Cases**: 
  - AUMID not registered → toast silently fails
  - Battery API unsupported → returns -1 (not handled)
- **Relevant Files**: 
  - `BatteryReminder.App/Services/MauiBatteryMonitorService.cs`
  - `BatteryReminder.Core/Services/ReminderStateService.cs`
  - `BatteryReminder.App/Services/WindowsNotificationService.cs`
  - `BatteryReminder.App/Components/Pages/Home.razor`
- **Relevant Tests**: `BatteryReminder.Core.Tests/Services/ReminderStateServiceTests.cs` (18 tests)

### Workflow: Unplug Reminder (Battery Health)
- **Actor**: System (AC power state) → User
- **Starting Condition**: App running, Unplug Reminder enabled, PowerSource == "AC", ChargeLevel >= UnplugThresholdPercentage.
- **Main Steps**:
  1. `ReminderStateService.EvaluateState()` tracks time above threshold.
  2. If duration >= `UnplugDurationMinutes` and cooldown elapsed, returns `UnplugAlertRequired`.
  3. `Home.razor` calls `WindowsNotificationService.ShowUnplugAlert()`.
  4. Toast appears via AUMID; in-app amber banner displays.
- **Reset Condition**: Unplugged or level drops below threshold.

### Workflow: Settings Persistence
- **Actor**: User
- **Starting Condition**: User modifies settings in dashboard
- **Main Steps**:
  1. User changes sliders/toggles in Home.razor
  2. Clicks "Save" button → `HandleSave()`
  6. `DatabaseService.SaveSettingsAsync()` upserts to SQLite
  7. `StartupService.SetLaunchAtStartupAsync()` writes/removes Registry value
- **Expected Result**: Settings persist across app restarts; startup registry entry updated
- **Important Validations**: SQLite upsert; Registry write succeeds
- **Failure Cases**: Registry access denied (logged, not thrown)
- **Relevant Files**:
  - `BatteryReminder.App/Components/Pages/Home.razor`
  - `BatteryReminder.App/Data/DatabaseService.cs`
  - `BatteryReminder.App/Platforms/Windows/Services/WindowsStartupService.cs`
- **Relevant Tests**: None (integration only)

### Workflow: Single Instance Enforcement
- **Actor**: OS / User
- **Starting Condition**: Second app launch attempt
- **Main Steps**:
  1. WinUI `App` constructor creates `Mutex("Global\\BattMon_SingleInstance")`
  2. If mutex exists → `Process.Kill()` current process
- **Expected Result**: Only one instance runs
- **Relevant Files**: `BatteryReminder.App/Platforms/Windows/App.xaml.cs`

### Workflow: Tray Integration & Window Management
- **Actor**: User
- **Starting Condition**: App running, user clicks close (MinimizeToTray=true) or double-clicks tray icon
- **Main Steps**:
  1. WinUI `OnLaunched` creates `TaskbarIcon` with `DoubleClickCommand` → `IWindowService.Show()`
  2. Close requested → `IWindowService.Hide()` if `MinimizeToTray` enabled
  3. `WindowsWindowService` uses `AppWindow.Hide()`/`Show()`
- **Expected Result**: Window hides to tray, double-click restores
- **Important Validations**: `MinimizeToTray` is read from `ISettingsCache` (populated by `Home.razor` on load and on save), not from the database, in the close handler
- **Failure Cases**:
  - **There is no reachable way to exit the application from the UI or the tray while `MinimizeToTray` is true (the default).** `App.xaml.cs` guards the close interception with `_isReallyExiting`, but that field is never assigned anywhere (`warning CS0649: Field 'App._isReallyExiting' is never assigned to`), `TaskbarIcon` is configured with `ToolTipText`, `IconSource`, and `DoubleClickCommand` only, and `MainPage`'s `ShowWindowCommand`/`ExitCommand` are defined but bound by nothing (`MainPage.xaml` hosts only the `BlazorWebView`). Stopping the app requires killing the process.
  - `WindowsTrayService.Initialize()` is a placeholder (its body is a comment); the real tray setup is `InitializeNativeTrayIcon()` called from `OnLaunched`, so injecting the service has no effect.
  - `MinimizeToTray` disabled → close proceeds normally (`args.Cancel` stays false).
- **Relevant Files**:
  - `BatteryReminder.App/Platforms/Windows/App.xaml.cs`
  - `BatteryReminder.App/Platforms/Windows/Services/WindowsWindowService.cs`
  - `BatteryReminder.App/Services/SettingsCache.cs`

## 8. Data and Persistence

| Property | Detail |
|----------|--------|
| **Database Technology** | SQLite (`sqlite-net-pcl` 1.11.285 + `SQLitePCLRaw.bundle_green` 2.1.11) |
| **Database File** | `batteryreminder.db3` in `FileSystem.AppDataDirectory` |
| **Important Tables** | `AppSettings` (config) |
| **Relationships** | None |
| **Migrations** | Idempotent `ALTER TABLE ADD COLUMN` migration for `MinimizeToTray`/`LaunchAtStartup` on init and idempotent `ALTER TABLE` for `UnplugReminderEnabled`, `UnplugThresholdPercentage`, `UnplugDurationMinutes` |
| **Data-Access Classes** | `DatabaseService` (singleton, `IDatabaseService`) |
| **Transactions** | None explicit; individual async operations |
| **Soft Deletion** | None |
| **Auditing** | None (ReminderLog table removed) |
| **Seed Data** | `GetSettingsAsync()` creates default `AppSettings` if missing |
| **Validation** | SQLite constraints only; no model validation attributes |
| **Tenant/Ownership** | Single-user local; no boundaries |

## 9. Authentication and Authorization

| Aspect | Status |
|--------|--------|
| Authentication Provider | None |
| Login/Session Flow | None |
| User Roles | None |
| Permissions | None |
| Resource Ownership | Single-user local |
| Tenant Isolation | N/A |
| API Authorization | N/A (no API) |
| Frontend Route Protection | N/A (single page) |
| Server-Side Enforcement | N/A |
| **Gaps/Risks** | No authentication; any local user can modify settings |

## 10. Coding Conventions

| Category | Convention |
|----------|------------|
| File Naming | PascalCase for classes/components (`Home.razor`, `ReminderStateService.cs`) |
| Directory Naming | PascalCase (`Models/`, `Services/`, `Components/Pages/`) |
| Components | Razor with `@page`, `@inject`, `@code` block; no CSS isolation (global `app.css`) |
| Classes/Functions/Variables | PascalCase types/methods; camelCase locals/parameters; `_camelCase` private fields |
| Types/Interfaces | `I` prefix for interfaces (`IReminderStateService`); enums in service files |
| Error Handling | Try/catch with `Console.WriteLine` logging; null guards with `?.` and `??` |
| Logging | `Console.WriteLine($"[Category] Message: {ex}")` pattern; `Debug.WriteLine` in platform code |
| Validation | State machine validates business rules; SQLite constraints for data |
| Async Code | `async Task` for I/O; `await` throughout; no `.Result`/`.Wait()` |
| State Management | Blazor component fields + DI singletons for services |
| Database Queries | `sqlite-net-pcl` async (`FirstOrDefaultAsync`, `InsertAsync`, `UpdateAsync`, `ToListAsync`) |
| Comments/Documentation | Minimal inline; `APP_CONTEXT.md` is authoritative reference |

**If no convention is clearly established**: Follow the convention used by the nearest similar existing file.

## 11. Testing and Verification

| Aspect | Detail |
|--------|--------|
| Test Framework | xUnit 2.5.3 |
| Test Directory | `BatteryReminder.Core.Tests/Services/` |
| Unit Test Command | `dotnet test BatteryReminder.Core.Tests/BatteryReminder.Core.Tests.csproj` |
| Integration Tests | None |
| End-to-End Tests | None |
| Lint Commands | None configured |
| Type-Check Commands | None configured (`Nullable=enable` in csproj only) |
| Build Command | `dotnet build BatteryReminder.App/BatteryReminder.App.csproj -f net10.0-windows10.0.19041.0` |
| Required Environment | .NET 10 SDK, Windows 10.0.17763+ for Windows target |
| Known Test Limitations | 
  - Only Core state machine tested (23 tests)
  - No UI, integration, or platform service tests
  - No test for `FakeBatteryMonitorService`
  - No test for notification service, database service, or tray/window services |

## 12. Development Commands

| Task | Command | Notes |
|------|---------|-------|
| Install dependencies | `dotnet restore` | Implicit in build |
| Start development server | N/A (desktop app) | Use `dotnet run` |
| Run tests | `dotnet test BatteryReminder.Core.Tests/BatteryReminder.Core.Tests.csproj` | 23 tests, ~30ms |
| Run linting | N/A | Not configured |
| Run type checking | N/A | Not configured |
| Build project (Windows) | `dotnet build BatteryReminder.App/BatteryReminder.App.csproj -f net10.0-windows10.0.19041.0` | Primary target. Prefer this over `dotnet build BattMon.slnx`, which also builds the Android/iOS/MacCatalyst targets of the same project |
| Validate solution contents | `dotnet sln BattMon.slnx list` | Should list only `BatteryReminder.App`, `BatteryReminder.Core.Tests`, `BatteryReminder.Core` |
| Run app (Windows) | `dotnet run --project BatteryReminder.App/BatteryReminder.App.csproj -f net10.0-windows10.0.19041.0` | From repo root |
| Run migrations | N/A | SQLite code-first, no migrations |
| Seed data | N/A | `DatabaseService.GetSettingsAsync()` creates defaults |

## 13. Environment Configuration

| Name | Purpose | Required | Source | Used By |
|------|---------|----------|--------|---------|
| (None documented) | | | | |

No environment variables are used or documented. All configuration is in SQLite or Windows Registry.

## 14. Important Files

| File | Responsibility | When an AI Assistant Should Inspect It |
|------|----------------|----------------------------------------|
| `BatteryReminder.Core/Services/ReminderStateService.cs` | Core state machine (anti-spam, cooldown, cycle) | Any change to alert logic, thresholds, cooldowns |
| `BatteryReminder.Core/Services/IReminderStateService.cs` | State machine contract + `EvaluationResult` enum | Interface changes, new result types |
| `BatteryReminder.Core/Models/AppSettings.cs` | User preferences + SQLite attributes | New settings, default values, validation |
| `BatteryReminder.App/Services/MauiBatteryMonitorService.cs` | MAUI Battery API wrapper → `StateChanged` event | Battery mapping, event subscription |
| `BatteryReminder.App/Services/WindowsNotificationService.cs` | Windows Toast with explicit AUMID notifier | Toast content, AUMID, sound behavior |
| `BatteryReminder.App/Data/DatabaseService.cs` | SQLite async CRUD for settings + logs | Schema changes, new queries |
| `BatteryReminder.App/Platforms/Windows/App.xaml.cs` | Single-instance mutex, AUMID, tray icon, window sizing | Startup, tray, window behavior |
| `BatteryReminder.App/Components/Pages/Home.razor` | Single-page dashboard + settings form | UI layout, event wiring, save logic |
| `BatteryReminder.App/Components/Layout/MainLayout.razor` | Header + two-column CSS grid | Layout structure |
| `BatteryReminder.App/wwwroot/app.css` | Fluent design tokens + component classes | Visual styling, new components |
| `BatteryReminder.App/MauiProgram.cs` | DI registrations (all singletons) | New services, registration changes |
| `BatteryReminder.App/Platforms/Windows/Services/WindowsWindowService.cs` | WinUI `AppWindow.Hide()`/`Show()` | Window visibility |
| `BatteryReminder.App/Platforms/Windows/Services/WindowsStartupService.cs` | Registry `HKCU\...\Run` management | Startup toggle |
| `BatteryReminder.Core.Tests/Services/ReminderStateServiceTests.cs` | 23 state machine tests | Test coverage for new rules |
| `docs/APP_CONTEXT.md` | This document | Before any task |

## 15. Known Limitations and Technical Debt

| Description | Evidence | Risk | Affected Area | Blocks New Work |
|-------------|----------|------|---------------|-----------------|
| H.NotifyIcon v2.4.1 lacks ContextMenu/ContextFlyout | `App.xaml.cs` uses only `DoubleClickCommand` | Users must double-click tray icon; no right-click menu | Tray UX | No |
| **No exit path when MinimizeToTray is on** — `_isReallyExiting` is declared but never assigned, and no Exit command exists anywhere | `Platforms/Windows/App.xaml.cs:25` (+ `warning CS0649` in build output), `:109-127`, `InitializeNativeTrayIcon()` `:171-192`; `MainPage.xaml.cs:33-34` commands unbound | Close is always cancelled and hidden; the app can only be stopped by killing the process | Tray / app lifecycle | Yes — blocks any "quit the app" support |
| `WindowsTrayService` is a no-op placeholder | `Platforms/Windows/Services/WindowsTrayService.cs:25-29` (body is a comment) | Misleading seam; tray work actually happens in `App.xaml.cs` | Tray UX | No |
| Toast AUMID shortcut incomplete | `SetShortcutAppUserModelId` doesn't set `System.AppUserModel.ID` on `.lnk` | Toast may fail on fresh installs | Notification reliability | No |
| Nullability warnings (CS8600/8602/8618/8622) | Build output shows 15+ warnings | Potential NRE at runtime | Services, Razor, WinUI | No |
| **RESOLVED**: 60s PeriodicTimer implemented in Home.razor | `APP_CONTEXT.md` documents 60s fallback | Sleep/wake battery jumps missed | Battery monitoring accuracy | No |
| **RESOLVED**: CurrentState try/catch returns -1/'Unsupported', UI guards it | `APP_CONTEXT.md` mentions graceful disable | App may crash on desktops/VMs | Battery monitoring | No |
| No CI/CD pipeline | No GitHub Actions, no build validation | Undetected regressions | All changes | No |
| APP_CONTEXT.md outdated | References deleted files (`Settings.razor`, `NavMenu.razor`), old slider ranges | Misleading for AI assistants | Documentation accuracy | No |

## 16. AI Coding Rules

- Read this document before proposing or implementing changes.
- Inspect relevant files before editing.
- Ask for clarification when requirements conflict.
- Do not invent database tables, fields, routes, APIs, or configuration.
- Reuse existing patterns and naming.
- Make the smallest safe change.
- Avoid unrelated refactoring.
- Preserve public interfaces unless explicitly asked to change them.
- Add or update tests.
- Run relevant tests after changes.
- Report changed files.
- Report test results.
- Mention assumptions.
- Never expose secrets.
- Do not claim success without verification.
- Stop and report if a required dependency, environment variable, or service is unavailable.

## 17. Change Workflow

Define this workflow for future AI-assisted development:

1. Understand the request.
2. Inspect relevant documentation and source files.
3. Identify existing patterns.
4. List assumptions and ambiguities.
5. Propose a small implementation plan.
6. Wait for approval before making broad changes.
7. Implement the smallest complete change.
8. Add or update tests.
9. Run relevant validation commands.
10. Inspect the diff.
11. Report files changed, tests run, failures, and remaining risks.

## 18. Context Usage Instructions

- Read this document first.
- Read only the relevant referenced files for the current task.
- Treat source code and current tests as more authoritative than outdated documentation.
- Do not assume that a documented feature is implemented.
- Confirm names and types from the current source before writing code.
- Ask for additional files when the available context is insufficient.

## 19. Known Future Roadmap

The following features are planned but not yet implemented. AI assistants should align suggestions with this roadmap and avoid duplicating planned work.

| Feature | Description | Priority | Related Files |
|---------|-------------|----------|---------------|
| **CI/CD Pipeline** | GitHub Actions for build, test, and validation on PR/merge | High | `.github/workflows/` (to be created) |
| **Tray Context Menu** | Right-click menu with **Exit** (must set `_isReallyExiting = true` before `Environment.Exit(0)`, otherwise the close handler re-hides the window) and Show. Requires an H.NotifyIcon upgrade or a native `MenuFlyout` | High | `Platforms/Windows/App.xaml.cs`, `WindowsTrayService.cs` |
| **Audit Log UI** | View `ReminderLog` entries in Settings or separate page | Low | `Home.razor`, `DatabaseService.cs` |
| **Localization Support** | Resource files for multi-language support | Low | `Resources/`, `Home.razor`, `Settings` components |

## 20. AI Context Loading Order

AI assistants must load context in this priority order to avoid contradictory advice:

1. **`APP_CONTEXT.md`** — Project identity, tech stack, repo structure, commands, known limitations
2. **Relevant source files** — Only the files directly relevant to the current task

Do not skip to source files without reading the context document first.

## 21. Issue Tracker for Inconsistencies

Known inconsistencies and documentation debts are tracked in the project issue tracker (GitHub Issues). Do not maintain inline lists in this document.

- See: **GitHub Issues** for current inconsistencies, documentation debts, and cleanup tasks.
- Do not add inline inconsistency lists to this document — they become stale immediately.

## 22. Glossary of Domain Terms

| Term | Definition |
|------|------------|
| **Cycle** | A single discharge period from when the charger is unplugged (AC → Battery) until the charger is plugged back in (Battery → AC) or battery charges above threshold. The alert state resets at cycle boundaries. |
| **Cooldown** | Minimum time (in minutes) that must elapse between two alert notifications within the same discharge cycle. Prevents notification spam when battery level fluctuates near the threshold. Configured via `AppSettings.CooldownMinutes`. |
| **AUMID** | Application User Model ID (`BatteryReminder.App`). Required for Windows Toast notifications to appear correctly in Action Center and respect user notification settings. Set via `SetCurrentProcessExplicitAppUserModelID`. |
| **AppDataDirectory** | Per-user application data folder (`%LOCALAPPDATA%\BatteryReminder\` on Windows). Used for SQLite database (`batteryreminder.db3`) and diagnostics log (`toast_log.txt`). Accessed via `FileSystem.AppDataDirectory` (MAUI Essentials). |
| **MAUI Blazor Hybrid** | .NET MAUI application pattern where Blazor WebView hosts the UI (Razor components) while MAUI provides native platform access (battery, windowing, tray). |
| **ToastScenario.Reminder** | Windows Toast scenario that keeps the notification on screen until dismissed by the user (up to ~25 seconds), without looping the sound. Used for battery alerts. |
| **Cycle Reset** | The alert state (`HasAlertedInCurrentCycle`) is cleared when: (a) power source changes to AC, OR (b) battery level rises above the configured threshold. |
| **ToastLogger** | Static diagnostic logger (`BatteryReminder.App.Services.ToastLogger`) that writes timestamped entries to `toast_log.txt` in `AppDataDirectory`. Used for debugging notification and background handler issues. |

## 23. Verification Report

### Facts Verified from Repository
- All projects build successfully (`dotnet build` passes)
- 23 Core unit tests pass (`dotnet test` passes)
- Architecture matches: Core (net8.0) + App (net10.0) separation
- DI registrations in `MauiProgram.cs` match service implementations
- Single-page dashboard (`Home.razor`) with battery status + settings
- Window title "Battery Reminder" set in `App.xaml.cs`
- WinUI window sizing 860×640 centered in `Platforms/Windows/App.xaml.cs`
- Toast notifications use explicit AUMID notifier with `ToastScenario.Reminder`
- Settings persist to SQLite; startup toggle writes to Registry
- Single-instance mutex enforced in WinUI `App` constructor
- Tray icon via `H.NotifyIcon.TaskbarIcon` with double-click restore — and **no Exit path** (see §7 Tray workflow failure cases and §15)
- `BatteryState.PowerSource` values produced by the MAUI service are only `"AC"`, `"Battery"`, or `"Unsupported"` (unsupported-hardware path) — see §6

### Facts Marked as Unknown
- ~~Whether `BattMon.csproj` (referenced in `.slnx`) exists or is legacy~~ — resolved: it exists as the unused template app and is no longer referenced by `BattMon.slnx`
- Which `MauiProgram.cs`/`App.xaml.cs` at root level are active (App project versions appear active)
- Exact toast sound behavior difference between `Audio=null` vs `Audio=Silent`
- Whether multi-monitor DPI scaling affects window centering

### Assumptions Made
- `BatteryReminder.App/` is the active MAUI project (has `MauiProgram.cs` with full DI)
- Root-level duplicates are legacy from project template
- `FakeBatteryMonitorService` is for debugging only (commented out in DI)
- `ReminderLog` was removed (unused audit feature)
- No authentication planned (single-user utility)

### Potential Inconsistencies Found
- `APP_CONTEXT.md` references deleted `Settings.razor` and `NavMenu.razor`
- Old `APP_CONTEXT.md` shows slider ranges 0-30/1-100; current CSS uses 5-50/0-30
- `APP_CONTEXT.md` mentions debug panel; removed in current `Home.razor`
- ~~`BattMon.slnx` references missing `BattMon.csproj`~~ — resolved 2026-11-23: the solution now references `BatteryReminder.App`, `BatteryReminder.Core`, and `BatteryReminder.Core.Tests`; `BattMon.csproj` remains on disk, unreferenced
- Duplicate platform/entry files at root vs `BatteryReminder.App/`

### Recommended Documentation Updates
1. Update `APP_CONTEXT.md` (this document) to match current implementation
2. ~~Remove `BattMon.slnx` or add missing `BattMon.csproj`~~ — done 2026-11-23: `BattMon.slnx` now points at `BatteryReminder.App` + `BatteryReminder.Core` + `BatteryReminder.Core.Tests`. Remaining option: delete the root-level `BattMon.csproj` template app entirely.
3. Delete root-level duplicate files or clarify which are active
4. Document actual slider ranges and current UI structure
5. Add CI/CD configuration recommendation