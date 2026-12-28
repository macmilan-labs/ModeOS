using System;
using System.IO;

namespace ModeOS.Services
{
    /// <summary>
    /// Thread-safe file logger implementation.
    /// </summary>
    public sealed class FileAppLogger : IAppLogger
    {
        private readonly string _logDirectory;
        private readonly string _logFile;
        private readonly object _lock = new();

        public FileAppLogger(string? logDirectory = null)
        {
            _logDirectory = string.IsNullOrWhiteSpace(logDirectory)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ModeOS")
                : logDirectory;
            _logFile = Path.Combine(_logDirectory, "modeos.log");
        }

        public void Log(string message)
        {
            try
            {
                lock (_lock)
                {
                    Directory.CreateDirectory(_logDirectory);
                    var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
                    File.AppendAllText(_logFile, line + Environment.NewLine);
                }
            }
            catch
            {
                // Logging must never crash the app.
            }
        }

        public string GetLogFilePath() => _logFile;
    }

    /// <summary>
    /// Static facade backed by the default %AppData%\ModeOS\modeos.log file logger.
    /// Prefer injecting <see cref="IAppLogger"/> in new code.
    /// </summary>
    public static class Logger
    {
        public static IAppLogger Default { get; } = new FileAppLogger();

        public static void Log(string message) => Default.Log(message);

        public static string GetLogFilePath() => Default.GetLogFilePath();
    }
}
