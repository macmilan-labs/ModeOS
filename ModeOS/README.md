# ModeOS

A Windows mode-switching utility built with C# and WPF (`net10.0-windows`), featuring a dark dashboard, custom window chrome, an in-app Mode Editor, six OS action handlers, security guards, resilient atomic JSON config persistence, and an xUnit test project.

## How to run

WPF apps require Windows and the **.NET 10 SDK** (or Visual Studio with **.NET desktop development**).

From the repository root:

```powershell
dotnet build ModeOS.sln
dotnet run --project ModeOS\ModeOS.csproj
dotnet test ModeOS.sln
```

On first launch, ModeOS copies `Configuration/DefaultModes.json` to `%AppData%\ModeOS\modes.json` and opens the dashboard with three starter modes: **Gaming**, **Work**, and **Study**. Click any mode card to activate it asynchronously on a background thread while keeping the UI responsive.

## Supported actions

| Action Type | Parameters | What it does | Guardrails |
| --- | --- | --- | --- |
| `SetPowerPlan` | `planName` (`"High performance"`, `"Balanced"`, `"Power saver"`, GUID, or custom plan alias) | Switches the active Windows power plan using `powercfg.exe` via `ArgumentList` | Rejects quotes/control chars; throws on timeout or non-zero exit code |
| `LaunchApp` | `path` (required), `arguments` (optional) | Launches an executable directly (`UseShellExecute = false`) | Normalizes `fullPath`, verifies file exists, enforces executable extensions |
| `CloseApp` | `processName` (with or without `.exe`, e.g. `"notepad"`) | Calls `CloseMainWindow()`, waits up to 2s, then falls back to `Kill()` | Normalizes name, blocks protected system processes and ModeOS's own PID |
| `SetVolume` | `volume` (`0`–`100`) | Sets Windows master output volume via Core Audio COM interop (`AudioEndpointVolume`) | Requires integer in `[0, 100]` |
| `SetWallpaper` | `path` | Sets desktop wallpaper via Win32 `SystemParametersInfo` | Normalizes `fullPath`, validates image extension, blocks Windows/System32 with separator-safe boundary checks |
| `OpenWebsite` | `url` | Opens a URL in the default browser (`UseShellExecute = true`) | Allows only valid `http://` or `https://` absolute URLs |

Every action returns a structured `ActionExecutionResult` (`ActionType`, `Succeeded`, `ErrorMessage`, `Duration`). `ModeManager` aggregates these into a `ModeExecutionReport`, logs failures to `%AppData%\ModeOS\modeos.log`, continues running remaining actions, and reports accurate success/partial-failure/failure status in the UI. A mode is only marked active if at least one action succeeded (or if it has no actions).

## Mode Editor

Click **+ Create Mode**, or **Edit** on any mode card, to:

- Set the mode's name and icon/emoji.
- Add, edit, remove, and reorder (↑ / ↓) actions in the modal `ActionConfigWindow`.
- Validate fields before saving (empty names/paths, missing files, invalid URLs, out-of-range volume).
- Surface disk/persistence errors inline without closing the editor or corrupting in-memory state.
- **Delete** any mode (including defaults) behind a confirmation dialog. Deleting the active mode safely clears the active-mode state.

## Configuration resilience

`ConfigurationService` (`IConfigurationService`) manages `%AppData%\ModeOS\modes.json`:

- Includes `schemaVersion` (current: `1`; older files without it are upgraded in memory automatically).
- Saves atomically using a temporary file in the same directory followed by `File.Move(..., overwrite: true)`.
- Rethrows save failures after logging so callers never treat failed writes as success.
- Backs up empty or malformed JSON files as `modes.json.corrupted.<timestamp>`, filters `null` entries, and falls back to `DefaultModes.json`.

## Project structure

- `Models/` — data models (`ModeConfig`, `ModeDefinition`, `ModeAction`, `ActionExecutionResult`, `ModeExecutionReport`)
- `Configuration/` — `IConfigurationService`, `ConfigurationService`, and shipped `DefaultModes.json`
- `Services/` — `IAppLogger`, `FileAppLogger`, `Logger`, and thread-safe `ModeManager`
- `Windows/` — OS boundary (`IActionExecutor`, `ActionExecutor`, `IActionHandler`, `AudioEndpointVolume`, and the six handlers)
- `Converters/` — display formatting (`ActionDescriptionHelper`, `ActionsSummaryConverter`, `ActionCountConverter`, `InverseBoolToVisibilityConverter`)
- `ViewModels/` — MVVM state & commands (`MainViewModel`, `ModeEditorViewModel`, `ActionEditorItem`, `RelayCommand`, `CreateModeCardMarker`)
- `Views/` — WPF windows and shared custom chrome (`ChromedWindow`, `TitleBar`, `MainWindow`, `ModeEditorWindow`, `ActionConfigWindow`)
- `Resources/Styles.xaml` — dark theme palette, typography, card/button/input/scrollbar styles

## Adding a new action type

1. Add a handler implementing `IActionHandler` under `Windows/`.
2. Register it in `Windows/ActionExecutor.cs`.
3. Add a display case to `Converters/ActionDescriptionHelper.cs`.
4. Add the type to `ActionEditorItem.AvailableTypes` (plus properties, `FromModeAction`/`ToModeAction`, `Validate`, and `Clone`) and add the matching fields in `Views/ActionConfigWindow.xaml`.
5. Add unit tests under `ModeOS.Tests/`.
