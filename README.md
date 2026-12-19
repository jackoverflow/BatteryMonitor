# 🪫 BattMon (Battery Reminder)

A smart, lightweight Windows desktop utility built with **.NET MAUI Blazor Hybrid** that monitors your laptop battery and reminds you to plug in—or unplug—to preserve battery health.

![BattMon Screenshot](docs/screenshot.png)

## ✨ Features

- **Real-Time Monitoring:** Live battery percentage and power state tracking.
- **Smart Anti-Spam Alerts:** A cycle-aware state machine ensures you aren't spammed with notifications when the battery hovers near the threshold.
- **🌟 Unplug Reminder (v1.1.0):** A unique feature that alerts you if your battery sits at 100% for too long, helping extend your battery's lifespan.
- **Background Resilience:** A 60-second `PeriodicTimer` fallback catches battery changes missed during sleep or hibernation.
- **Desktop Integration:** Minimize to the system tray, launch at Windows startup, and receive native AUMID toast notifications.
- **Persistent Settings:** User preferences are saved locally via SQLite.

## 🛠️ Tech Stack

| Technology | Purpose |
|------------|---------|
| **.NET 10 / .NET 8** | App (`net10.0`) and Core (`net8.0`) separation |
| **MAUI Blazor Hybrid** | Native windowing + Razor UI |
| **WinUI 3** | Windows-specific tray, AUMID, and window management |
| **SQLite** | Local persistent settings |
| **xUnit** | 23 unit tests for the core state machine |

## 🏗️ Architecture

BattMon follows a strict **Clean Architecture** pattern to separate business logic from platform specifics:

1. **`BatteryReminder.Core` (.NET 8):** A pure C# class library containing the state machine, models, and interfaces. It has zero MAUI dependencies and is fully unit-tested.
2. **`BatteryReminder.App` (.NET 10):** The MAUI Blazor Hybrid project containing the UI (Razor), platform services (Windows toasts, Registry, Battery API), and dependency injection setup.

## 🚀 How to Run

Because this is a multi-target MAUI project, you must specify the Windows target framework to avoid build collisions.

**Prerequisites:** .NET 10 SDK, Windows 10/11.

```bash
# 1. Clone the repo
git clone https://github.com/YOUR_USERNAME/BattMon.git
cd BattMon

# 2. Restore dependencies
dotnet restore

# 3. Run the app (Windows target only)
dotnet run --project BatteryReminder.App/BatteryReminder.App.csproj -f net10.0-windows10.0.19041.0
```

## 🤖 The AI-Assisted Workflow

This project was built using AI coding assistants (GitHub Copilot / Qwen), but with a strict, senior-engineer workflow to prevent "AI hallucination" and maintain code quality:

- **Spec-First:** Every feature starts with a `docs/feature-specification-document-*.md`. No code is written until the logic is locked in.
- **Phased Implementation:** Features are broken into tiny, surgical steps (e.g., "Step 1: Data Layer Only").
- **Adversarial QA:** Before accepting AI-generated code, I force the AI to act as an adversarial QA engineer to find edge cases, race conditions, and logic bugs.
- **Manual Review & Git Hygiene:** Every diff is reviewed manually. Changes are committed in small, atomic chunks with clear conventional commit messages.

If you are an aspiring developer, check out [`docs/APP_CONTEXT.md`](docs/APP_CONTEXT.md). It serves as the single source of truth for the project and is a great example of how to maintain context when working with AI.

## 📂 Project Structure

```text
BattMon/
├── BatteryReminder.Core/          # Business logic, state machine, models
├── BatteryReminder.Core.Tests/    # xUnit tests (23 passing)
├── BatteryReminder.App/           # MAUI Blazor Hybrid UI & platform services
│   ├── Components/Pages/          # Razor UI (Home.razor)
│   ├── Platforms/Windows/         # WinUI-specific code (Tray, AUMID)
│   └── Services/                  # Platform implementations
├── docs/                          # Feature specs and APP_CONTEXT.md
└── README.md
```

## 🗺️ Roadmap

- CI/CD pipeline (GitHub Actions)
- Right-click context menu for the tray icon
- Battery Health Score (wear tracking over time)
- Dark mode support

## 📄 License

This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for details.
