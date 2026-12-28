using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ModeOS.Configuration;
using ModeOS.Models;
using ModeOS.Windows;

namespace ModeOS.Services
{
    /// <summary>
    /// The Mode Engine. Owns the list of available modes and which one is
    /// currently active. Knows nothing about the UI or OS implementation details.
    /// </summary>
    public class ModeManager
    {
        private readonly IConfigurationService _configService;
        private readonly IActionExecutor _actionExecutor;
        private readonly IAppLogger _logger;
        private readonly object _lock = new();
        private int _activationInProgress;
        private string? _activatingModeId;

        public List<ModeDefinition> Modes { get; private set; } = new();
        public ModeDefinition? ActiveMode { get; private set; }

        public event EventHandler? ActiveModeChanged;

        public ModeManager(
            IConfigurationService configService,
            IActionExecutor actionExecutor,
            IAppLogger? logger = null)
        {
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            _actionExecutor = actionExecutor ?? throw new ArgumentNullException(nameof(actionExecutor));
            _logger = logger ?? Logger.Default;
        }

        public void LoadModes()
        {
            lock (_lock)
            {
                var config = _configService.Load();
                Modes = config.Modes ?? new List<ModeDefinition>();
                _logger.Log($"Loaded {Modes.Count} mode(s) from configuration.");
            }
        }

        /// <summary>
        /// Activates a mode synchronously, executing actions in order and returning
        /// a structured report of every action's outcome.
        /// Overlapping activations are rejected to prevent conflicting OS transitions.
        /// </summary>
        public ModeExecutionReport ActivateMode(string modeId, CancellationToken cancellationToken = default)
        {
            if (Interlocked.CompareExchange(ref _activationInProgress, 1, 0) != 0)
            {
                _logger.Log($"WARNING: Skipped activation of '{modeId}' because another mode activation is in progress.");
                return ModeExecutionReport.Busy(modeId);
            }

            try
            {
                ModeDefinition? mode;
                List<ModeAction> actionsSnapshot;
                lock (_lock)
                {
                    mode = Modes.FirstOrDefault(m => m.Id == modeId);
                    if (mode == null)
                    {
                        _logger.Log($"WARNING: Tried to activate unknown mode '{modeId}'.");
                        return ModeExecutionReport.NotFound(modeId);
                    }

                    actionsSnapshot = mode.Actions.ToList();
                    _activatingModeId = mode.Id;
                }

                _logger.Log($"Activating mode '{mode.Name}' ({actionsSnapshot.Count} action(s))...");

                var results = new List<ActionExecutionResult>(actionsSnapshot.Count);
                foreach (var action in actionsSnapshot)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    results.Add(_actionExecutor.Execute(action));
                }

                var report = new ModeExecutionReport(mode.Id, mode.Name, results);

                if (report.ShouldMarkActive)
                {
                    lock (_lock)
                    {
                        ActiveMode = mode;
                        _activatingModeId = null;
                    }
                    ActiveModeChanged?.Invoke(this, EventArgs.Empty);

                    _logger.Log(report.AllSucceeded
                        ? $"Mode '{mode.Name}' is now active."
                        : $"Mode '{mode.Name}' is active with {report.FailedCount} failed action(s).");
                }
                else
                {
                    _logger.Log($"Mode '{mode.Name}' failed to activate ({report.FailedCount}/{results.Count} action(s) failed).");
                }

                return report;
            }
            finally
            {
                lock (_lock)
                {
                    _activatingModeId = null;
                }
                Interlocked.Exchange(ref _activationInProgress, 0);
            }
        }

        /// <summary>
        /// Activates a mode on a background thread so UI callers remain responsive.
        /// </summary>
        public Task<ModeExecutionReport> ActivateModeAsync(string modeId, CancellationToken cancellationToken = default) =>
            Task.Run(() => ActivateMode(modeId, cancellationToken), cancellationToken);

        /// <summary>
        /// Creates or updates a mode and persists the updated list.
        /// If persistence fails, in-memory state is left unchanged.
        /// </summary>
        public void AddOrUpdateMode(ModeDefinition mode)
        {
            if (mode == null)
                throw new ArgumentNullException(nameof(mode));

            bool raiseActiveChanged = false;
            lock (_lock)
            {
                if (string.Equals(_activatingModeId, mode.Id, StringComparison.Ordinal))
                    throw new InvalidOperationException($"Cannot edit mode '{mode.Name}' ({mode.Id}) while it is activating.");

                var updatedModes = new List<ModeDefinition>(Modes);
                var existingIndex = updatedModes.FindIndex(m => m.Id == mode.Id);
                var isUpdate = existingIndex >= 0;

                if (isUpdate)
                    updatedModes[existingIndex] = mode;
                else
                    updatedModes.Add(mode);

                // Persist before committing in-memory state so a failed write never leaves UI out of sync.
                _configService.Save(new ModeConfig { Modes = updatedModes });
                Modes = updatedModes;

                if (ActiveMode?.Id == mode.Id)
                {
                    ActiveMode = mode;
                    raiseActiveChanged = true;
                }

                _logger.Log(isUpdate
                    ? $"Updated mode '{mode.Name}' ({mode.Id})."
                    : $"Created mode '{mode.Name}' ({mode.Id}).");
            }

            if (raiseActiveChanged)
                ActiveModeChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Deletes a mode by id and persists the change.
        /// If persistence fails, in-memory state is left unchanged.
        /// </summary>
        public void DeleteMode(string modeId)
        {
            bool raiseActiveChanged = false;
            lock (_lock)
            {
                if (string.Equals(_activatingModeId, modeId, StringComparison.Ordinal))
                    throw new InvalidOperationException($"Cannot delete mode '{modeId}' while it is activating.");

                var mode = Modes.FirstOrDefault(m => m.Id == modeId);
                if (mode == null)
                    return;

                var updatedModes = Modes.Where(m => m.Id != modeId).ToList();
                _configService.Save(new ModeConfig { Modes = updatedModes });
                Modes = updatedModes;

                if (ActiveMode?.Id == modeId)
                {
                    ActiveMode = null;
                    raiseActiveChanged = true;
                }

                _logger.Log($"Deleted mode '{mode.Name}' ({mode.Id}).");
            }

            if (raiseActiveChanged)
                ActiveModeChanged?.Invoke(this, EventArgs.Empty);
        }

        public bool IsIdTaken(string modeId, string? excludingModeId = null)
        {
            lock (_lock)
            {
                return Modes.Any(m => m.Id == modeId && m.Id != excludingModeId);
            }
        }
    }
}
