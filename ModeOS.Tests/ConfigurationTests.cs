using System;
using System.Collections.Generic;
using System.IO;
using ModeOS.Models;
using Xunit;

namespace ModeOS.Tests
{
    /// <summary>
    /// Tests for configuration loading resilience, atomic saving, and schema versioning
    /// using isolated temp directories and redirected loggers.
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
            Assert.Equal(ModeConfig.CurrentSchemaVersion, config.SchemaVersion);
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
            Assert.Equal(ModeConfig.CurrentSchemaVersion, config.SchemaVersion);
        }

        [Fact]
        public void Save_ShouldCreateDirectory_AndRoundTripModes()
        {
            var directory = _isolation.ConfigDirectory;
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);

            var config = new ModeConfig
            {
                Modes = new List<ModeDefinition>
                {
                    new()
                    {
                        Id = "dev",
                        Name = "Development",
                        Icon = "💻",
                        Actions = new List<ModeAction>
                        {
                            new()
                            {
                                Type = "SetVolume",
                                Parameters = new Dictionary<string, string> { ["volume"] = "35" }
                            }
                        }
                    }
                }
            };

            _isolation.Service.Save(config);

            Assert.True(Directory.Exists(directory));
            Assert.True(File.Exists(Path.Combine(directory, "modes.json")));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));

            var loaded = _isolation.Service.Load();
            Assert.Equal(ModeConfig.CurrentSchemaVersion, loaded.SchemaVersion);
            Assert.Single(loaded.Modes);
            Assert.Equal("dev", loaded.Modes[0].Id);
            Assert.Equal("35", loaded.Modes[0].Actions[0].Parameters["volume"]);
        }

        [Fact]
        public void Save_ShouldThrow_WhenDirectoryCreationFails()
        {
            var blocker = Path.Combine(Path.GetTempPath(), "ModeOS-tests", Guid.NewGuid().ToString("N"));
            var logDir = Path.Combine(Path.GetTempPath(), "ModeOS-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.GetDirectoryName(blocker)!);
            Directory.CreateDirectory(logDir);
            File.WriteAllText(blocker, "not-a-directory");

            try
            {
                using var failedIsolation = IsolatedConfigurationScope.RedirectTo(Path.Combine(blocker, "ModeOS"), logDir);
                Assert.ThrowsAny<IOException>(() => failedIsolation.Service.Save(new ModeConfig()));
                Assert.True(File.Exists(failedIsolation.Logger.GetLogFilePath()));
            }
            finally
            {
                try { File.Delete(blocker); } catch { }
                try { if (Directory.Exists(logDir)) Directory.Delete(logDir, true); } catch { }
            }
        }

        public void Dispose()
        {
            _isolation.Dispose();
        }
    }
}
