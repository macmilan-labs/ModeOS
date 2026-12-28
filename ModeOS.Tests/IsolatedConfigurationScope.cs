using System;
using System.IO;
using ModeOS.Configuration;
using ModeOS.Services;

namespace ModeOS.Tests
{
    /// <summary>
    /// Creates an isolated temporary config and log directory for a test, using
    /// ConfigurationService and FileAppLogger constructor injection so tests never
    /// touch %AppData%\ModeOS and can run safely in parallel.
    /// </summary>
    internal sealed class IsolatedConfigurationScope : IDisposable
    {
        private bool _disposed;

        public string ConfigDirectory { get; }
        public string ConfigFilePath { get; }
        public IAppLogger Logger { get; }
        public ConfigurationService Service { get; }

        public static IsolatedConfigurationScope CreateTempDirectory()
        {
            var directory = Path.Combine(Path.GetTempPath(), "ModeOS-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return new IsolatedConfigurationScope(directory);
        }

        public static IsolatedConfigurationScope RedirectTo(string configDirectory, string? logDirectory = null)
        {
            return new IsolatedConfigurationScope(configDirectory, logDirectory);
        }

        private IsolatedConfigurationScope(string configDirectory, string? logDirectory = null)
        {
            ConfigDirectory = configDirectory;
            ConfigFilePath = Path.Combine(configDirectory, "modes.json");
            Logger = new FileAppLogger(logDirectory ?? configDirectory);
            Service = new ConfigurationService(configDirectory, Logger);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            try
            {
                if (Directory.Exists(ConfigDirectory))
                    Directory.Delete(ConfigDirectory, true);
            }
            catch
            {
                // Ignore cleanup errors in tests.
            }
        }
    }
}
