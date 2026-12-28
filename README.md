# ModeOS

A customizable Windows mode-switching utility built with C# and WPF (`.NET 10`) for applying saved system configurations and workflows in one click.

## What works right now

- **One-click async mode switching** from a dark dashboard with an active-mode banner, mode cards, accurate partial/total failure reporting, and protection against overlapping activations (ships with `Gaming`, `Work`, and `Study` defaults).
- **In-app Mode Editor** to create, edit, and delete modes (with confirmation), set names/icons, and add, edit, remove, or reorder actions via a modal configuration dialog.
- **Six working action types:**
  - `SetPowerPlan` — switches Windows power plans via `powercfg.exe` (`planName`; supports built-in names, GUIDs, or custom plan names via `ArgumentList`).
  - `LaunchApp` — starts an executable directly (`UseShellExecute = false`) with optional arguments (`path`, `arguments`).
  - `CloseApp` — gracefully closes a running process (`CloseMainWindow` + wait + fallback `Kill`), blocking protected system processes and ModeOS itself (`processName`, with or without `.exe`).
  - `SetVolume` — sets Windows master output volume from `0` to `100` (`volume`) via Core Audio COM interop.
  - `SetWallpaper` — sets the desktop wallpaper (`path`) via Win32 `SystemParametersInfo`, with strict extension and directory-boundary validation.
  - `OpenWebsite` — opens a validated `http://` or `https://` URL (`url`) in the default browser.
- **Built-in safety & config resilience:**
  - Schema-versioned config (`schemaVersion: 1`) with atomic temp-file-and-replace saves and surfaced save errors.
  - Backs up corrupted `modes.json` files and falls back to `DefaultModes.json` (or an empty config) instead of crashing.
  - Structured per-action results (`ActionExecutionResult` / `ModeExecutionReport`) logged to `%AppData%\ModeOS\modeos.log`.
- **Custom dark window chrome** shared across all windows (`ChromedWindow` + `TitleBar`).
- **Testable architecture & CI:** `IConfigurationService`, `IActionExecutor`, and `IAppLogger` interfaces, parallel-safe xUnit tests using `Moq` and isolated temp directories/loggers, and a GitHub Actions Windows build/test workflow.

## Not built yet

- Automatic triggers / schedules (modes are activated manually).
- Entry/exit mode actions and state snapshot/restoration.
- Notification control / Focus Assist toggling and system monitoring widgets.
- Persistent active-mode restoration across app restarts.
- Settings screen, system tray host, global hotkeys, and AI-assisted configuration.

## Quick start

ModeOS targets `net10.0-windows` (WPF), so build and run on Windows with the **.NET 10 SDK**:

```powershell
# Restore & build the whole solution
dotnet build ModeOS.sln

# Run the app
dotnet run --project ModeOS\ModeOS.csproj

# Run the tests
dotnet test ModeOS.sln
```

Your modes configuration is stored at `%AppData%\ModeOS\modes.json`, and runtime logs are written to `%AppData%\ModeOS\modeos.log`.

## Repository layout

- [`ModeOS.sln`](ModeOS.sln) — Visual Studio / `dotnet` solution file.
- [`ModeOS/`](ModeOS/) — WPF application (detailed notes in [`ModeOS/README.md`](ModeOS/README.md)).
- [`ModeOS.Tests/`](ModeOS.Tests/) — xUnit unit tests (isolated config & logger, no `%AppData%` pollution).
- [`.github/workflows/ci.yml`](.github/workflows/ci.yml) — Windows CI build and test workflow.

## License

MIT — see [`LICENSE`](LICENSE).
