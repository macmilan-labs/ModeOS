using System.Collections.Generic;

namespace ModeOS.Models
{
    /// <summary>
    /// Root object matching the top level of modes.json:
    /// { "schemaVersion": 1, "modes": [...] }
    /// </summary>
    public class ModeConfig
    {
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public List<ModeDefinition> Modes { get; set; } = new();
    }
}
