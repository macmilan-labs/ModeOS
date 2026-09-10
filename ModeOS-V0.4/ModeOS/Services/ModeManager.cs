using System;
using System.Collections.Generic;
using System.Linq;
using ModeOS.Configuration;
using ModeOS.Models;
using ModeOS.Windows;

namespace ModeOS.Services
{
    /// <summary>
    /// The Mode Engine. Owns the list of available modes and which one is
    /// currently active. Knows nothing about the UI and nothing about how
    /// individual actions are implemented - it just hands each action to
    /// the ActionExecutor.
    /// </summary>
    public class ModeManager
    {
        private readonly ConfigurationService _configService;
        private readonly ActionExecutor _actionExecutor;
        private readonly object _lock = new object();

        public List<ModeDefinition> Modes { get; private set; } = new();
        public ModeDefinition? ActiveMode { get; private set; }

        public event EventHandler? ActiveModeChanged;

        public ModeManager(ConfigurationService configService, ActionExecutor actionExecutor)
        {
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            _actionExecutor = actionExecutor ?? throw new ArgumentNullException(nameof(actionExecutor));
        }

        public void LoadModes()
        {
            lock (_lock)
            {
                var config = _configService.Load();
                Modes = config.Modes ?? new List<ModeDefinition>();
                Logger.Log($"Loaded {Modes.Count} mode(s) from configuration.");
            }
        }

        /// <summary>
        /// Activates a mode by id: runs all of its configured actions in order.
        /// A failing action is logged and skipped (see ActionExecutor) so the
        /// rest of the mode still applies.
        /// </summary>
        public void ActivateMode(string modeId)
        {
            ModeDefinition? mode;
            lock (_lock)
            {
                mode = Modes.FirstOrDefault(m => m.Id == modeId);
            }
            
            if (mode == null)
            {
                Logger.Log($"WARNING: Tried to activate unknown mode '{modeId}'.");
                return;
            }

            Logger.Log($"Activating mode '{mode.Name}' ({mode.Actions.Count} action(s))...");

            foreach (var action in mode.Actions)
                _actionExecutor.Execute(action);

            lock (_lock)
            {
                ActiveMode = mode;
            }
            ActiveModeChanged?.Invoke(this, EventArgs.Empty);

            Logger.Log($"Mode '{mode.Name}' is now active.");
        }

        /// <summary>
        /// Creates a new mode or updates an existing one (matched by Id), then
        /// persists the full mode list. Used by the Mode Editor - it never
        /// writes to modes.json directly, it always goes through here.
        /// </summary>
        public void AddOrUpdateMode(ModeDefinition mode)
        {
            if (mode == null)
                throw new ArgumentNullException(nameof(mode));

            lock (_lock)
            {
                var existingIndex = Modes.FindIndex(m => m.Id == mode.Id);
                if (existingIndex >= 0)
                {
                    Modes[existingIndex] = mode;
                    Logger.Log($"Updated mode '{mode.Name}' ({mode.Id}).");
                }
                else
                {
                    Modes.Add(mode);
                    Logger.Log($"Created mode '{mode.Name}' ({mode.Id}).");
                }

                // If we just edited the mode that's currently active, keep ActiveMode
                // pointing at the up-to-date object so the UI shows the new name/icon.
                if (ActiveMode?.Id == mode.Id)
                {
                    ActiveMode = mode;
                    ActiveModeChanged?.Invoke(this, EventArgs.Empty);
                }

                SaveModes();
            }
        }

        /// <summary>
        /// Deletes a mode by id and persists the change. If the deleted mode
        /// was active, active state is safely cleared - nothing re-runs.
        /// </summary>
        public void DeleteMode(string modeId)
        {
            lock (_lock)
            {
                var mode = Modes.FirstOrDefault(m => m.Id == modeId);
                if (mode == null)
                    return;

                Modes.Remove(mode);

                if (ActiveMode?.Id == modeId)
                {
                    ActiveMode = null;
                    ActiveModeChanged?.Invoke(this, EventArgs.Empty);
                }

                SaveModes();
                Logger.Log($"Deleted mode '{mode.Name}' ({mode.Id}).");
            }
        }

        /// <summary>
        /// Returns true if a mode id is already taken by a different mode.
        /// Used by the editor to validate before saving.
        /// </summary>
        public bool IsIdTaken(string modeId, string? excludingModeId = null)
        {
            lock (_lock)
            {
                return Modes.Any(m => m.Id == modeId && m.Id != excludingModeId);
            }
        }

        private void SaveModes()
        {
            _configService.Save(new ModeConfig { Modes = Modes });
        }
    }
}
