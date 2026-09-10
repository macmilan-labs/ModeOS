using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using ModeOS.Models;
using ModeOS.Services;
using ModeOS.Windows;
using Xunit;

namespace ModeOS.Tests
{
    /// <summary>
    /// Tests for ModeManager using the real ConfigurationService with isolated paths.
    /// </summary>
    public class ModeManagerTests : IDisposable
    {
        private readonly IsolatedConfigurationScope _isolation;

        public ModeManagerTests()
        {
            _isolation = IsolatedConfigurationScope.CreateTempDirectory();
        }

        [Fact]
        public void Constructor_ShouldThrow_WhenConfigServiceIsNull()
        {
            var actionExecutor = new ActionExecutor();

            Assert.Throws<ArgumentNullException>(() => new ModeManager(null!, actionExecutor));
        }

        [Fact]
        public void Constructor_ShouldThrow_WhenActionExecutorIsNull()
        {
            Assert.Throws<ArgumentNullException>(() => new ModeManager(_isolation.Service, null!));
        }

        [Fact]
        public void AddOrUpdateMode_ShouldThrow_WhenModeIsNull()
        {
            var modeManager = new ModeManager(_isolation.Service, new ActionExecutor());

            Assert.Throws<ArgumentNullException>(() => modeManager.AddOrUpdateMode(null!));
        }

        [Fact]
        public void LoadModes_ShouldHandleNullModesList()
        {
            File.WriteAllText(_isolation.ConfigFilePath, "{\"modes\":null}");

            var modeManager = new ModeManager(_isolation.Service, new ActionExecutor());
            modeManager.LoadModes();

            Assert.NotNull(modeManager.Modes);
        }

        [Fact]
        public void ActivateMode_ShouldHandleMissingMode()
        {
            var modeManager = new ModeManager(_isolation.Service, new ActionExecutor());
            modeManager.LoadModes();

            modeManager.ActivateMode("nonexistent");
            Assert.Null(modeManager.ActiveMode);
        }

        [Fact]
        public void IsIdTaken_ShouldWorkCorrectly()
        {
            var modes = new List<ModeDefinition>
            {
                new ModeDefinition { Id = "existing1", Name = "Mode 1", Icon = "🔷", Actions = new List<ModeAction>() },
                new ModeDefinition { Id = "existing2", Name = "Mode 2", Icon = "🔶", Actions = new List<ModeAction>() }
            };

            var config = new ModeConfig { Modes = modes };
            var json = JsonSerializer.Serialize(config, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            File.WriteAllText(_isolation.ConfigFilePath, json);

            var modeManager = new ModeManager(_isolation.Service, new ActionExecutor());
            modeManager.LoadModes();

            Assert.True(modeManager.IsIdTaken("existing1"));
            Assert.False(modeManager.IsIdTaken("new-id"));
            Assert.False(modeManager.IsIdTaken("existing1", excludingModeId: "existing1"));
        }

        [Fact]
        public void DeleteMode_ShouldHandleNonExistentMode()
        {
            var modeManager = new ModeManager(_isolation.Service, new ActionExecutor());
            modeManager.LoadModes();

            modeManager.DeleteMode("nonexistent");
        }

        public void Dispose()
        {
            _isolation.Dispose();
        }
    }
}
