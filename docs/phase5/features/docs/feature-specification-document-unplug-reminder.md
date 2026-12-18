# Feature Specification: Unplug Reminder (Battery Health Preservation)

## 1. Document Purpose
This document defines the requirements, business logic, and architectural boundaries for the "Unplug Reminder" feature. It serves as the single source of truth for Phase 5 development. No code should be written until this document is approved.

## 2. Business Objective
Most battery monitors only alert users when the battery is *low*. However, keeping a lithium-ion battery at 100% charge for extended periods accelerates chemical degradation. This feature differentiates BattMon by alerting users to **unplug** their charger after a configurable duration at high capacity, promoting battery health.

## 3. User Stories
- As a laptop user, I want to be notified if my laptop has been plugged in and fully charged for too long, so that I can unplug it to preserve battery health.
- As a user, I want to configure the "Unplug Threshold" (e.g., 90%) and "Duration" (e.g., 120 minutes) so I can customize the alerts to my usage habits.
- As a user, I want to be able to disable this feature entirely if I leave my laptop plugged in 24/7 (e.g., used as a desktop replacement).

## 4. Business Rules & Logic
1. **Trigger Condition:** The alert fires ONLY when:
   - `Monitoring Enabled` is true.
   - `Unplug Reminder Enabled` is true.
   - `PowerSource` is "AC" (Plugged in).
   - `ChargeLevel` >= `UnplugThreshold` (Default: 90%).
   - The continuous duration of the above state exceeds `UnplugDuration` (Default: 120 minutes).
2. **Reset Condition:** The timer resets to 0 if:
   - The charger is unplugged (`PowerSource` changes to Battery).
   - The battery level drops below the `UnplugThreshold`.
   - The user dismisses the notification (optional, but recommended).
3. **Anti-Spam / Cooldown:** 
   - The existing `CooldownMinutes` setting applies to this alert as well. If an unplug alert fires, no second unplug alert can fire until the cooldown elapses, even if conditions remain met.
4. **Independence:** This feature operates independently of the "Low Battery" alert. Both can be active simultaneously, but they track separate state cycles.

## 5. UI/UX Changes
### 5.1 Settings Card (Home.razor)
- Add a new toggle: **Unplug Reminder** (Default: ON).
- Add a new slider/number input: **Unplug Threshold %** (Range: 80-100, Default: 90).
- Add a new slider/number input: **Unplug Duration (min)** (Range: 30-360, Default: 120).
- *Constraint:* These new controls must follow the existing visual design (Fluent-inspired CSS) and use the same `@bind` patterns as existing settings.

### 5.2 Battery Status Card (Home.razor)
- When the "Unplug Timer" is actively counting down (i.e., plugged in above threshold), display a subtle visual indicator (e.g., a small clock icon or text: "Unplug in: 45 min").
- When the alert fires, show a distinct UI banner (e.g., yellow/amber background): "⚡ Battery full for 2 hours. Unplug to preserve health."

## 6. Data & Schema Changes
### 6.1 AppSettings (Core)
Add the following properties to `BatteryReminder.Core/Models/AppSettings.cs`:
- `bool UnplugReminderEnabled` (Default: true)
- `int UnplugThresholdPercentage` (Default: 90)
- `int UnplugDurationMinutes` (Default: 120)

### 6.2 Database Migration (App)
- Update `DatabaseService.cs` to include the idempotent `ALTER TABLE` statements for these three new columns, following the exact pattern used for `MinimizeToTray` and `LaunchAtStartup`.

## 7. Architectural Impact
- **Core (`ReminderStateService`):** 
  - The state machine currently tracks `_hasAlertedInCurrentCycle` for discharge. 
  - It must be extended to track a `DateTime? _pluggedInSince` or a `TimeSpan _timeAboveThreshold` to evaluate the unplug duration.
  - Add a new `EvaluationResult` value: `UnplugAlertRequired`.
- **App (`MauiBatteryMonitorService`):** No changes required; it already provides live `CurrentState`.
- **App (`Home.razor`):** 
  - Update the `PollLoopAsync` and `OnBatteryStateChanged` to pass the new settings to the state machine.
  - Handle the new `UnplugAlertRequired` result by calling a new method on `WindowsNotificationService` (e.g., `ShowUnplugAlert()`).

## 8. Testing Requirements
- Add a minimum of 5 new xUnit tests to `ReminderStateServiceTests.cs`:
  1. Verify no alert fires if duration is not met.
  2. Verify alert fires exactly when duration is met.
  3. Verify timer resets when unplugged.
  4. Verify timer resets when level drops below threshold.
  5. Verify cooldown prevents spamming.

## 9. Out of Scope
- Actual battery health scoring/capacity tracking (deferred to a future phase).
- Floating dock UI (descoped from v1.0).
- Changing the existing "Low Battery" alert logic.

## 10. Acceptance Criteria
- [ ] App builds with 0 errors.
- [ ] All 18 existing tests pass.
- [ ] 5 new tests for unplug logic pass.
- [ ] User can configure threshold and duration via UI, and settings persist after restart.
- [ ] Toast notification appears when conditions are met.
- [ ] UI banner appears in-app when conditions are met.