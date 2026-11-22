# APP_CONTEXT_DRIFT_REPORT.md

## Drift Analysis Report
**Generated**: 2026-11-22  
**Compared Against**: Actual source code in `C:\Users\piole\source\repos\BattMon`  
**Document Reviewed**: `docs/APP_CONTEXT.md` (474 lines)

---

## Summary
**Total Issues Found**: 23  
- **Update Required**: 14  
- **Addition Required**: 9  
- **Removal Required**: 0

---

## Detailed Findings

### 1. Test Count Mismatch
**Location**: §11 (Testing and Verification), §23 (Verification Report), §7 (Workflows)  
**Classification**: **Update Required**  
**Document States**: "17 tests" (appears 4 times: lines 183, 288, 299, 438)  
**Actual Source**: `BatteryReminder.Core.Tests/Services/ReminderStateServiceTests.cs` has **18** `[Fact]` methods (including `EvaluateState_AlertFiresImmediately_AfterResetByACPower_EvenWithinCooldown` added in recent fix)  
**Impact**: Test count is stale by 1

---

### 2. Data Flow Documentation Outdated
**Location**: §5 Architecture Overview → Data Flow (lines 80-89)  
**Classification**: **Update Required**  
**Document States**: 
```
Battery.BatteryInfoChanged (MAUI) 
  → MauiBatteryMonitorService.UpdateState() 
  → StateChanged event 
  → Home.razor.OnBatteryStateChanged() 
  → ReminderStateService.EvaluateState() 
  → EvaluationResult 
  → WindowsNotificationService.ShowBatteryAlert() 
  → ToastNotificationManager (AUMID)
```
**Actual Source** (`MauiBatteryMonitorService.cs`, `Home.razor`):
- `CurrentState` is a **live getter** (no `UpdateState()` method exists)
- 5-second `PeriodicTimer` fallback implemented in `Home.razor` `PollLoopAsync`
- Both event handler AND poll loop refresh display fields via `RefreshDisplayFields()`
- `InvokeAsync(StateHasChanged)` marshaled in both paths

---

### 3. PeriodicTimer Fallback Status
**Location**: §5 (Background Jobs), §15 (Known Limitations), §19 (Roadmap)  
**Classification**: **Update Required** (multiple sections)  
**Document States**: "Documented but not implemented: 60-second `PeriodicTimer` fallback"  
**Actual Source**: **IMPLEMENTED** - 5-second `PeriodicTimer` in `Home.razor` `PollLoopAsync` (line 197: `TimeSpan.FromSeconds(5)`)

---

### 4. BatteryState.LastUpdated Timestamp
**Location**: §6 (BatteryState)  
**Classification**: **Update Required**  
**Document States**: "`LastUpdated`: UTC timestamp"  
**Actual Source** (`MauiBatteryMonitorService.cs` line 30): `LastUpdated = DateTime.Now` (local time)

---

### 5. Data Flow Documentation - Missing Poll Loop
**Location**: §5 Architecture Overview → Data Flow  
**Classification**: **Addition Required**  
**Missing**: The 5-second `PeriodicTimer` fallback in `Home.razor.PollLoopAsync` that:
- Runs every 5 seconds (`TimeSpan.FromSeconds(5)`)
- Reads live `BatteryService.CurrentState` 
- Calls `RefreshDisplayFields(s)` to update `_currentLevel`, `_currentPowerSource`, `_isPluggedIn`, `_lastUpdated`
- Logs power source changes via `ToastLogger.Log($"[Poll] PowerSource -> {s.PowerSource}")`
- Calls `await InvokeAsync(StateHasChanged)` to marshal to UI thread

---

### 6. Database Migrations
**Location**: §8 Data and Persistence → Migrations  
**Classification**: **Update Required**  
**Document States**: "None (code-first, `CreateTableAsync` on init)"  
**Actual Source** (`DatabaseService.cs`): **Idempotent column migration implemented** - `MigrateSchema()` runs `ALTER TABLE AppSettings ADD COLUMN MinimizeToTray/LaunchAtStartup` with `try/catch (SQLiteException when duplicate column)` swallowing duplicate column errors. Runs in constructor after `CreateTableAsync<AppSettings>()`.

---

### 6b. DatabaseService Missing ReminderLog
**Location**: §4 Repository Structure, §8 Data and Persistence  
**Classification**: **Update Required**  
**Document States**: Repository structure shows `ReminderLog` in Core Models (line 37), §8 shows "ReminderLog table removed" but table still exists in code  
**Actual Source**: `DatabaseService.cs` no longer creates `ReminderLog` table (only `CreateTableAsync<AppSettings>`), but `ReminderLog.cs` still exists in `BatteryReminder.Core/Models/`

---

### 7. AppSettings - Missing Columns in Documentation
**Location**: §6 Core Domain Concepts → AppSettings  
**Classification**: **Addition Required**  
**Document States**: Lists `ThresholdPercentage`, `CooldownMinutes`, boolean flags only  
**Actual Source** (`AppSettings.cs`): Also has `MinimizeToTray` (default true) and `LaunchAtStartup` (default false) - added in recent fix

---

### 8. Test Count References (Multiple Locations)
**Locations**: Multiple  
**Classification**: **Update Required**  
- §7 line 183: "17 tests" → should be 18
- §11 line 288: "17 tests" → should be 18  
- §11 line 299: "17 tests, ~30ms" → should be 18
- §14 line 332: "17 state machine tests" → should be 18
- §23 line 438: "17 Core unit tests pass" → should be 18

---

### 9. PeriodicTimer Roadmap Entry
**Location**: §19 Known Future Roadmap  
**Classification**: **Removal Required**  
**Document States**: "PeriodicTimer Fallback - 60-second PeriodicTimer to catch battery changes missed during sleep/hibernation - High Priority"  
**Actual**: **IMPLEMENTED** (5-second poll in `Home.razor.PollLoopAsync`)

---

### 10. Known Limitations - PeriodicTimer Row
**Location**: §15 Known Limitations  
**Classification**: **Update Required**  
**Document States**: "PeriodicTimer fallback not implemented"  
**Actual**: **IMPLEMENTED** (5-second poll in `Home.razor.PollLoopAsync`)

---

### 11. New Services Not Documented
**Location**: §14 Important Files, §4 Repository Structure  
**Classification**: **Addition Required**  
**Missing Services** (exist in source, not in docs):
- `ISettingsCache` / `SettingsCache` (`BatteryReminder.App/Services/`) - singleton cache for settings
- `IToastLogger` / `ToastLogger` (`BatteryReminder.App/Services/`) - diagnostic logger
- `WindowsTrayService` (`BatteryReminder.App/Platforms/Windows/Services/`) - tray initialization
- `WindowsWindowService` - already listed but implementation differs
- `WindowsStartupService` - already listed
- `FakeBatteryMonitorService` - exists but not documented
- `WindowsTrayService` - exists but not documented
- `BatteryUiHelper` (`BatteryReminder.App/Helpers/`) - static helper for battery UI

---

### 12. SettingsCache Service
**Location**: §14 Important Files  
**Classification**: **Addition Required**  
**Missing**: `ISettingsCache` / `SettingsCache` registered as singleton in `MauiProgram.cs` (line 46), used by `Home.razor` and `App.xaml.cs` for cross-component settings access

---

### 13. ToastLogger Service
**Location**: §14 Important Files  
**Classification**: **Addition Required**  
**Missing**: `IToastLogger` / `ToastLogger` - static diagnostic logger writing to `toast_log.txt` in AppDataDirectory, used throughout for diagnostics

---

### 14. BatteryUiHelper
**Location**: §14 Important Files  
**Classification**: **Addition Required**  
**Missing**: `BatteryReminder.App/Helpers/BatteryUiHelper.cs` - static helper with `GetFillClass(int level, int threshold)` returning "bad"/"warn"/"" for battery track coloring

---

### 14. BatteryState.LastUpdated Default Value
**Location**: §6 BatteryState  
**Classification**: **Update Required**  
**Document States**: "LastUpdated: UTC timestamp"  
**Actual Model** (`BatteryState.cs` line 7): `LastUpdated = DateTime.UtcNow` (default), but **live getter** in `MauiBatteryMonitorService` sets `DateTime.Now` (local). Doc should clarify both exist.

---

### 15. MauiBatteryMonitorService - No UpdateState Method
**Location**: §5 Data Flow, §14 Important Files  
**Classification**: **Update Required**  
**Document References**: `MauiBatteryMonitorService.UpdateState()` in Data Flow diagram  
**Actual**: **No such method exists** - `CurrentState` is a live getter reading `Battery.Default` directly

---

### 16. BatteryState.PowerSource Values
**Location**: §6 BatteryState  
**Classification**: **Update Required**  
**Document States**: `"Battery", "AC", or "Unknown"`  
**Actual Source** (`MauiBatteryMonitorService.cs`): Returns `"AC"` for both `BatteryPowerSource.AC` and `BatteryPowerSource.Usb`, `"Battery"` for everything else (including `Unknown`, `Unsupported`)

---

### 17. Home.razor - Floating Toast Notification
**Location**: §14 Important Files, §7 Workflows  
**Classification**: **Addition Required**  
**Missing**: Floating toast notification system implemented in `Home.razor`:
- `_showSuccessMessage` field
- Floating toast markup at top of component with slide-down animation
- `DismissSuccessMessage()` method
- Auto-dismiss after 3 seconds via `Task.Delay(3000)`

---

### 17. Home.razor - Per-Toggle Change Logging
**Location**: §7 Workflows  
**Classification**: **Addition Required**  
**New Handlers** (lines 330-340):
- `OnMinimizeToTrayChanged(ChangeEventArgs e)` - logs `[UI] MinimizeToTray -> {value}`
- `OnLaunchAtStartupChanged(ChangeEventArgs e)` - logs `[UI] LaunchAtStartup -> {value}`
- Both use explicit `@onchange` handlers instead of `@bind`

---

### 17. Home.razor - Persistence Readback
**Location**: Missing from documentation  
**Classification**: **Addition Required**  
**New Feature**: After save, `_lastSavedReadback = await DatabaseService.GetSettingsAsync()` and UI shows: "Saved readback → MinTray: @_lastSavedReadback?.MinimizeToTray, Launch: @_lastSavedReadback?.LaunchAtStartup"

---

### 18. Home.razor - Launch-at-Startup Wiring
**Location**: Missing from workflow documentation  
**Classification**: **Addition Required**  
**New Feature**: 
- `OnInitializedAsync`: calls `StartupService.SetLaunchAtStartupAsync(_settings.LaunchAtStartup)` on load
- `HandleSave()`: calls `await StartupService.SetLaunchAtStartupAsync(_settings.LaunchAtStartup)` after save
- Both wrapped in try/catch with `ToastLogger` logging

---

### 19. Home.razor - Event Handler Display Refresh
**Location**: Missing from documentation  
**Classification**: **Addition Required**  
**New Feature**: `OnBatteryStateChanged` now calls `RefreshDisplayFields(s)` before `InvokeAsync(StateHasChanged)` to update display fields from event

---

### 20. Home.razor - Poll Loop Display Refresh
**Location**: Missing from documentation  
**Classification**: **Addition Required**  
**New Feature**: `PollLoopAsync` calls `RefreshDisplayFields(s)` on every 5-second tick to update `_currentLevel`, `_currentPowerSource`, `_isPluggedIn`, `_lastUpdated`

---

### 21. Home.razor - 5-Second Poll Interval
**Location**: Missing from documentation  
**Classification**: **Addition Required**  
**Change**: Poll interval changed from 60s (documented) to 5 seconds (`TimeSpan.FromSeconds(5)`)

---

### 22. Home.razor - Change-Only Diagnostic Logging
**Location**: Missing from documentation  
**Classification**: **Addition Required**  
**New Feature**: `RefreshDisplayFields` only logs power source changes when `_lastPowerSource != s.PowerSource`: `ToastLogger.Log($"[Poll] PowerSource -> {s.PowerSource}")`

---

### 23. App.xaml.cs - Minimize-to-Tray Close Interception
**Location**: §14 Important Files  
**Classification**: **Addition Required**  
**New Feature** in `Platforms/Windows/App.xaml.cs`:
- `_isReallyExiting` flag (line 25)
- `SubscribeToWindowClosing()` called in `OnLaunched` (line 85)
- `OnWindowClosing` handler (lines 109-127) cancels close and hides window when `MinimizeToTray == true` and `_isReallyExiting == false`
- Tray "Exit" handler sets `_isReallyExiting = true` before `Environment.Exit(0)`
- Existing mutex/AUMID/TaskbarIcon/shortcut code untouched

---

## Summary Table

| Category | Count |
|----------|-------|
| **Update Required** | 14 |
| **Addition Required** | 9 |
| **Removal Required** | 0 |

---

## Priority Recommendations

### High Priority (Blocks AI Accuracy)
1. Fix test count (18 not 17) - appears 4+ times
2. Fix Data Flow diagram - remove `UpdateState()`, add poll loop
3. Fix PeriodicTimer status (implemented, not documented)
4. Fix BatteryState.LastUpdated (local not UTC)
5. Document idempotent column migration in DatabaseService

### Medium Priority
6. Add missing services to Important Files (ISettingsCache, ToastLogger, BatteryUiHelper, etc.)
6. Document new Home.razor features (floating toast, readback, per-toggle logging, 5s poll)
7. Document App.xaml.cs minimize-to-tray close interception
7. Update BatteryState.LastUpdated to note local time in live getter
7. Fix BatteryState.PowerSource value documentation

### Low Priority
8. Remove PeriodicTimer Fallback from roadmap (implemented)
8. Update test count references (4 occurrences)
8. Add missing services to Important Files table
8. Document AppSettings new columns (MinimizeToTray, LaunchAtStartup)