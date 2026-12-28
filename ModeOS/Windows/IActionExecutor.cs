using System.Collections.Generic;
using ModeOS.Models;

namespace ModeOS.Windows
{
    /// <summary>
    /// Dispatches mode actions to registered OS handlers and returns structured results.
    /// </summary>
    public interface IActionExecutor
    {
        IReadOnlyCollection<string> RegisteredActionTypes { get; }
        ActionExecutionResult Execute(ModeAction action);
    }
}
