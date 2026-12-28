using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security;

namespace ModeOS.Windows
{
    /// <summary>
    /// Launches an application directly without shell execution.
    /// Parameters: "path" (required), "arguments" (optional).
    /// </summary>
    public class LaunchAppHandler : IActionHandler
    {
        public string ActionType => "LaunchApp";

        private static readonly HashSet<string> ValidExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".exe", ".com", ".bat", ".cmd", ".msi"
        };

        public void Execute(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("path", out var path) || string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("LaunchApp requires a 'path' parameter.");

            if (!TryResolveValidExecutablePath(path, out var fullPath))
                throw new SecurityException($"LaunchApp path is not a valid executable: '{path}'");

            parameters.TryGetValue("arguments", out var arguments);

            var startInfo = new ProcessStartInfo
            {
                FileName = fullPath,
                Arguments = arguments ?? "",
                UseShellExecute = false,
                CreateNoWindow = false
            };

            Process.Start(startInfo);
        }

        internal static bool TryResolveValidExecutablePath(string path, out string fullPath)
        {
            fullPath = "";
            if (string.IsNullOrWhiteSpace(path))
                return false;

            try
            {
                var candidate = Path.GetFullPath(path);

                if (!File.Exists(candidate))
                    return false;

                var extension = Path.GetExtension(candidate);
                if (!ValidExtensions.Contains(extension))
                    return false;

                fullPath = candidate;
                return true;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return false;
            }
        }
    }
}
