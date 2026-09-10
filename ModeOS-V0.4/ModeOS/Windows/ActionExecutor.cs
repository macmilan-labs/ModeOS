using System;
using System.Collections.Generic;
using ModeOS.Models;
using ModeOS.Services;

namespace ModeOS.Windows
{
    /// <summary>
    /// Dispatches a ModeAction to the right IActionHandler based on its Type.
    /// This is the single entry point the Mode Engine calls into - it never
    /// needs to know how any individual action is actually implemented.
    /// </summary>
    public class ActionExecutor
    {
        private readonly Dictionary<string, IActionHandler> _handlers;

        public ActionExecutor()
        {
            // Register every known handler here. Adding a new action type
            // later is: write the handler class, add one line below.
            var handlers = new IActionHandler[]
            {
                new LaunchAppHandler(),
                new CloseAppHandler(),
                new SetPowerPlanHandler(),
                new SetVolumeHandler(),
                new SetWallpaperHandler(),
                new OpenWebsiteHandler()
            };

            _handlers = new Dictionary<string, IActionHandler>(StringComparer.OrdinalIgnoreCase);
            foreach (var handler in handlers)
                _handlers[handler.ActionType] = handler;
        }

        /// <summary>
        /// Executes a single action. Failures are logged and swallowed so that
        /// one bad action doesn't stop the rest of the mode's actions from running.
        /// </summary>
        public void Execute(ModeAction action)
        {
            if (!_handlers.TryGetValue(action.Type, out var handler))
            {
                Logger.Log($"WARNING: No handler registered for action type '{action.Type}'.");
                return;
            }

            try
            {
                Logger.Log($"Executing action '{action.Type}'...");
                handler.Execute(action.Parameters);
                Logger.Log($"Action '{action.Type}' completed.");
            }
            catch (Exception ex)
            {
                Logger.Log($"ERROR executing action '{action.Type}': {ex.Message}");
            }
        }
    }
}
