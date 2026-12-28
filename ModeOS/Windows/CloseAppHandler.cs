using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security;

namespace ModeOS.Windows
{
    /// <summary>
    /// Closes a running application by process name (with or without ".exe", e.g. "notepad").
    /// Parameters: "processName" (required).
    /// Tries a graceful close first, waiting briefly before falling back to Kill.
    /// </summary>
    public class CloseAppHandler : IActionHandler
    {
        public string ActionType => "CloseApp";

        private const int GracefulCloseTimeoutMs = 2000;
        private const int KillWaitTimeoutMs = 1000;

        // Critical Windows system processes that must never be terminated.
        private static readonly HashSet<string> ProtectedProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            "csrss", "winlogon", "smss", "wininit", "services", "lsass", "svchost", "explorer",
            "dwm", "audiodg", "conhost", "fontdrvhost", "sihost", "system", "registry", "memory compression"
        };

        public void Execute(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("processName", out var rawProcessName) || string.IsNullOrWhiteSpace(rawProcessName))
                throw new ArgumentException("CloseApp requires a 'processName' parameter.");

            var processName = NormalizeProcessName(rawProcessName);

            if (string.IsNullOrEmpty(processName))
                throw new ArgumentException("CloseApp requires a valid 'processName' parameter.");

            if (IsProtectedProcess(processName))
                throw new SecurityException($"Cannot terminate protected system process: '{processName}'");

            var currentPid = Environment.ProcessId;
            var processes = Process.GetProcessesByName(processName).ToList();

            foreach (var process in processes)
            {
                try
                {
                    // Never terminate ModeOS itself.
                    if (process.Id == currentPid)
                        continue;

                    if (!CanAccessProcess(process) || process.HasExited)
                        continue;

                    if (process.CloseMainWindow())
                    {
                        if (!process.WaitForExit(GracefulCloseTimeoutMs))
                        {
                            process.Kill();
                            process.WaitForExit(KillWaitTimeoutMs);
                        }
                    }
                    else if (!process.HasExited)
                    {
                        process.Kill();
                        process.WaitForExit(KillWaitTimeoutMs);
                    }
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    // Process may have already exited or we lack permission - continue with remaining instances.
                }
                finally
                {
                    process.Dispose();
                }
            }
        }

        internal static string NormalizeProcessName(string rawName)
        {
            var trimmed = rawName.Trim();
            if (trimmed.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                trimmed = trimmed[..^4];
            return trimmed.Trim();
        }

        internal static bool IsProtectedProcess(string processName) =>
            ProtectedProcesses.Contains(NormalizeProcessName(processName));

        private static bool CanAccessProcess(Process process)
        {
            try
            {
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
