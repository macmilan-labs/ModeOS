using System.Collections.Generic;
using System.Diagnostics;

namespace ModeOS.Windows
{
    /// <summary>
    /// Switches the active Windows power plan using powercfg.exe (the standard
    /// supported way to do this without P/Invoke). 
    /// Parameters: "planName" (required) - one of the built-in names below,
    /// or any custom plan name already present on the machine.
    /// </summary>
    public class SetPowerPlanHandler : IActionHandler
    {
        public string ActionType => "SetPowerPlan";

        // Well-known Windows power plan GUIDs.
        private static readonly Dictionary<string, string> BuiltInPlans = new()
        {
            { "High performance", "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c" },
            { "Balanced", "381b4222-f694-41f0-9685-ff5bb260df2e" },
            { "Power saver", "a1841308-3541-4fab-bc81-f71556f20b4a" }
        };

        public void Execute(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("planName", out var planName) || string.IsNullOrWhiteSpace(planName))
                throw new System.ArgumentException("SetPowerPlan requires a 'planName' parameter.");

            string? guid = BuiltInPlans.TryGetValue(planName, out var known) ? known : null;

            var startInfo = new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = guid != null ? $"/setactive {guid}" : $"/setactive \"{planName}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo);
            process?.WaitForExit(5000);

            if (process != null && process.ExitCode != 0)
                throw new System.InvalidOperationException($"powercfg exited with code {process.ExitCode}. Is '{planName}' a valid plan name?");
        }
    }
}
