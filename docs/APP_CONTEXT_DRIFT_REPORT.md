# APP_CONTEXT_DRIFT_REPORT.md

## Drift Analysis Report
**Generated**: 2026-11-23
**Document Reviewed**: `docs/APP_CONTEXT.md` (471 lines)
**Compared Against**: Current source at `C:\Users\piole\source\repos\BattMon` (branch `master`)
**Method**: Read every source file referenced by the document; ran `dotnet test` (Core) and `dotnet build` (App/Windows target). `APP_CONTEXT.md` was **not** modified during the audit pass.

**Remediation pass (2026-11-23, commit `b9a7d84`)**: after this report, `APP_CONTEXT.md` was edited and `BattMon.slnx` rewritten. I-1 is **fixed**; I-3 and I-8 are **documented but the underlying code is unchanged**. See the **Status** line on each of those entries and §11 below.

---

## Status legend

| Status | Meaning |
|---|---|
| **FIXED** | Root cause changed in code/config; the document now matches reality. |
| **DOCUMENTED** | `APP_CONTEXT.md` corrected, but the defect in the source code still exists. Nothing behavioral changed. |
| **OPEN** | Neither the document nor the code was touched. |

---

## Summary

**Total Issues Found**: 31
- **Incorrect Statements**: 9
- **Outdated Sections**: 6
- **Missing Features (undocumented)**: 12
- **Missing Environment Variables**: 1 (documented claim is accurate; no config overrides exist)
- **Missing API Endpoints**: 0 (verified: no HTTP layer)
- **Missing Database Tables**: 1
- **Missing Third-Party Integrations**: 2

Highest-impact items: `BattMon.slnx` builds the **wrong project** (§4/§23 mislabel it as "missing"), three service interfaces live in the App assembly under the Core namespace, and `WindowsTrayService` / tray exit path are non-functional placeholders that the document describes as working.

**Line-number caveat**: all `§n (NNN)` references below point into `APP_CONTEXT.md` **as it stood at audit time (471 lines)**. The remediation commit grew that file to **483 lines**, so references past §4 have shifted by up to 12 lines. Text quotations remain accurate; treat the numbers as approximate and re-derive them before editing.

---

## 1. Incorrect Statements

### I-1. `BattMon.slnx` does not reference a "missing" project — it references the legacy one
**Location**: §4 Repository Structure (59), §23 Unknown (447), Inconsistencies (463), Recommended Updates (468)
**Document States**: "Solution file (references missing BattMon.csproj)"; "Whether `BattMon.csproj` ... exists or is legacy" marked unknown.
**Actual Source**: `BattMon.slnx` contains exactly `<Project Path="BattMon.csproj" />`. `BattMon.csproj` **exists** (root, 76 lines, `RootNamespace=BattMon`, `ApplicationId=com.companyname.battmon`) and has fresh build output in `obj/Debug/net10.0-android` and `obj/Debug/net10.0-windows10.0.19041.0`, so it is actively restored/built, not dead.
**Impact**: Severe. Opening the solution or running `dotnet build` at repo root builds the unused MAUI template app (Counter/Weather/NavMenu pages), not `BatteryReminder.App`. None of the three real projects are in the solution.
**Status**: **FIXED** (commit `b9a7d84`). `BattMon.slnx` now contains exactly three `<Project Path=...>` entries: `BatteryReminder.App/`, `BatteryReminder.Core.Tests/`, `BatteryReminder.Core/`. Verified with `dotnet sln BattMon.slnx list`, which prints those three and no `BattMon.csproj`. §4's tree line and the duplicate-files note, §23's Unknown/Inconsistencies/Recommended entries, and a new §12 `dotnet sln ... list` row were updated to match.
**Still open**: `BattMon.csproj` and the root-level template tree are still on disk (unreferenced, and still carrying stale `obj/Debug/net10.0-android` + `net10.0-windows` output). A full `dotnet build BattMon.slnx` was deliberately not run — it would also build the App project's Android/iOS/MacCatalyst targets, and the Windows copy step fails while the tray app holds `BatteryReminder.Core.dll` (see §8).

### I-2. Repository tree lists a model that does not exist
**Location**: §4 (37)
**Document States**: `Models/ # AppSettings, BatteryState, ReminderLog`
**Actual Source**: `BatteryReminder.Core/Models/` contains only `AppSettings.cs` and `BatteryState.cs`. `ReminderLog.cs` does not exist anywhere in the repo (grep confirms references only inside `docs/`). §6 (124–126) and §8 (235) contradict §4.
**Also**: `BatteryReminder.Core/Class1.cs` (empty template stub) exists and is not listed.

### I-3. `BatteryState.PowerSource` value set is wrong
**Location**: §6 BatteryState (134)
**Document States**: `PowerSource`: "Battery", "AC", or "Unknown"
**Actual Source**: `MauiBatteryMonitorService.cs:22-27` maps `AC`/`Usb` → `"AC"` and **everything else** (including `Unknown`/`Unsupported`) → `"Battery"`. `"Unknown"` is never produced. `"Unsupported"` appears only in the `FeatureNotSupportedException` branch (`:41`).
**Impact**: Devices without battery hardware report "Battery", so `isOnBattery` passes; the only guard preventing alerts there is `batteryLevel < 0` at `ReminderStateService.cs:17`.
**Status**: **DOCUMENTED** (`b9a7d84`). §6 now lists `"AC"`/`"Battery"` as the only mapped values, calls out that `"Unsupported"` appears solely on the `FeatureNotSupportedException` path (with `ChargeLevel = -1`), and notes `"Unknown"` is just the `BatteryState` initializer default that the MAUI service always overwrites. §5's Business Rule Location also dropped the fictional `MapPowerSource()` method name (grep confirms the identifier exists in no source file).
**Still open**: the mapping itself is unchanged. `MauiBatteryMonitorService.cs:26` still routes `Unknown`/`Unsupported` into `"Battery"`, so a device with no battery API still looks like it is on battery until the `-1` guard catches it.

### I-4. Interface ownership is wrong (Core/App boundary claim)
**Location**: §4 (38), §14; mirrored in `docs/ARCHITECTURE.md:31`
**Document States**: Core `Services/` = "IReminderStateService, ReminderStateService, IBatteryMonitorService"; ARCHITECTURE claims Core owns `INotificationService`, `IWindowService`, `IStartupService`.
**Actual Source**: Core declares only `IBatteryMonitorService`, `IReminderStateService` (+ `EvaluationResult` enum). `INotificationService.cs`, `IWindowService.cs`, `IStartupService.cs` physically live in `BatteryReminder.App/Services/` yet declare `namespace BatteryReminder.Core.Services;`. `IToastLogger.cs`, `ISettingsCache.cs` use `BatteryReminder.App.Services`.
**Impact**: `using BatteryReminder.Core.Services;` pulls App-assembly contracts; Core cannot be reused standalone against them.

### I-5. Logging convention contradicts the async rule
**Location**: §10 Async Code (267)
**Document States**: "`async Task` for I/O; `await` throughout; **no `.Result`/`.Wait()`**"
**Actual Source**: `DatabaseService.cs` blocks on `.Wait()` three times: `:16` (`CreateTableAsync`), `:26`, `:40` (migration `ALTER TABLE`s).
**Impact**: Sync-over-async inside a singleton constructor on the UI thread — the exact pattern the convention forbids.

### I-6. `ToListAsync` is not used
**Location**: §10 Database Queries (269)
**Document States**: "`sqlite-net-pcl` async (`FirstOrDefaultAsync`, `InsertAsync`, `UpdateAsync`, **`ToListAsync`**)"
**Actual Source**: `DatabaseService.cs` uses `CreateTableAsync`, `Table<AppSettings>().FirstOrDefaultAsync`, `InsertAsync`, `UpdateAsync`, `ExecuteAsync`. No `ToListAsync` call exists in the repo.

### I-7. `DatabaseService` responsibility includes "logs"
**Location**: §14 Important Files (324)
**Document States**: "`DatabaseService.cs` | SQLite async CRUD for settings **+ logs**"
**Actual Source**: Only `AppSettings` is persisted (§8 line 229 "Important Tables: `AppSettings`" is correct). No log table and no log writes; diagnostics go to the flat file `toast_log.txt`.

### I-8. Tray/exit components described as functional are placeholders
**Location**: §7 Tray workflow (213–221), §4/§14 `WindowsTrayService`, §19 roadmap (398)
**Document States**: "`WinUI App` constructor creates `TaskbarIcon` with `DoubleClickCommand`"; `WindowsTrayService` listed as tray integration; roadmap assumes an Exit path exists.
**Actual Source**: `WindowsTrayService.cs:25-29` `Initialize()` body is only a comment — a no-op service that is resolved in `App.xaml.cs:76-77` and does nothing. `TaskbarIcon` is created in `OnLaunched` → `InitializeNativeTrayIcon()` (`App.xaml.cs:171-192`), not the constructor, and sets only `ToolTipText`, `IconSource`, `DoubleClickCommand`. There is **no Exit command anywhere**, and `_isReallyExiting` (`App.xaml.cs:25`) is never assigned — the compiler says so: `warning CS0649: Field 'App._isReallyExiting' is never assigned to, and will always have its default value false`.
**Impact**: With `MinimizeToTray` (default true), `OnWindowClosing` always cancels close and hides (`:109-127`); because nothing sets `_isReallyExiting`, the app cannot be exited from UI or tray — only by killing the process. `MainPage.xaml.cs:33-34` defines `ShowWindowCommand`/`ExitCommand`, but `MainPage.xaml` hosts only a `BlazorWebView` and binds neither, so they are dead code.
**Status**: **DOCUMENTED** (`b9a7d84`) — the doc no longer claims these components work. §7 gained the failure case plus the `ISettingsCache` read path, §15 gained two rows (no exit path; `WindowsTrayService` no-op), §19's tray-menu roadmap now states that Exit must set `_isReallyExiting = true` before `Environment.Exit(0)`, and §23's tray bullet says "no Exit path".
**Still open — this is a product defect, not just doc drift**: re-confirmed after the commit, `grep -n "_isReallyExiting" BatteryReminder.App/Platforms/Windows/App.xaml.cs` returns only `25: private bool _isReallyExiting;` and `116: if (cache?.Current?.MinimizeToTray == true && !_isReallyExiting)` — declared and read, never written. `warning CS0649` remains in the build output. There is still no way to quit the app without killing the process, and the single-instance mutex means a relaunch just kills the new instance.

### I-9. "Static diagnostic logger" wording
**Location**: §22 Glossary (429)
**Document States**: "**Static** diagnostic logger (`BatteryReminder.App.Services.ToastLogger`)"
**Actual Source**: `ToastLogger` is a non-static DI singleton (`MauiProgram.cs:45`); only `_logPath` is `static readonly`. It exposes `LogPath` (`IToastLogger.cs:5`), rendered in the UI at `Home.razor:52`. `ARCHITECTURE.md:93` also lists `ToastLogger` under App services — that part is right.

---

## 2. Outdated Sections

### O-1. §11 Testing — "18 tests" is a total, not 18 state-machine tests
**Document States**: line 183 "18 tests", 288 "Only Core state machine tested (18 tests)", 299 "18 tests, ~30ms", 332 "18 state machine tests", 435 "18 Core unit tests pass".
**Actual Source**: `ReminderStateServiceTests.cs` has **17** `[Fact]` methods (lines 26, 34, 42, 59, 67, 75, 85, 95, 105, 116, 127, 146, 165, 190, 198, 207, 218). The 18th discovered test is `UnitTest1.cs:5 Test1()` — an empty template stub with no assertions.
**Verified**: `dotnet test BatteryReminder.Core.Tests/BatteryReminder.Core.Tests.csproj` → `Passed! - Failed: 0, Passed: 18, Skipped: 0, Total: 18, Duration: 41 ms`. Counts match; the *composition* claim does not.
**Also stale**: §11/ARCHITECTURE `245`/`216` still say "17 Core tests pass" in `ARCHITECTURE.md` (§7 invariants, §6 after-implementation) — the two docs now disagree with each other (17 vs 18).

### O-2. §15 Known Limitations — two rows describe problems that no longer exist, one understates another
**Document States**: 341 "Nullability warnings ... 15+ warnings"; 345 "APP_CONTEXT.md outdated | References deleted files (`Settings.razor`, `NavMenu.razor`), old slider ranges"; 462 "mentions debug panel".
**Actual Source**: `Settings.razor`/`NavMenu.razor` are no longer referenced anywhere in `APP_CONTEXT.md` (grep: hits only at 345 and 460, i.e. the self-referential limitation rows themselves); slider ranges are now documented correctly (118–119 vs `Home.razor:78` `min=5 max=50 step=5`, `:84` `min=1 max=30`). The build emits **30 warnings**, not "15+" distinct: CS8600 ×2, CS8602 ×2, CS8618 ×2, CS8603, CS0649, RZ10012, plus MSB3026/MSB3021 copy retries.
**Action**: replace the self-referential rows with the live warning list and the `_isReallyExiting`/CS0649 finding (I-8).

### O-3. §5 Data Flow — skips the two paths that actually decide alerts
**Document States**: 81–89 single event chain.
**Actual Source**: `Home.razor.cs:91` and `:124` both gate evaluation on `IsMonitoringEnabled && ShowDesktopNotification` **before** calling `EvaluateState`, so a disabled-notification setting never reaches the state machine; §6 rule 1 (153) attributes that condition to Core alone. `MauiBatteryMonitorService.OnBatteryInfoChanged` (`:66-70`) re-reads the live getter rather than using event args. Poll loop (`PollLoopAsync`, `:104-154`) is a second full decision path not in the diagram.

### O-4. §7 "Settings Persistence" workflow — wrong file, broken step numbering, missing steps
**Document States**: 185–200; steps jump "1. User changes sliders → 2. Clicks Save → 6. SaveSettingsAsync → 7. SetLaunchAtStartupAsync"; Relevant Files lists `Home.razor`.
**Actual Source**: logic lives in `Home.razor.cs` (code-behind partial) — `HandleSave()` at `:196-223`: `SaveSettingsAsync` → `SettingsCache.Update(_settings)` (`:204`) → `SetLaunchAtStartupAsync` (`:206`) → sets `_lastSavedReadback` (`:208-212`) from the **in-memory object**, not a DB re-read → `_showSuccessMessage = true`. Slider bindings use `@bind` (`Home.razor:78, 84`); the five toggles use explicit `checked=` + `@onchange` handlers (`:90, 95, 100, 105, 110`) with **no** logging, contrary to the prior drift report's "per-toggle change logging" claim.

### O-5. §13 Environment Configuration — accurate but incomplete about where config really lives
**Document States**: 307–313 "No environment variables are used ... All configuration is in SQLite or Windows Registry."
**Actual Source**: Confirmed correct — the only `Environment.*` call in the codebase is `Environment.GetFolderPath(Environment.SpecialFolder.StartMenu)` at `Platforms/Windows/App.xaml.cs:198`. Nothing reads `DEBUG`/`BATTMON_*`/`MAUI_*`, and there is no `IConfiguration`, `appsettings.json`, `.env`, `global.json`, `.editorconfig`, or `Directory.Build.props` (glob over repo root: none).
**Missing from doc**: the actual configuration surfaces — registry value name `BatteryReminder` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (`WindowsStartupService.cs:13, 22, 41, 47`), the mutex name `Global\BattMon_SingleInstance` (`App.xaml.cs:39`), the AUMID constant `BatteryReminder.App` (three places), and the fixed 860×640 window size (`:140-141`). These are hardcoded, not overridable.

### O-6. §4 Repository Structure tree — omits ~15 real files and mislabels the two duplicate sets
**Document States**: 34–62 tree; note at 62 claims root duplicates exist but "BatteryReminder.App/ versions are the active ones".
**Actual Source**: Tree omits `BatteryReminder.App/Helpers/`, `Components/Pages/Home.razor.cs`, `Components/Pages/NotFound.razor`, `Components/App.razor`, `Components/Routes.razor`, `Components/_Imports.razor`, `Services/{INotificationService,IWindowService,IStartupService,ISettingsCache,IToastLogger,SettingsCache,ToastLogger,FakeBatteryMonitorService}.cs`, `Resources/`, `Platforms/Windows/{app.manifest,Package.appxmanifest,App.xaml}`, `Properties/launchSettings.json`, `Core/Class1.cs`, `Tests/UnitTest1.cs`, `docs/ARCHITECTURE.md`, `docs/AIAssistedDevelopmentWorkflow.md`.
**Refinement of the note**: root duplicates are not inert — `BattMon.csproj` is a *complete second app* (own `Components/`, `Platforms/`, `wwwroot/lib/bootstrap`, `Resources/`) and is the only project in the solution (I-1), so "which are active" is a build-system question the doc answers backwards.

---

## 3. Missing Features Not Documented

### M-1. `SettingsCache` — the bridge that makes minimize-to-tray work
`ISettingsCache`/`SettingsCache` (`Services/SettingsCache.cs`, 12-line mutable holder with `Current` + `Update`), registered at `MauiProgram.cs:46`, updated at `Home.razor.cs:70` and `:204`, and read by native code at `Platforms/Windows/App.xaml.cs:113-116` to decide whether close→hide. Without it the tray behavior cannot function; absent from §4, §6, §14.

### M-2. `ToastLogger` as a DI service with a UI-exposed log path
`IToastLogger.LogPath` (`IToastLogger.cs:4`) surfaces the absolute `toast_log.txt` path in the dashboard (`Home.razor:52`, CSS `.log-path` ellipsis at `app.css:37-38`). §22 describes only the file, not the service contract or UI exposure.

### M-3. Global crash capture
`MauiProgram.cs:12-23` subscribes `AppDomain.CurrentDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException`, logging via `IToastLogger` and calling `args.SetObserved()`. Not in §5, §7, §10 or §15.

### M-4. 60-second poll loop details beyond the one-line mention
§5 (109) says "implemented". Missing: the loop also **re-evaluates alerts** each tick (`Home.razor.cs:124-131`), breaks on unsupported hardware mid-flight (`:117-121`), cancels via `CancellationTokenSource` (`:52-54`, `Dispose()` at `:233-235`), swallows per-tick failures and logs `[PollTick]` (`:149`), and re-renders only on changed values (`:138-143`).

### M-5. One-shot initialization guard and its consequence
`Home.razor.cs:31-32` `if (_isInitialized) return;` — combined with `Dispose()` deliberately *not* calling `BatteryService.StopMonitoring()` (`:232`), a second `Home` instance never re-attaches the event handler or restarts polling. Undocumented behavior/limitation.

### M-6. Hardware-unsupported UI states
Two distinct paths: startup probe (`Home.razor.cs:43-48` → `_initError` "Battery hardware not supported on this device.") and mid-poll detection (`:117-121`). §15 row 343 claims this is "RESOLVED ... graceful disable" but no §7 workflow or §14 file row describes the user-visible result (`Home.razor:22-27` alert banner).

### M-7. `ShowTestNotification()`
Declared on `INotificationService` (`:6`), implemented at `WindowsNotificationService.cs:53-85` (`ToastScenario.Reminder`, `Audio = null`), registered via DI — and **never called anywhere** (grep: only the declaration and implementation). §6/§7 never mention a test-notification capability, and its wiring gap (no UI button) is undocumented.

### M-8. `ResetState()`
On the interface (`IReminderStateService.cs:16`), implemented (`ReminderStateService.cs:58`), unit-tested (`ReminderStateServiceTests.cs:207`), and never invoked by the app. §6 "Internal State" documents the fields it clears but not the method or that it is app-unreachable.

### M-9. In-UI diagnostics surface: `INotificationService.LastError`
`WindowsNotificationService.cs:10` sets `LastError` on toast failure, shown as "TOAST ERROR: ..." banner (`Home.razor:15-20`, field `Home.razor.cs:21` — only ever set by `HandleSave` catch `:217`). Note: `ShowBatteryAlert` writes `LastError` but `Home` never reads it, so toast failures are **not** displayed despite the banner existing — an undocumented functional gap.

### M-10. UI layer features absent from §7/§14
`BatteryUiHelper.GetFillClass(level, threshold)` (`Helpers/BatteryUiHelper.cs:5-9`) → `bad` at/below threshold, `warn` within +10, else default; used at `Home.razor:46` with `.batt-fill.bad/.warn` (`app.css:13`). Also: `NotFound.razor` route `/not-found`, `App.razor` `Router` + `ErrorBoundary` with stack trace rendering, `FocusOnNavigate`, `index.html` `blazor-error-ui` fallback, `MainLayout.razor` header, `launchSettings.json` "Windows Machine" profile.

### M-11. Save-success toast and readback panel
`_showSuccessMessage` + `.floating-toast` markup (`Home.razor:29-35`), `DismissSuccessMessage()` (`Home.razor.cs:225-228`), and the "Saved readback → MinTray/Launch" line (`Home.razor:119-124`). The prior drift report's §17 claimed auto-dismiss after 3 s — there is **no** `Task.Delay(3000)` in the current code; dismissal is manual only.

### M-12. Startup re-assertion at launch
`MainPage.xaml.cs:40-49` `OnLoaded` loads settings and calls `SetLaunchAtStartupAsync(settings.LaunchAtStartup)` on every launch (self-healing the registry entry). §7 attributes startup wiring to save only; the prior drift report wrongly attributed it to `Home.OnInitializedAsync`.

---

## 4. Missing Environment Variables

### E-1. The "none" claim is correct, but the doc never says what replaces it
**Location**: §13 (307–313)
**Finding**: No environment variable is read anywhere in the solution (grep for `Environment.Get*Variable`, `GetEnvironmentSetting`, `IConfiguration`, `appsettings.json` → no matches in code). §13 is therefore **accurate**.
**Drift**: §13's table is empty with no cross-reference to the real override points an operator would need: DB path (`FileSystem.AppDataDirectory\batteryreminder.db3`, `DatabaseService.cs:14`), log path (`ToastLogger.cs:7`), mutex name (`App.xaml.cs:39`), AUMID (`App.xaml.cs:27`, `WindowsNotificationService.cs:12`), registry value name (`WindowsStartupService.cs:13`), window size (`App.xaml.cs:140-141`), poll interval (`Home.razor.cs:53`), poll-driven threshold re-check. All are compile-time constants; **none is configurable without a rebuild**, which is the practical consequence §13 omits.

---

## 5. Missing API Endpoints

**Finding: none — and the document is correct.** §3 (25) states "Backend/API | N/A (local desktop app) | No API layer"; §9 (250) states "API Authorization | N/A (no API)".
**Evidence**: No `HttpClient` usage, no `[Route]`/`MapGet`/`MapPost`, no listening socket anywhere in `BatteryReminder.App`, `BatteryReminder.Core`, or their config. UI↔services is in-process DI only (`MauiProgram.cs:40-58`), matching §5 "UI-to-Backend Communication".
**One residual**: `Components/_Imports.razor:1-2` still imports `System.Net.Http` and `System.Net.Http.Json` (template leftovers). Harmless, but it invites an AI assistant to assume an HTTP layer exists.

---

## 6. Missing Database Tables

### D-1. `AppSettings` is the only table; doc rows imply more
**Location**: §4 (37 — ReminderLog, see I-2), §14 (324 — "settings + logs", see I-7), §19 roadmap (399 — "Audit Log UI | View `ReminderLog` entries")
**Actual Source**: `DatabaseService.cs:16` executes exactly one `CreateTableAsync<AppSettings>()`; `MigrateSchema()` (`:22-51`) adds only `MinimizeToTray` and `LaunchAtStartup` columns to that same table. No other `CREATE TABLE` / entity with `[Table]` exists.
**Conclusion**: Table inventory matches §8 (229). The drift is (a) §4/§14/§19 text implying a second table, and (b) §8 (231) "Migrations | Idempotent `ALTER TABLE ADD COLUMN`" — correct, but it omits that these migrations **block the constructor with `.Wait()`** and are hardcoded to exactly two columns, so any future setting added to `AppSettings` requires editing `MigrateSchema()` (undocumented maintenance step).

---

## 7. Missing Third-Party Integrations

### T-1. §3 Technology Stack omits the two packages that deliver the app's headline features
**Document States**: §3 (19–30) lists only C#, MAUI Blazor Hybrid, Razor/CSS, SQLite (`sqlite-net-pcl`), xUnit, MSBuild, unpackaged Windows hosting.
**Actual Source** (`BatteryReminder.App/BatteryReminder.App.csproj:56-67`) also references:
| Package | Version | Used for | Documented? |
|---|---|---|---|
| `H.NotifyIcon` | 2.4.1 | `TaskbarIcon` tray icon (`App.xaml.cs:175-186`) | Only in §15/§19, never in the stack table |
| `H.NotifyIcon.Maui` | 2.4.1 | MAUI host integration for the tray package | Not mentioned anywhere |
| `Microsoft.Toolkit.Uwp.Notifications` | 7.1.3 | `ToastContent` / `ToastNotificationManager` (`WindowsNotificationService.cs:2, 24-43`) | Described generically as "Windows Toast Notification system" (§5 103); package never named |

### T-2. Test/tooling packages omitted, and §11's SDK requirement is behind reality
**Document States**: §11 (278) "Test Framework | xUnit 2.5.3"; §11 (286) "Required Environment | .NET 10 SDK".
**Actual Source** (`BatteryReminder.Core.Tests/BatteryReminder.Core.Tests.csproj`): `xunit` 2.5.3, `xunit.runner.visualstudio` 2.5.3, `Microsoft.NET.Test.Sdk` 17.8.0, `coverlet.collector` 6.0.0 (coverage is available but no coverage command is documented in §12). The machine used for this report has **SDK 11.0.100** (`C:\Program Files\dotnet\sdk\11.0.100\...` appears in build output) and builds the net8.0/net10.0 targets successfully.
**Also**: `sqlite-net-pcl` 1.11.285 is referenced by **Core** (`BatteryReminder.Core.csproj:10`) for `[Table]/[PrimaryKey]/[DefaultValue]` attributes — §3 (26) and ARCHITECTURE (61) place it only in App/Core "attributes only", and this Core dependency is the one non-pure-logic package in the supposedly zero-dependency layer.

---

## 8. Verification Performed

| Check | Command | Result |
|---|---|---|
| Core unit tests | `dotnet test BatteryReminder.Core.Tests/BatteryReminder.Core.Tests.csproj` | **Passed! – Failed: 0, Passed: 18, Skipped: 0, Total: 18, Duration: 41 ms** (§11 "~30ms" ≈ accurate; composition see O-1) |
| App Windows build | `dotnet build BatteryReminder.App/BatteryReminder.App.csproj -f net10.0-windows10.0.19041.0` | **30 warnings, 2 errors** — `MSB3027`/`MSB3021`: cannot copy `BatteryReminder.Core.dll` to App `bin\Debug\net10.0-windows10.0.19041.0\win-x64\`, "file is locked by: **BatteryReminder.App (15284)**". Compilation itself succeeded; failure is an **output-copy lock because the app was running**, not a code error. |
| §23 claim "All projects build successfully" | — | **Cannot currently be reproduced** while the app runs. Recommend re-verifying with the app closed; also note this is a repeatable developer-experience trap worth a §15 row. |
| Warning inventory | build output | CS8600 ×2, CS8602 ×2 (`Platforms/Windows/App.xaml.cs:215-216, 243-244` COM `dynamic` shell usage), CS8618 ×2 (`StateChanged` events uninitialized: `MauiBatteryMonitorService.cs:11`, `FakeBatteryMonitorService.cs:10`), CS8603 (`WindowsWindowService.cs:29`), **CS0649 `_isReallyExiting` never assigned** (I-8), `RZ10012` unknown element `<NotFoundContent/>` (`Components/App.razor:22`), MSB3026 ×10 copy retries |
| RZ10012 (new finding, undocumented) | `Components/App.razor:22` | `<NotFoundContent />` is not a component in scope; the `Router` `NotFound` branch renders an unresolved element under `MainLayout`, so the `/not-found` path (`NotFound.razor`) and the `Router.NotFound` slot are not equivalent. Neither doc mentions this warning. |
| No network / no auth / no env vars | greps | Confirmed — §3 (25), §9 (240–253), §13 (307–313) are accurate |

---

## 9. Corrections to the Previous Version of This Report

The prior `APP_CONTEXT_DRIFT_REPORT.md` (generated 2026-11-22) is itself now wrong on these points — carry forward only the items still true:

| Prior claim | Current reality |
|---|---|
| "6b. `ReminderLog.cs` still exists in `Core/Models/`" | File does not exist; §4's tree entry is the error, not the code (I-2) |
| "3/9/10/21: 5-second `PeriodicTimer` (`TimeSpan.FromSeconds(5)`)" | **60 seconds** (`Home.razor.cs:53`); APP_CONTEXT §109 now agrees |
| "5/19/20/22: `RefreshDisplayFields(s)` helper called by both paths; `[Poll] PowerSource ->` logging" | No `RefreshDisplayFields` method and no power-source-change logging exist in `Home.razor.cs`; display fields are assigned inline inside `InvokeAsync` (`:84-100`, `:134-146`) |
| "17 (readback): `_lastSavedReadback = await DatabaseService.GetSettingsAsync()`" | Built from the in-memory settings object (`Home.razor.cs:208-212`); no DB re-read, so it proves nothing about persistence |
| "17 (toast): auto-dismiss after 3 s via `Task.Delay(3000)`" | No timer; dismissal is manual (`DismissSuccessMessage`) |
| "17 (logging): `OnMinimizeToTrayChanged`/`OnLaunchAtStartupChanged` log `[UI] ...`" | Handlers exist (`Home.razor.cs:180-194`) but contain **no** logging |
| "18: `OnInitializedAsync` calls `SetLaunchAtStartupAsync` on load" | It does not; `MainPage.OnLoaded` does (M-12) |
| "23: tray 'Exit' handler sets `_isReallyExiting = true`" | No Exit handler exists and the field is never assigned (I-8) |
| "1/8: doc says 17 tests → should be 18" | APP_CONTEXT.md was synced to 18 (commit 235c278); the remaining error is the "all state machine" composition (O-1) |

---

## 10. Recommended Documentation Updates

*Items 1, 2 and 6 were carried out in `b9a7d84`; the rest are still open. Section 11 has the full status table.*

**Blocks AI accuracy (fix first)**
1. ~~§4/§23 — state plainly: `BattMon.slnx` → `BattMon.csproj` is a **legacy template app that the solution builds**~~ — **done, and fixed at the root**: the solution file itself was repointed at the three real projects rather than only describing the wrong one (I-1).
2. ~~§15 — add the `_isReallyExiting` / no-Exit-path finding~~ — **done**: §7 failure cases, two §15 rows, §19 roadmap, §23 bullet (I-8). Code defect remains.
3. §11/§23/ARCHITECTURE — reconcile 17 vs 18 and note `UnitTest1.Test1()` is an empty stub (O-1).
4. §5 Data Flow — show both decision paths and the `ShowDesktopNotification` gate in App, not Core (O-3).
5. §14 — change `Home.razor` rows to `Home.razor` + `Home.razor.cs`, and drop "+ logs" from `DatabaseService` (O-4, I-7).

**Accuracy**
6. ~~§6 — `PowerSource` values to `"AC"` / `"Battery"` (+ `"Unsupported"` only in the failure DTO)~~ — **done** in §6, plus §5's `MapPowerSource()` reference removed (I-3). Mapping logic unchanged.
7. §4/§6/§19 — remove the `ReminderLog` tree entry (I-2).
8. §10 — either fix the "no `.Wait()`" rule or list `DatabaseService.cs:16, 26, 40` as a known exception (I-5).
9. §10 — drop `ToListAsync` (I-6).
10. §22 — describe `ToastLogger` as a DI singleton exposing `LogPath` (I-9).
11. ARCHITECTURE §1/§2 — record that `INotificationService`, `IWindowService`, `IStartupService` sit in the **App** assembly under the Core namespace (I-4).

**Additions**
12. Add rows to §4/§14 for `SettingsCache`, `ToastLogger`, `BatteryUiHelper`, `FakeBatteryMonitorService`, `MainPage.xaml(.cs)`, `Components/App.razor`, `Routes.razor`, `NotFound.razor`, `_Imports.razor`, `Properties/launchSettings.json` (M-1, M-2, M-10, M-12, O-6).
13. §3 — name `H.NotifyIcon` 2.4.1, `H.NotifyIcon.Maui` 2.4.1, `Microsoft.Toolkit.Uwp.Notifications` 7.1.3, `coverlet.collector` 6.0.0 (T-1, T-2).
14. §5 — document the global exception handlers (M-3) and §15 — the `_isInitialized` one-shot guard and the unread `LastError` banner (M-5, M-9).
15. §12 — add a pre-build step: close the running `BatteryReminder.App` process, otherwise the build fails only at the DLL copy (§8).
16. §19 roadmap — mark "Audit Log UI" as requiring a new table, since `ReminderLog` no longer exists (§6 of this report).

**Open questions (not doc errors)**
- Does the running instance need to be signalled instead of `Process.Kill()` on second launch (`App.xaml.cs:44-49`)? §7 describes this as intended behavior with no user feedback.
- Should `<NotFoundContent />` (`App.razor:22`) become `@body`/`<RouteView>` or a real component to clear RZ10012?

---

## 11. Remediation Status (post-audit, commit `b9a7d84`, 2026-11-23)

The audit pass deliberately left `APP_CONTEXT.md` untouched. A follow-up pass then edited it, so that header claim is now historical.

### Addressed
| Finding | What changed | Residual |
|---|---|---|
| **I-1** (solution targets legacy app) | **FIXED at root cause** — `BattMon.slnx` now references `BatteryReminder.App`, `BatteryReminder.Core`, `BatteryReminder.Core.Tests`; verified by `dotnet sln BattMon.slnx list`. Doc synced: §4 tree + note, §12 new row, §23 unknown/inconsistency/recommendation. | `BattMon.csproj` and the root template tree still on disk, unreferenced. Full solution build not exercised (mobile TFMs + DLL lock). |
| **I-3** (`PowerSource` value set) | **DOCUMENTED** — §6 rewritten; §5's non-existent `MapPowerSource()` removed. | `MauiBatteryMonitorService.cs:26` still maps `Unknown`/`Unsupported` → `"Battery"`. Code behavior unchanged. |
| **I-8** (tray exit / placeholder services) | **DOCUMENTED** — §7 failure cases, two §15 rows, §19 roadmap raised to High, §23 bullet. | **Product defect still live**: `_isReallyExiting` declared (`App.xaml.cs:25`) and read (`:116`) but never assigned; `warning CS0649` still emitted. No way to quit without killing the process. |

### Not addressed — 28 findings remain OPEN
- **Doc-accuracy**: I-2 (`ReminderLog` tree entry, `Class1.cs`), I-4 (interface ownership), I-5 (`.Wait()` vs the async rule), I-6 (`ToListAsync`), I-7 ("settings + logs"), I-9 ("static" ToastLogger), O-1 (17 vs 18 tests + `ARCHITECTURE.md` disagreement), O-2 (self-referential §15 rows, 30 warnings), O-3 (data-flow gates and poll path), O-4 (`Home.razor.cs`, step numbering), O-5 (hardcoded config surfaces), O-6 (tree omissions), E-1, D-1, T-1, T-2.
- **Undocumented features**: M-1 … M-12 all still absent from `APP_CONTEXT.md`.
- **Unchanged code risks** (out of scope for a doc pass, but worth tickets): the missing exit path (I-8), `.Wait()` in `DatabaseService` (I-5), the `"Battery"` mislabel (I-3), `RZ10012` on `<NotFoundContent />`, the unread `LastError` toast banner (M-9), and `BattMon.csproj`'s stale build output.

### Cross-document conflict to resolve next
`docs/ARCHITECTURE.md` still asserts things this audit disproved and now contradicts `APP_CONTEXT.md`: interface ownership (§1/§2, I-4), `ReminderLog` in Core models (§3/§4, I-2), "all 17 must pass" (§6/§7, O-1), `ToastScenario`/AUMID invariants (still correct), and "`MainPage.xaml` MAUI shell, tray icon integration" (§3, actually a `BlazorWebView` host — see M-12 and I-8).
