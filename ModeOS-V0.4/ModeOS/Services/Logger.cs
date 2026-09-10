using System;
using System.IO;

namespace ModeOS.Services
{
    /// <summary>
    /// Minimal file logger. Static/simple on purpose for V0.1 - every layer
    /// can call Logger.Log(...) without needing an injected instance.
    /// If this gets in the way later, it's easy to swap for a real
    /// logging library without touching callers much (same method signature).
    /// </summary>
    public static class Logger
    {
        private static readonly string LogDirectory =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ModeOS");

        private static readonly string LogFile = Path.Combine(LogDirectory, "modeos.log");

        private static readonly object Lock = new();

        public static void Log(string message)
        {
            try
            {
                lock (Lock)
                {
                    Directory.CreateDirectory(LogDirectory);
                    var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
                    File.AppendAllText(LogFile, line + Environment.NewLine);
                }
            }
            catch
            {
                // Logging must never crash the app. If we can't write the log, we just move on.
            }
        }

        public static string GetLogFilePath() => LogFile;
    }
}
