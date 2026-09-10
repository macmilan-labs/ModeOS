using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security;

namespace ModeOS.Windows
{
    /// <summary>
    /// Launches an application.
    /// Parameters: "path" (required), "arguments" (optional).
    /// </summary>
    public class LaunchAppHandler : IActionHandler
    {
        public string ActionType => "LaunchApp";

        public void Execute(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("path", out var path) || string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("LaunchApp requires a 'path' parameter.");

            // Security: Validate path to prevent injection attacks
            if (!IsValidExecutablePath(path))
                throw new SecurityException($"LaunchApp path is not a valid executable: '{path}'");

            parameters.TryGetValue("arguments", out var arguments);

            var startInfo = new ProcessStartInfo
            {
                FileName = path,
                Arguments = arguments ?? "",
                UseShellExecute = false, // Security: Disable shell execution to prevent injection
                CreateNoWindow = false
            };

            Process.Start(startInfo);
        }

        private static bool IsValidExecutablePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            try
            {
                // Resolve to full path to prevent relative path attacks
                var fullPath = Path.GetFullPath(path);
                
                // Must be an existing file
                if (!File.Exists(fullPath))
                    return false;

                // Must have executable extension or be in system directories
                var extension = Path.GetExtension(fullPath).ToLowerInvariant();
                var validExtensions = new[] { ".exe", ".com", ".bat", ".cmd", ".msi" };
                
                var directory = Path.GetDirectoryName(fullPath)?.ToLowerInvariant() ?? "";
                var systemDirs = new[] { 
                    Environment.GetFolderPath(Environment.SpecialFolder.System).ToLowerInvariant(),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles).ToLowerInvariant(),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86).ToLowerInvariant()
                };

                return Array.Exists(validExtensions, ext => ext == extension) ||
                       Array.Exists(systemDirs, sysDir => directory.StartsWith(sysDir));
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return false;
            }
        }
    }
}
