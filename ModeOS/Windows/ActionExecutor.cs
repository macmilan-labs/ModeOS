using System;
using System.Collections.Generic;
using System.Diagnostics;
using ModeOS.Models;
using ModeOS.Services;

namespace ModeOS.Windows
{
    /// <summary>
    /// Dispatches a ModeAction to the right IActionHandler based on its Type.
    /// Returns structured execution results so callers can accurately report
    /// partial or total failures while continuing remaining actions.
    /// </summary>
    public class ActionExecutor : IActionExecutor
    {
        private readonly Dictionary<string, IActionHandler> _handlers;
        private readonly IAppLogger _logger;

        public IReadOnlyCollection<string> RegisteredActionTypes => _handlers.Keys;

        public ActionExecutor(IAppLogger? logger = null, IEnumerable<IActionHandler>? handlers = null)
        {
            _logger = logger ?? Logger.Default;

            var registeredHandlers = handlers ?? new IActionHandler[]
            {
                new LaunchAppHandler(),
                new CloseAppHandler(),
                new SetPowerPlanHandler(),
                new SetVolumeHandler(),
                new SetWallpaperHandler(),
                new OpenWebsiteHandler()
            };

            _handlers = new Dictionary<string, IActionHandler>(StringComparer.OrdinalIgnoreCase);
            foreach (var handler in registeredHandlers)
                _handlers[handler.ActionType] = handler;
        }

        public ActionExecutionResult Execute(ModeAction action)
        {
            if (action == null)
            {
                const string message = "Action was null.";
                _logger.Log($"ERROR executing action: {message}");
                return new ActionExecutionResult("(null)", false, message, TimeSpan.Zero);
            }

            if (!_handlers.TryGetValue(action.Type, out var handler))
            {
                var message = $"No handler registered for action type '{action.Type}'.";
                _logger.Log($"WARNING: {message}");
                return new ActionExecutionResult(action.Type, false, message, TimeSpan.Zero);
            }

            var stopwatch = Stopwatch.StartNew();
            try
            {
                _logger.Log($"Executing action '{action.Type}'...");
                handler.Execute(action.Parameters);
                stopwatch.Stop();
                _logger.Log($"Action '{action.Type}' completed in {stopwatch.ElapsedMilliseconds} ms.");
                return new ActionExecutionResult(action.Type, true, null, stopwatch.Elapsed);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.Log($"ERROR executing action '{action.Type}': {ex.Message}");
                return new ActionExecutionResult(action.Type, false, ex.Message, stopwatch.Elapsed);
            }
        }
    }
}
