using System.Collections.Generic;

namespace ModeOS.Models
{
    /// <summary>
    /// A single step to perform when a mode activates.
    /// "Type" selects which handler in the Windows/ layer runs it.
    /// "Parameters" is intentionally a loose string dictionary so new
    /// action types never require changing this class or the JSON schema.
    /// </summary>
    public class ModeAction
    {
        public string Type { get; set; } = "";
        public Dictionary<string, string> Parameters { get; set; } = new();
    }
}
