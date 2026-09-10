# ModeOS - V0.3

A minimal, expandable foundation for a Windows "mode switching" utility,
with an in-app Mode Editor and a redesigned dark UI.

## How to run this

WPF apps only build/run on Windows, so:

1. Install **Visual Studio 2022** (Community edition is fine) with the
   **.NET desktop development** workload, OR just the **.NET 8 SDK** if you
   prefer the command line.
2. Open `ModeOS.csproj` in Visual Studio (double-click it), or from a terminal
   in this folder run:
   ```
   dotnet build
   dotnet run
   ```
3. You should see a dark window with three mode cards: Gaming, Work, Study.
4. Click a card. It will:
   - Switch the active Windows power plan
   - Launch/close whatever apps are configured for that mode
   - Update the "active mode" label at the top

## Where things live

- `Models/` - plain data shapes for modes and actions
- `Configuration/` - reads/writes `modes.json`, ships a default config
- `Services/ModeManager.cs` - the mode engine: activates a mode by running its actions
- `Services/Logger.cs` - simple file logger
- `Windows/` - the ONLY folder that talks to the OS (process launch/kill, power plans)
- `ViewModels/` - binds the UI to the engine
- `Views/` - WPF XAML, no system logic

## Editing your modes (V0.2: in the app)

Click **+ Create Mode**, or **Edit** on any existing mode card. You can:
- Set the mode's name and icon/emoji
- Add/remove actions
- Reorder actions with the ↑ / ↓ buttons
- Pick a power plan, browse for an app to launch (native file picker), or
  type a process name to close
- **Delete** a mode (with a confirmation prompt — deleting the active mode
  is handled safely, it just clears the "active" indicator)

Changes save immediately and apply without restarting the app.

Your config still lives at `%AppData%\ModeOS\modes.json` in the exact same
format as V0.1 — the editor reads/writes through the same `ModeDefinition`
model and `ConfigurationService`, so existing config files keep working.

Supported action types:
- `LaunchApp` — parameters: `path`, `arguments` (optional)
- `CloseApp` — parameters: `processName` (no `.exe`, e.g. `"chrome"`)
- `SetPowerPlan` — parameters: `planName` (`"High performance"`, `"Balanced"`, `"Power saver"`, or a custom plan name)

## Known limitations (intentional for V0.2)

- No triggers/automation yet (manual click only).
- No wallpaper/volume/notification control yet.
- No mode is "protected" from deletion — all modes, including the three
  defaults, can be deleted with confirmation (see design note below).
- These are the natural next steps once this foundation feels solid.

## Design note: why no mode is protected from deletion

The spec allowed either approach. Protecting the three default modes would
mean special-casing them throughout the editor and delete flow (extra
`IsDefault` flag, extra UI state, extra validation branches) for very little
real benefit — the user can always recreate a mode in seconds, and a clear
confirmation dialog already prevents accidental deletion. Treating every
mode identically keeps the code simpler and the behavior more predictable,
which fits the "don't over-engineer" instruction better than protected
defaults would.

## Adding a new action type (example)

1. Create `Windows/SetWallpaperHandler.cs` implementing `IActionHandler`.
2. Register it in `Windows/ActionExecutor.cs`'s handler list.
3. Add `"SetWallpaper"` to `ActionEditorItem.AvailableTypes` and give it a
   field + a bit of XAML in `ModeEditorWindow.xaml` (follow the pattern used
   for `LaunchApp`/`CloseApp`/`SetPowerPlan`) so users can configure it.

Nothing in the Mode Engine, ModeManager, or ActionExecutor needs to change —
they're already generic over action type.

## What changed in V0.3 (UI/UX redesign)

No functionality changed — this pass only touched presentation. Everything
still routes through the same `ModeManager` / `ConfigurationService` /
`Windows/` layers as V0.2.

- `Resources/Styles.xaml` — expanded into a real design system: full color
  palette (surface/elevated/border/accent-hover/error tones), typography
  styles (`PageTitleText`, `SectionTitleText`, `CardTitleText`, `BodyText`,
  `CaptionText`, `EyebrowText`), button variants (`PrimaryButton`,
  `SecondaryButton`, `DangerButton`, `IconButton`), card styles
  (`CardBorder`, `ModeCardBorder`, `CreateModeCardBorder`, `ActionRowBorder`,
  `BadgeBorder`), and styled `TextBox`/`ComboBox` controls.
- `Converters/` *(new folder)* — `ActionDescriptionHelper` +
  `ActionsSummaryConverter` turn a mode's existing `Actions` list into
  display text like "Launch Steam.exe • Power: High performance" (pure
  formatting, no new data). `InverseBoolToVisibilityConverter` for empty
  states.
- `Views/MainWindow.xaml` — redesigned dashboard: header with branding +
  a disabled settings icon placeholder (no settings screen exists, so it's
  visible but inert rather than a dead click), an active-mode banner built
  from the real active `ModeDefinition`, and a mode-card grid (icon, name,
  action summary, action count, Activate/Edit/Delete) with a distinct
  "Create New Mode" tile. Cards and the create tile share one `WrapPanel`
  via implicit `DataTemplate`s keyed by type (`ModeDefinition` vs the new
  `CreateModeCardMarker` sentinel) instead of a nested/duplicated ItemsControl.
- `Views/ModeEditorWindow.xaml(.cs)` — redesigned Create/Edit screen: identity
  card (icon + name), clean action rows (icon, type, detail, edit/remove/
  reorder), prominent "+ Add Action", and a footer with Delete Mode
  visually separated on the left (only shown when editing) from Cancel/Save
  on the right.
- `Views/ActionConfigWindow.xaml(.cs)` *(new)* — action editing moved out of
  inline expanding rows into a proper modal, matching the reference. Same
  three action types, same parameters, same `ActionEditorItem`/`ModeAction`
  plumbing underneath.
- `ViewModels/ActionEditorItem.cs` — added `TypeIcon`/`TypeLabel`/
  `DetailText` (for the redesigned rows) and `Clone()` (so editing an
  existing action in the new modal can be cancelled without mutating the
  row still shown behind it).
- `ViewModels/ModeEditorViewModel.cs` — `AddActionCommand`/`EditActionCommand`
  now raise a `RequestConfigureAction` event for the View to open the modal
  (same pattern as `MainViewModel`'s existing dialog events) instead of
  editing inline. Also added `DeleteModeCommand` + `RequestConfirmDelete` so
  Delete Mode works from inside the editor, and `HeaderTitle`/`HeaderSubtitle`/
  `HasNoActions` for the new layout.
- `ViewModels/MainViewModel.cs` — added `ActiveMode` (the real object, for
  rich banner display) and `DashboardCards` (Modes + the create-tile
  sentinel, kept in sync in `RefreshModesFromManager()`).
- **Unchanged:** `Windows/` layer, `Models/`, `Services/ModeManager.cs`
  persistence logic, `Configuration/ConfigurationService.cs`, and the
  `modes.json` schema — fully backward compatible with V0.2 configs.

## Design note: why default-mode deletion still isn't "protected"

Same reasoning as V0.2 — Delete Mode is now available both on the
dashboard and inside the editor (visually separated, always behind a
confirmation dialog), for every mode including the three defaults. No new
`IsDefault` concept was introduced.
