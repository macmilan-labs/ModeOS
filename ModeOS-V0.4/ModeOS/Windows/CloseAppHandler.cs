using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security;

namespace ModeOS.Windows
{
    /// <summary>
    /// Closes a running application by process name (no ".exe" suffix, e.g. "notepad").
    /// Parameters: "processName" (required).
    /// Tries a graceful close first, falls back to Kill if the app doesn't respond.
    /// </summary>
    public class CloseAppHandler : IActionHandler
    {
        public string ActionType => "CloseApp";

        // Critical system processes that should never be terminated
        private static readonly HashSet<string> ProtectedProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            "csrss", "winlogon", "smss", "wininit", "services", "lsass", "svchost", "explorer",
            "dwm", "audiodg", "conhost", "wintersvc", "system", "registry", "memory compression"
        };

        public void Execute(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("processName", out var processName) || string.IsNullOrWhiteSpace(processName))
                throw new ArgumentException("CloseApp requires a 'processName' parameter.");

            // Security: Prevent termination of critical system processes
            if (IsProtectedProcess(processName))
                throw new SecurityException($"Cannot terminate protected system process: '{processName}'");

            var processes = Process.GetProcessesByName(processName).ToList();

            foreach (var process in processes)
            {
                try
                {
                    // Additional safety check: don't kill processes we don't have permission to access
                    if (!CanAccessProcess(process))
                        continue;

                    if (!process.CloseMainWindow())
                    {
                        process.WaitForExit(2000); // Wait up to 2 seconds for graceful shutdown
                        if (!process.HasExited)
                        {
                            process.Kill();
                            process.WaitForExit(1000); // Wait for kill to complete
                        }
                    }
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    // Process may have already exited or we don't have permission - continue with others
                    continue;
                }
                finally
                {
                    process.Dispose();
                }
            }
        }

        private static bool IsProtectedProcess(string processName)
        {
            return ProtectedProcesses.Contains(processName.Trim());
        }

        private static bool CanAccessProcess(Process process)
        {
            try
            {
                // Try to access basic process info - if this throws, we don't have permission
                _ = process.ProcessName;
                _ = process.HasExited;
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
