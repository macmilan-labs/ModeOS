using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ModeOS.Configuration;
using ModeOS.Models;
using ModeOS.Services;
using ModeOS.Windows;
using Moq;
using Xunit;

namespace ModeOS.Tests
{
    public class ModeManagerTests
    {
        private readonly Mock<IConfigurationService> _configMock = new();
        private readonly Mock<IActionExecutor> _executorMock = new();
        private readonly Mock<IAppLogger> _loggerMock = new();

        private ModeManager CreateManager(List<ModeDefinition>? initialModes = null)
        {
            _configMock.Setup(c => c.Load()).Returns(new ModeConfig { Modes = initialModes ?? new List<ModeDefinition>() });
            var manager = new ModeManager(_configMock.Object, _executorMock.Object, _loggerMock.Object);
            manager.LoadModes();
            return manager;
        }

        [Fact]
        public void Constructor_ShouldThrow_WhenConfigServiceIsNull()
        {
            Assert.Throws<ArgumentNullException>(() => new ModeManager(null!, _executorMock.Object));
        }

        [Fact]
        public void Constructor_ShouldThrow_WhenActionExecutorIsNull()
        {
            Assert.Throws<ArgumentNullException>(() => new ModeManager(_configMock.Object, null!));
        }

        [Fact]
        public void AddOrUpdateMode_ShouldThrow_WhenModeIsNull()
        {
            var modeManager = CreateManager();
            Assert.Throws<ArgumentNullException>(() => modeManager.AddOrUpdateMode(null!));
        }

        [Fact]
        public void LoadModes_ShouldHandleNullModesList()
        {
            _configMock.Setup(c => c.Load()).Returns(new ModeConfig { Modes = null! });
            var modeManager = new ModeManager(_configMock.Object, _executorMock.Object, _loggerMock.Object);
            modeManager.LoadModes();

            Assert.NotNull(modeManager.Modes);
            Assert.Empty(modeManager.Modes);
        }

        [Fact]
        public void ActivateMode_ShouldReturnNotFound_WhenMissing()
        {
            var modeManager = CreateManager();

            var report = modeManager.ActivateMode("nonexistent");

            Assert.False(report.WasFound);
            Assert.Null(modeManager.ActiveMode);
        }

        [Fact]
        public void ActivateMode_ShouldSetActiveMode_WhenAllActionsSucceed()
        {
            var mode = new ModeDefinition
            {
                Id = "work",
                Name = "Work",
                Actions = new List<ModeAction> { new() { Type = "SetVolume" } }
            };
            _executorMock.Setup(e => e.Execute(It.IsAny<ModeAction>()))
                .Returns(new ActionExecutionResult("SetVolume", true, null, TimeSpan.FromMilliseconds(5)));

            var manager = CreateManager(new List<ModeDefinition> { mode });
            var report = manager.ActivateMode("work");

            Assert.True(report.AllSucceeded);
            Assert.Equal("work", manager.ActiveMode?.Id);
        }

        [Fact]
        public void ActivateMode_ShouldNotSetActiveMode_WhenAllActionsFail()
        {
            var mode = new ModeDefinition
            {
                Id = "broken",
                Name = "Broken",
                Actions = new List<ModeAction> { new() { Type = "SetVolume" } }
            };
            _executorMock.Setup(e => e.Execute(It.IsAny<ModeAction>()))
                .Returns(new ActionExecutionResult("SetVolume", false, "boom", TimeSpan.FromMilliseconds(5)));

            var manager = CreateManager(new List<ModeDefinition> { mode });
            var report = manager.ActivateMode("broken");

            Assert.False(report.AllSucceeded);
            Assert.Equal(1, report.FailedCount);
            Assert.Null(manager.ActiveMode);
        }

        [Fact]
        public void ActivateMode_ShouldMarkActive_OnPartialSuccess_AndReportFailures()
        {
            var mode = new ModeDefinition
            {
                Id = "partial",
                Name = "Partial",
                Actions = new List<ModeAction>
                {
                    new() { Type = "SetVolume" },
                    new() { Type = "SetPowerPlan" }
                }
            };
            _executorMock.SetupSequence(e => e.Execute(It.IsAny<ModeAction>()))
                .Returns(new ActionExecutionResult("SetVolume", true, null, TimeSpan.FromMilliseconds(1)))
                .Returns(new ActionExecutionResult("SetPowerPlan", false, "bad plan", TimeSpan.FromMilliseconds(2)));

            var manager = CreateManager(new List<ModeDefinition> { mode });
            var report = manager.ActivateMode("partial");

            Assert.Equal(1, report.SucceededCount);
            Assert.Equal(1, report.FailedCount);
            Assert.True(report.ShouldMarkActive);
            Assert.Equal("partial", manager.ActiveMode?.Id);
        }

        [Fact]
        public async Task ActivateModeAsync_ShouldSkipOverlappingActivation()
        {
            var started = new ManualResetEventSlim(false);
            var release = new ManualResetEventSlim(false);
            var mode = new ModeDefinition
            {
                Id = "slow",
                Name = "Slow",
                Actions = new List<ModeAction> { new() { Type = "SetVolume" } }
            };

            _executorMock.Setup(e => e.Execute(It.IsAny<ModeAction>()))
                .Returns(() =>
                {
                    started.Set();
                    release.Wait(TimeSpan.FromSeconds(5));
                    return new ActionExecutionResult("SetVolume", true, null, TimeSpan.FromMilliseconds(10));
                });

            var manager = CreateManager(new List<ModeDefinition> { mode });
            var firstTask = manager.ActivateModeAsync("slow");
            Assert.True(started.Wait(TimeSpan.FromSeconds(2)));

            var secondReport = await manager.ActivateModeAsync("slow");
            Assert.True(secondReport.WasSkippedAsBusy);

            release.Set();
            var firstReport = await firstTask;
            Assert.True(firstReport.AllSucceeded);
        }

        [Fact]
        public void AddOrUpdateMode_ShouldNotMutateMemory_WhenSaveThrows()
        {
            var existing = new ModeDefinition { Id = "existing", Name = "Existing" };
            var manager = CreateManager(new List<ModeDefinition> { existing });
            _configMock.Setup(c => c.Save(It.IsAny<ModeConfig>())).Throws(new IOException("disk full"));

            Assert.Throws<IOException>(() => manager.AddOrUpdateMode(new ModeDefinition { Id = "new", Name = "New" }));
            Assert.Single(manager.Modes);
            Assert.Equal("existing", manager.Modes[0].Id);
        }

        [Fact]
        public void DeleteMode_ShouldNotMutateMemory_WhenSaveThrows()
        {
            var existing = new ModeDefinition { Id = "existing", Name = "Existing" };
            var manager = CreateManager(new List<ModeDefinition> { existing });
            _configMock.Setup(c => c.Save(It.IsAny<ModeConfig>())).Throws(new IOException("disk full"));

            Assert.Throws<IOException>(() => manager.DeleteMode("existing"));
            Assert.Single(manager.Modes);
        }

        [Fact]
        public void IsIdTaken_ShouldWorkCorrectly()
        {
            var manager = CreateManager(new List<ModeDefinition>
            {
                new() { Id = "existing1", Name = "Mode 1", Icon = "🔷", Actions = new List<ModeAction>() },
                new() { Id = "existing2", Name = "Mode 2", Icon = "🔶", Actions = new List<ModeAction>() }
            });

            Assert.True(manager.IsIdTaken("existing1"));
            Assert.False(manager.IsIdTaken("new-id"));
            Assert.False(manager.IsIdTaken("existing1", excludingModeId: "existing1"));
        }

        [Fact]
        public void DeleteMode_ShouldHandleNonExistentMode()
        {
            var manager = CreateManager();
            manager.DeleteMode("nonexistent");
            _configMock.Verify(c => c.Save(It.IsAny<ModeConfig>()), Times.Never);
        }

        [Fact]
        public async Task DeleteMode_ShouldThrow_WhileModeIsActivating()
        {
            var started = new ManualResetEventSlim(false);
            var release = new ManualResetEventSlim(false);
            var mode = new ModeDefinition
            {
                Id = "work",
                Name = "Work",
                Actions = new List<ModeAction> { new() { Type = "SetVolume" } }
            };

            _executorMock.Setup(e => e.Execute(It.IsAny<ModeAction>()))
                .Returns(() =>
                {
                    started.Set();
                    release.Wait(TimeSpan.FromSeconds(5));
                    return new ActionExecutionResult("SetVolume", true, null, TimeSpan.FromMilliseconds(5));
                });

            var manager = CreateManager(new List<ModeDefinition> { mode });
            var activationTask = manager.ActivateModeAsync("work");
            Assert.True(started.Wait(TimeSpan.FromSeconds(2)));

            Assert.Throws<InvalidOperationException>(() => manager.DeleteMode("work"));
            _configMock.Verify(c => c.Save(It.IsAny<ModeConfig>()), Times.Never);

            release.Set();
            var report = await activationTask;

            Assert.True(report.AllSucceeded);
            Assert.Single(manager.Modes);
            Assert.Same(mode, manager.ActiveMode);
        }

        [Fact]
        public async Task AddOrUpdateMode_ShouldThrow_WhileModeIsActivating()
        {
            var started = new ManualResetEventSlim(false);
            var release = new ManualResetEventSlim(false);
            var originalMode = new ModeDefinition
            {
                Id = "work",
                Name = "Work",
                Actions = new List<ModeAction> { new() { Type = "SetVolume" } }
            };
            var editedMode = new ModeDefinition
            {
                Id = "work",
                Name = "Work Edited",
                Actions = new List<ModeAction> { new() { Type = "SetPowerPlan" } }
            };

            _executorMock.Setup(e => e.Execute(It.IsAny<ModeAction>()))
                .Returns(() =>
                {
                    started.Set();
                    release.Wait(TimeSpan.FromSeconds(5));
                    return new ActionExecutionResult("SetVolume", true, null, TimeSpan.FromMilliseconds(5));
                });

            var manager = CreateManager(new List<ModeDefinition> { originalMode });
            var activationTask = manager.ActivateModeAsync("work");
            Assert.True(started.Wait(TimeSpan.FromSeconds(2)));

            Assert.Throws<InvalidOperationException>(() => manager.AddOrUpdateMode(editedMode));
            _configMock.Verify(c => c.Save(It.IsAny<ModeConfig>()), Times.Never);

            release.Set();
            var report = await activationTask;

            Assert.True(report.AllSucceeded);
            Assert.Same(originalMode, manager.ActiveMode);
            Assert.Equal("Work", manager.Modes[0].Name);
        }

        [Fact]
        public void ActivateMode_ShouldAllowEditAndDelete_AndNormalActivation_AfterCompletion()
        {
            var mode = new ModeDefinition
            {
                Id = "focus",
                Name = "Focus",
                Actions = new List<ModeAction> { new() { Type = "SetVolume" } }
            };
            _executorMock.Setup(e => e.Execute(It.IsAny<ModeAction>()))
                .Returns(new ActionExecutionResult("SetVolume", true, null, TimeSpan.FromMilliseconds(2)));

            var manager = CreateManager(new List<ModeDefinition> { mode });
            var activeChangedSawUnlocked = false;
            manager.ActiveModeChanged += (_, _) =>
            {
                activeChangedSawUnlocked = manager.IsIdTaken("focus");
            };

            var firstReport = manager.ActivateMode("focus");
            Assert.True(firstReport.AllSucceeded);
            Assert.True(activeChangedSawUnlocked);

            var updated = new ModeDefinition
            {
                Id = "focus",
                Name = "Deep Focus",
                Actions = new List<ModeAction> { new() { Type = "SetVolume" } }
            };
            manager.AddOrUpdateMode(updated);
            Assert.Equal("Deep Focus", manager.ActiveMode?.Name);

            var secondReport = manager.ActivateMode("focus");
            Assert.True(secondReport.AllSucceeded);
            Assert.Same(updated, manager.ActiveMode);

            manager.DeleteMode("focus");
            Assert.Empty(manager.Modes);
            Assert.Null(manager.ActiveMode);
        }

        [Fact]
        public void ActivateMode_ShouldReleaseGuard_WhenExecutionThrows()
        {
            var mode = new ModeDefinition
            {
                Id = "flaky",
                Name = "Flaky",
                Actions = new List<ModeAction> { new() { Type = "SetVolume" } }
            };
            _executorMock.SetupSequence(e => e.Execute(It.IsAny<ModeAction>()))
                .Throws(new InvalidOperationException("unexpected executor crash"))
                .Returns(new ActionExecutionResult("SetVolume", true, null, TimeSpan.FromMilliseconds(2)));

            var manager = CreateManager(new List<ModeDefinition> { mode });

            Assert.Throws<InvalidOperationException>(() => manager.ActivateMode("flaky"));
            Assert.Null(manager.ActiveMode);

            // Guard must be released: editing and re-activating should both succeed.
            var updated = new ModeDefinition
            {
                Id = "flaky",
                Name = "Flaky Fixed",
                Actions = new List<ModeAction> { new() { Type = "SetVolume" } }
            };
            manager.AddOrUpdateMode(updated);

            var retryReport = manager.ActivateMode("flaky");
            Assert.True(retryReport.AllSucceeded);
            Assert.Same(updated, manager.ActiveMode);
        }

        [Fact]
        public async Task UnrelatedModes_CanBeEditedAndDeleted_WhileAnotherModeIsActivating()
        {
            var started = new ManualResetEventSlim(false);
            var release = new ManualResetEventSlim(false);
            var activatingMode = new ModeDefinition
            {
                Id = "work",
                Name = "Work",
                Actions = new List<ModeAction> { new() { Type = "SetVolume" } }
            };
            var editableMode = new ModeDefinition { Id = "study", Name = "Study" };
            var deletableMode = new ModeDefinition { Id = "gaming", Name = "Gaming" };

            _executorMock.Setup(e => e.Execute(It.IsAny<ModeAction>()))
                .Returns(() =>
                {
                    started.Set();
                    release.Wait(TimeSpan.FromSeconds(5));
                    return new ActionExecutionResult("SetVolume", true, null, TimeSpan.FromMilliseconds(5));
                });

            var manager = CreateManager(new List<ModeDefinition> { activatingMode, editableMode, deletableMode });
            var activationTask = manager.ActivateModeAsync("work");
            Assert.True(started.Wait(TimeSpan.FromSeconds(2)));

            var updatedStudy = new ModeDefinition { Id = "study", Name = "Deep Study" };
            manager.AddOrUpdateMode(updatedStudy);
            manager.DeleteMode("gaming");

            release.Set();
            var report = await activationTask;

            Assert.True(report.AllSucceeded);
            Assert.Same(activatingMode, manager.ActiveMode);
            Assert.Equal(2, manager.Modes.Count);
            Assert.Contains(manager.Modes, m => m.Id == "work");
            Assert.Contains(manager.Modes, m => m.Id == "study" && m.Name == "Deep Study");
            Assert.DoesNotContain(manager.Modes, m => m.Id == "gaming");
            _configMock.Verify(c => c.Save(It.IsAny<ModeConfig>()), Times.Exactly(2));
        }
    }
}
