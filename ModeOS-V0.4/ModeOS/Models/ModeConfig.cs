using System.Collections.Generic;

namespace ModeOS.Models
{
    /// <summary>
    /// Root object matching the top level of modes.json: { "modes": [...] }
    /// </summary>
    public class ModeConfig
    {
        public List<ModeDefinition> Modes { get; set; } = new();
    }
}
