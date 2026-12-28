using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;

namespace ModeOS.Windows
{
    /// <summary>
    /// Sets the Windows desktop wallpaper to an image file.
    /// Parameters: "path" (required) - path to an existing image file.
    /// Uses the built-in Win32 SystemParametersInfo API (user32.dll) - no
    /// third-party package needed, and all P/Invoke stays in this file.
    /// </summary>
    public class SetWallpaperHandler : IActionHandler
    {
        public string ActionType => "SetWallpaper";

        private const int SPI_SETDESKWALLPAPER = 0x0014;
        private const int SPIF_UPDATEINIFILE = 0x01;
        private const int SPIF_SENDCHANGE = 0x02;

        private static readonly HashSet<string> ValidExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff", ".webp"
        };

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

        public void Execute(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("path", out var path) || string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("SetWallpaper requires a 'path' parameter.");

            if (!TryResolveValidImagePath(path, out var fullPath))
                throw new SecurityException($"SetWallpaper path is not a valid image file: '{path}'");

            var success = SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, fullPath, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
            if (!success)
                throw new InvalidOperationException("Windows refused to set the desktop wallpaper (SystemParametersInfo failed).");
        }

        internal static bool TryResolveValidImagePath(string path, out string fullPath)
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

                var directory = Path.GetDirectoryName(candidate) ?? "";
                var windowsDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                var systemDir = Environment.GetFolderPath(Environment.SpecialFolder.System);

                if (IsInsideDirectory(directory, systemDir) || IsInsideDirectory(directory, windowsDir))
                    return false;

                fullPath = candidate;
                return true;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return false;
            }
        }

        private static bool IsInsideDirectory(string candidateDir, string rootDir)
        {
            if (string.IsNullOrWhiteSpace(rootDir))
                return false;

            var normalizedCandidate = Path.TrimEndingDirectorySeparator(Path.GetFullPath(candidateDir));
            var normalizedRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(rootDir));

            return string.Equals(normalizedCandidate, normalizedRoot, StringComparison.OrdinalIgnoreCase)
                || normalizedCandidate.StartsWith(normalizedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
    }
}
