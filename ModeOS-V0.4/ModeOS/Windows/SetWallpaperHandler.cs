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

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

        public void Execute(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("path", out var path) || string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("SetWallpaper requires a 'path' parameter.");

            // Security: Validate path to prevent directory traversal
            if (!IsValidImagePath(path))
                throw new SecurityException($"SetWallpaper path is not a valid image file: '{path}'");

            var success = SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, path, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
            if (!success)
                throw new InvalidOperationException("Windows refused to set the desktop wallpaper (SystemParametersInfo failed).");
        }

        private static bool IsValidImagePath(string path)
        {
            try
            {
                // Resolve to full path to prevent relative path attacks
                var fullPath = Path.GetFullPath(path);
                
                // Must be an existing file
                if (!File.Exists(fullPath))
                    return false;

                // Must have valid image extension
                var extension = Path.GetExtension(fullPath).ToLowerInvariant();
                var validExtensions = new[] { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff", ".webp" };
                
                if (!Array.Exists(validExtensions, ext => ext == extension))
                    return false;

                // Security: Prevent access to system directories
                var directory = Path.GetDirectoryName(fullPath)?.ToLowerInvariant() ?? "";
                var forbiddenDirs = new[] { 
                    Environment.GetFolderPath(Environment.SpecialFolder.System).ToLowerInvariant(),
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows).ToLowerInvariant(),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "system32").ToLowerInvariant()
                };

                return !Array.Exists(forbiddenDirs, forbiddenDir => directory.StartsWith(forbiddenDir));
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return false;
            }
        }
    }
}
