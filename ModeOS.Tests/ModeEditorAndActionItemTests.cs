using System;
using System.Collections.Generic;
using System.IO;
using ModeOS.Configuration;
using ModeOS.Models;
using ModeOS.Services;
using ModeOS.ViewModels;
using ModeOS.Windows;
using Moq;
using Xunit;

namespace ModeOS.Tests
{
    public class ModeEditorAndActionItemTests
    {
        [Fact]
        public void Clone_ShouldCreateIndependentCopy()
        {
            var original = new ActionEditorItem("OpenWebsite")
            {
                WebsiteUrl = "https://example.com",
                Volume = 42
            };

            var clone = original.Clone();
            clone.WebsiteUrl = "https://changed.example";
            clone.Volume = 90;

            Assert.Equal("https://example.com", original.WebsiteUrl);
            Assert.Equal(42, original.Volume);
        }

        [Fact]
        public void FromModeAction_And_ToModeAction_ShouldRoundTripSetVolumeAndOpenWebsite()
        {
            var volumeAction = new ModeAction
            {
                Type = "SetVolume",
                Parameters = new Dictionary<string, string> { ["volume"] = "72" }
            };
            var volumeRoundTrip = ActionEditorItem.FromModeAction(volumeAction).ToModeAction();
            Assert.Equal("72", volumeRoundTrip.Parameters["volume"]);

            var websiteAction = new ModeAction
            {
                Type = "OpenWebsite",
                Parameters = new Dictionary<string, string> { ["url"] = "https://github.com/macmilan-labs/ModeOS" }
            };
            var websiteRoundTrip = ActionEditorItem.FromModeAction(websiteAction).ToModeAction();
            Assert.Equal("https://github.com/macmilan-labs/ModeOS", websiteRoundTrip.Parameters["url"]);
        }

        [Fact]
        public void Validate_ShouldRejectInvalidInputs()
        {
            Assert.NotNull(new ActionEditorItem("SetPowerPlan") { PowerPlanName = "" }.Validate());
            Assert.NotNull(new ActionEditorItem("CloseApp") { ProcessName = "  " }.Validate());
            Assert.NotNull(new ActionEditorItem("SetVolume") { Volume = 120 }.Validate());
            Assert.NotNull(new ActionEditorItem("OpenWebsite") { WebsiteUrl = "ftp://example.com" }.Validate());
            Assert.Null(new ActionEditorItem("OpenWebsite") { WebsiteUrl = "https://example.com" }.Validate());
        }

        [Fact]
        public void Save_ShouldSurfacePersistenceFailure_WithoutClosingEditor()
        {
            var configMock = new Mock<IConfigurationService>();
            configMock.Setup(c => c.Load()).Returns(new ModeConfig());
            configMock.Setup(c => c.Save(It.IsAny<ModeConfig>())).Throws(new IOException("read-only disk"));

            var manager = new ModeManager(configMock.Object, new Mock<IActionExecutor>().Object, new Mock<IAppLogger>().Object);
            manager.LoadModes();

            var vm = new ModeEditorViewModel(manager, null)
            {
                Name = "Focus",
                Icon = "🎯"
            };
            vm.Actions.Add(new ActionEditorItem("SetPowerPlan") { PowerPlanName = "Balanced" });

            bool? closedWith = null;
            vm.RequestClose += saved => closedWith = saved;

            vm.SaveCommand.Execute(null);

            Assert.Null(closedWith);
            Assert.True(vm.HasValidationMessage);
            Assert.Contains("read-only disk", vm.ValidationMessage);
        }

        [Fact]
        public void MoveAction_ShouldReorderItems()
        {
            var configMock = new Mock<IConfigurationService>();
            configMock.Setup(c => c.Load()).Returns(new ModeConfig());
            var manager = new ModeManager(configMock.Object, new Mock<IActionExecutor>().Object, new Mock<IAppLogger>().Object);

            var vm = new ModeEditorViewModel(manager, null);
            var first = new ActionEditorItem("SetPowerPlan");
            var second = new ActionEditorItem("SetVolume");
            vm.Actions.Add(first);
            vm.Actions.Add(second);

            vm.MoveActionDownCommand.Execute(first);

            Assert.Same(second, vm.Actions[0]);
            Assert.Same(first, vm.Actions[1]);
        }
    }
}
