using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using ModeOS.Configuration;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace ModeOS.Tests
{
    /// <summary>
    /// Redirects ConfigurationService's private static config paths to an isolated
    /// directory so tests exercise production Load/Save without touching %AppData%.
    /// </summary>
    internal sealed class IsolatedConfigurationScope : IDisposable
    {
        private static readonly object Gate = new();

        private readonly string _originalDirectory;
        private readonly string _originalFilePath;
        private bool _disposed;

        public string ConfigDirectory { get; }
        public string ConfigFilePath { get; }
        public ConfigurationService Service { get; }

        public static IsolatedConfigurationScope CreateTempDirectory()
        {
            var directory = Path.Combine(Path.GetTempPath(), "ModeOS-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return new IsolatedConfigurationScope(directory);
        }

        public static IsolatedConfigurationScope RedirectTo(string configDirectory)
        {
            return new IsolatedConfigurationScope(configDirectory);
        }

        private IsolatedConfigurationScope(string configDirectory)
        {
            Monitor.Enter(Gate);
            try
            {
                ConfigDirectory = configDirectory;
                ConfigFilePath = Path.Combine(configDirectory, "modes.json");

                _originalDirectory = ConfigurationServiceAccessors.ConfigDirectory(null!);
                _originalFilePath = ConfigurationServiceAccessors.ConfigFilePath(null!);

                ConfigurationServiceAccessors.ConfigDirectory(null!) = ConfigDirectory;
                ConfigurationServiceAccessors.ConfigFilePath(null!) = ConfigFilePath;

                if (!string.Equals(ConfigurationServiceAccessors.ConfigDirectory(null!), ConfigDirectory, StringComparison.Ordinal) ||
                    !string.Equals(ConfigurationServiceAccessors.ConfigFilePath(null!), ConfigFilePath, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Failed to redirect ConfigurationService paths. Aborting to protect user configuration.");
                }

                Service = new ConfigurationService();
            }
            catch
            {
                Monitor.Exit(Gate);
                throw;
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            try
            {
                ConfigurationServiceAccessors.ConfigDirectory(null!) = _originalDirectory;
                ConfigurationServiceAccessors.ConfigFilePath(null!) = _originalFilePath;
            }
            finally
            {
                _disposed = true;
                Monitor.Exit(Gate);
            }

            try
            {
                if (Directory.Exists(ConfigDirectory))
                    Directory.Delete(ConfigDirectory, true);
            }
            catch
            {
                // Ignore cleanup errors in tests
            }
        }
    }

    internal static class ConfigurationServiceAccessors
    {
        [UnsafeAccessor(UnsafeAccessorKind.StaticField, Name = "ConfigDirectory")]
        public static extern ref string ConfigDirectory(ConfigurationService unused);

        [UnsafeAccessor(UnsafeAccessorKind.StaticField, Name = "ConfigFilePath")]
        public static extern ref string ConfigFilePath(ConfigurationService unused);
    }
}
