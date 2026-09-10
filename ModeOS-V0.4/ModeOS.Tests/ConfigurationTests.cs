using System;
using System.IO;
using System.Linq;
using ModeOS.Models;
using Xunit;

namespace ModeOS.Tests
{
    /// <summary>
    /// Tests for configuration loading resilience using isolated test directories
    /// and the production ConfigurationService.
    /// </summary>
    public class ConfigurationTests : IDisposable
    {
        private readonly IsolatedConfigurationScope _isolation;

        public ConfigurationTests()
        {
            _isolation = IsolatedConfigurationScope.CreateTempDirectory();
        }

        [Fact]
        public void Load_ShouldHandleCorruptedJson()
        {
            File.WriteAllText(_isolation.ConfigFilePath, "{ invalid json content");

            var config = _isolation.Service.Load();

            Assert.NotNull(config);
            Assert.NotNull(config.Modes);
        }

        [Fact]
        public void Load_ShouldHandleEmptyFile()
        {
            File.WriteAllText(_isolation.ConfigFilePath, "");

            var config = _isolation.Service.Load();

            Assert.NotNull(config);
            Assert.NotNull(config.Modes);
        }

        [Fact]
        public void Load_ShouldHandleNullModes()
        {
            File.WriteAllText(_isolation.ConfigFilePath, "{\"modes\":null}");

            var config = _isolation.Service.Load();

            Assert.NotNull(config);
            Assert.NotNull(config.Modes);
        }

        [Fact]
        public void Load_ShouldCleanUpNullEntries()
        {
            File.WriteAllText(_isolation.ConfigFilePath,
                "{\"modes\":[null,{\"id\":\"test\",\"name\":\"Test Mode\",\"icon\":\"🔷\",\"actions\":[]}]}");

            var config = _isolation.Service.Load();

            Assert.NotNull(config);
            Assert.Single(config.Modes);
            Assert.Equal("test", config.Modes[0].Id);
        }

        [Fact]
        public void Save_ShouldCreateDirectory()
        {
            var config = new ModeConfig();
            var directory = _isolation.ConfigDirectory;

            if (Directory.Exists(directory))
                Directory.Delete(directory, true);

            Assert.False(Directory.Exists(directory));

            _isolation.Service.Save(config);

            Assert.True(Directory.Exists(directory));
            Assert.True(File.Exists(Path.Combine(directory, "modes.json")));
        }

        [Fact]
        public void Save_ShouldHandleDirectoryCreationFailure()
        {
            var blocker = Path.Combine(Path.GetTempPath(), "ModeOS-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.GetDirectoryName(blocker)!);
            File.WriteAllText(blocker, "not-a-directory");

            try
            {
                using var failedIsolation = IsolatedConfigurationScope.RedirectTo(Path.Combine(blocker, "ModeOS"));
                var exception = Record.Exception(() => failedIsolation.Service.Save(new ModeConfig()));
                Assert.Null(exception);
            }
            finally
            {
                try { File.Delete(blocker); } catch { }
            }
        }

        public void Dispose()
        {
            _isolation.Dispose();
        }
    }
}
