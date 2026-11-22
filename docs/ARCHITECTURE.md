# Architecture Document

## Purpose

This document defines the architectural boundaries, dependency rules, and development guidelines for the BattMon project. It complements `APP_CONTEXT.md` by focusing on structural decisions that govern how code is organized, how layers interact, and how future changes should be made.

---

## 1. Architectural Boundaries

### Layer Separation (Strict)

| Layer | Projects | Responsibility | Allowed Dependencies |
|-------|----------|----------------|---------------------|
| **Core** | `BatteryReminder.Core` | Business logic, state machine, domain models, interfaces | None (zero MAUI dependencies) |
| **App** | `BatteryReminder.App` | MAUI Blazor Hybrid host, platform services, UI components, DI composition | Core, MAUI, Windows platform packages |
| **Platform (Windows)** | `BatteryReminder.App/Platforms/Windows` | WinUI window management, AUMID, tray icon, registry startup | App, WinUI 3, Windows SDK |

### Dependency Direction

```
Core  ←  App  ←  Platform/Windows
```

- Core **must not** reference MAUI, WinUI, or Windows SDK types
- App **must not** contain business logic (state machine, validation rules)
- Platform code **must not** leak into Core or App shared code

### Interface Ownership

- Core **owns** all service interfaces (`IReminderStateService`, `IBatteryMonitorService`, `INotificationService`, `IWindowService`, `IStartupService`, `IDatabaseService`)
- App **implements** platform-specific versions
- Core **never** references concrete implementations

---

## 2. Dependency Rules

### Allowed

| From | To | Example |
|------|-----|---------|
| App | Core | `builder.Services.AddSingleton<IReminderStateService, ReminderStateService>()` |
| App | Platform/Windows | `builder.Services.AddSingleton<IWindowService, WindowsWindowService>()` |
| Platform/Windows | Core | `WindowsWindowService : IWindowService` |
| Platform/Windows | Windows SDK | `AppWindow.Resize()`, `Registry.CurrentUser` |

### Forbidden

| From | To | Reason |
|------|-----|--------|
| Core | App | Creates circular dependency; Core must remain portable |
| Core | Platform/Windows | Core must have zero MAUI/WinUI/Windows dependencies |
| App | Concrete Core services (in DI registration only) | App should depend on interfaces, but DI registration in `MauiProgram.cs` is the composition root |
| Platform/Windows | App concrete types | Platform code should only depend on Core interfaces |

### NuGet Package Boundaries

| Package | Allowed In |
|---------|------------|
| `sqlite-net-pcl` | Core (attributes only), App (implementation) |
| `Microsoft.Maui.*` | App, Platform/Windows only |
| `Microsoft.Toolkit.Uwp.Notifications` | App, Platform/Windows only |
| `H.NotifyIcon` / `H.NotifyIcon.Maui` | App, Platform/Windows only |
| `Microsoft.UI.Xaml` / `Windows.Graphics` | Platform/Windows only |
| `xUnit` | Core.Tests only |

---

## 3. Responsibility Rules

### Core Layer (`BatteryReminder.Core`)

| Component | Responsibility | File |
|-----------|----------------|------|
| `ReminderStateService` | Anti-spam alert logic, cycle management, cooldown enforcement | `Services/ReminderStateService.cs` |
| `AppSettings` | User preferences with SQLite attributes | `Models/AppSettings.cs` |
| `ReminderLog` | Audit trail entity | `Models/ReminderLog.cs` |
| `BatteryState` | Runtime battery telemetry DTO | `Models/BatteryState.cs` |
| Interfaces | Contracts for all platform services | `Services/*.cs` |

**Must not contain**: MAUI types, WinUI types, Windows SDK calls, UI components, platform-specific logic

### App Layer (`BatteryReminder.App`)

| Component | Responsibility | File |
|-----------|----------------|------|
| `MauiProgram.cs` | DI composition root | `MauiProgram.cs` |
| `MainPage.xaml` / `MainPage.xaml.cs` | MAUI shell, tray icon integration | `MainPage.xaml(.cs)` |
| `App.xaml.cs` | Window title, MAUI app lifecycle | `App.xaml.cs` |
| `MauiBatteryMonitorService` | MAUI Battery API → `StateChanged` event | `Services/MauiBatteryMonitorService.cs` |
| `WindowsNotificationService` | Windows Toast via explicit AUMID | `Services/WindowsNotificationService.cs` |
| `ToastLogger` | Static file logging for diagnostics | `Services/ToastLogger.cs` |
| `Home.razor` | Single-page dashboard + settings | `Components/Pages/Home.razor` |
| `MainLayout.razor` | Header + two-column grid | `Components/Layout/MainLayout.razor` |

### Platform/Windows Layer

| Component | Responsibility | File |
|-----------|----------------|------|
| `App.xaml.cs` (WinUI) | Single-instance mutex, AUMID, tray icon init, window sizing | `Platforms/Windows/App.xaml.cs` |
| `WindowsWindowService` | `AppWindow.Hide()/Show()` | `Services/WindowsWindowService.cs` |
| `WindowsStartupService` | Registry `HKCU\...\Run` | `Services/WindowsStartupService.cs` |
| `WindowsTrayService` | Tray initialization (placeholder) | `Services/WindowsTrayService.cs` |

---

## 4. File Placement Rules

### Core (`BatteryReminder.Core/`)

```
Models/          → Domain entities only (AppSettings, BatteryState, ReminderLog)
Services/        → Interfaces + pure logic implementations (ReminderStateService)
```

### Core.Tests (`BatteryReminder.Core.Tests/`)

```
Services/        → Unit tests for Core logic only (ReminderStateServiceTests.cs)
```

### App (`BatteryReminder.App/`)

```
Data/                    → IDatabaseService, DatabaseService
Services/                → Platform implementations (MauiBatteryMonitorService, WindowsNotificationService, ToastLogger)
Components/
  Layout/                → MainLayout.razor (shared layout)
  Pages/                 → Home.razor (single page)
  App.razor              → Router + ErrorBoundary
wwwroot/
  app.css                → Global styles (design tokens)
  index.html             → Blazor WebView host
MauiProgram.cs           → DI composition
App.xaml.cs              → MAUI app lifecycle
MainPage.xaml(.cs)       → MAUI shell + tray integration
```

### Platform/Windows

```
App.xaml.cs              → WinUI app lifecycle, mutex, AUMID, tray, window sizing
Services/
  WindowsWindowService.cs
  WindowsStartupService.cs
  WindowsTrayService.cs
```

### Forbidden Placements

- ❌ Business logic in `Components/` or `wwwroot/`
- ❌ MAUI/WinUI types in `Core/`
- ❌ Windows SDK calls in `Core/` or `App/Services/` (except Platform/Windows)
- ❌ UI components in `Core/`
- ❌ Tests in `App/` or `Platform/Windows/`

---

## 5. Extension Guidelines

### Adding a New Setting

1. Add property to `Core/Models/AppSettings.cs` with `[DefaultValue]`
2. Update `App/Data/DatabaseService.cs` if migration needed (code-first, no migrations)
3. Add UI control in `Home.razor` (slider-row or row with switch)
4. Update `HandleSave()` if special handling needed (e.g., `StartupService` for LaunchAtStartup)
5. Add test case in `Core.Tests/Services/ReminderStateServiceTests.cs` if it affects state machine

### Adding a New Platform Service

1. Define interface in `Core/Services/I<Name>Service.cs`
2. Implement in `App/Services/<Name>Service.cs` (cross-platform) or `Platform/Windows/Services/Windows<Name>Service.cs` (Windows-only)
3. Register in `MauiProgram.cs` with appropriate lifetime (singleton/transient)
4. Inject via `@inject I<Name>Service` in components

### Adding a New UI Page

1. Create `Components/Pages/<Name>.razor` with `@page "/route"`
2. Add nav link in `MainLayout.razor` if needed (currently no nav, single page)
3. Use existing CSS classes from `app.css` (no new frameworks)

### Modifying State Machine Logic

1. Update `Core/Services/ReminderStateService.cs`
2. Add/update tests in `Core.Tests/Services/ReminderStateServiceTests.cs`
3. Run `dotnet test` — all 17 tests must pass
4. Verify `Home.razor` handles new `EvaluationResult` values if added

---

## 6. AI Development Guidelines

### Before Making Changes

1. **Read `APP_CONTEXT.md` first** — it is the authoritative reference
2. **Inspect relevant files** — confirm names, types, patterns from source
3. **Identify the layer** — Core, App, or Platform/Windows?
4. **Check dependencies** — does the change respect layer boundaries?
5. **List assumptions** — document what you're assuming before implementing

### During Implementation

| Do | Don't |
|----|-------|
| Make the smallest safe change | Refactor unrelated code |
| Reuse existing patterns (CSS classes, DI registration style, logging format) | Invent new patterns or frameworks |
| Add/update tests for logic changes | Skip tests for "simple" changes |
| Run `dotnet test` after Core changes | Assume tests pass without running |
| Run `dotnet build` for Windows target | Build only for "Any CPU" |
| Use existing CSS classes / design tokens | Add new CSS frameworks or inline styles |
| Log exceptions via `ToastLogger.Log("[Tag] " + ex)` | Swallow exceptions silently |

### After Implementation

1. Run `dotnet test BatteryReminder.Core.Tests/BatteryReminder.Core.Tests.csproj` — all 17 must pass
2. Run `dotnet build BatteryReminder.App/BatteryReminder.App.csproj -f net10.0-windows10.0.19041.0`
3. Run `dotnet run --project BatteryReminder.App/BatteryReminder.App.csproj -f net10.0-windows10.0.19041.0`
4. Verify manually: window opens, settings save, tray icon appears, toast fires
4. Report: files changed, tests run, any warnings, remaining risks

### When Uncertain

- **Stop and ask** — do not guess route names, property names, enum values, or CSS classes
- **Check `APP_CONTEXT.md`** — it documents verified facts
- **Read the nearest similar file** — follow its patterns exactly
- **Do not assume** a documented feature is implemented — verify in source

---

## 7. Key Invariants (Never Change Without Explicit Approval)

| Invariant | Evidence |
|-----------|----------|
| Core has zero MAUI dependencies | `BatteryReminder.Core.csproj` has no MAUI package references |
| State machine lives in Core | `ReminderStateService.cs` in `Core/Services/` |
| DI composition in `MauiProgram.cs` | All `AddSingleton`/`AddTransient` calls there |
| Single-page dashboard at `/` | `Home.razor` has `@page "/"`; `Routes.razor` has no `@page` |
| Window title "Battery Reminder" | Set in `App.xaml.cs` and WinUI `App.xaml.cs` |
| Window size 860×640 centered | `ConfigureNativeWindow()` in WinUI `App.xaml.cs` |
| Toast uses `ToastScenario.Reminder` | `WindowsNotificationService.cs` |
| AUMID = "BatteryReminder.App" | Constant in `WindowsNotificationService.cs` and WinUI `App.xaml.cs` |
| Settings persist to SQLite | `DatabaseService.cs` in `App/Data/` |
| Startup toggle writes Registry | `WindowsStartupService.cs` |
| 17 Core tests pass | `dotnet test` output |

---

## 8. Change Workflow Summary

1. Understand the request
2. Read `APP_CONTEXT.md` and this `ARCHITECTURE.md`
3. Inspect relevant source files
4. Identify layer and existing patterns
5. List assumptions and ambiguities
6. Propose minimal implementation plan
7. Wait for approval before broad changes
8. Implement smallest complete change
9. Add/update tests if logic changed
10. Run `dotnet test` and `dotnet build`
11. Inspect diff, report results
12. Update `APP_CONTEXT.md` if architecture/docs affected

---

*This document must be kept in sync with `APP_CONTEXT.md`. When architectural decisions change, update both.*