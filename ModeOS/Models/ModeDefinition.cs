using System.Collections.Generic;

namespace ModeOS.Models
{
    /// <summary>
    /// Describes one mode (Gaming, Work, Study, ...) and the actions
    /// it runs when activated. Pure data - no behavior lives here.
    /// </summary>
    public class ModeDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Icon { get; set; } = "🔷";
        public List<ModeAction> Actions { get; set; } = new();
    }
}
