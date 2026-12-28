using System.Collections.Generic;

namespace ModeOS.Windows
{
    /// <summary>
    /// Contract for anything that can execute a mode action against Windows.
    /// To add a new capability later (set wallpaper, change volume, etc.)
    /// implement this interface and register it in ActionExecutor -
    /// nothing else in the app needs to change.
    /// </summary>
    public interface IActionHandler
    {
        /// <summary>The "type" string in modes.json that selects this handler.</summary>
        string ActionType { get; }

        /// <summary>Perform the action. Should throw on failure so the caller can log/report it.</summary>
        void Execute(Dictionary<string, string> parameters);
    }
}
