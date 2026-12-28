using System.Collections.Generic;
using ModeOS.Converters;
using ModeOS.Models;
using Xunit;

namespace ModeOS.Tests
{
    public class ActionDescriptionHelperTests
    {
        [Fact]
        public void Describe_ShouldFormatAllSupportedActionTypes()
        {
            Assert.Equal("Power: High performance", ActionDescriptionHelper.Describe(new ModeAction
            {
                Type = "SetPowerPlan",
                Parameters = new Dictionary<string, string> { ["planName"] = "High performance" }
            }));

            Assert.Equal("Launch notepad.exe", ActionDescriptionHelper.Describe(new ModeAction
            {
                Type = "LaunchApp",
                Parameters = new Dictionary<string, string> { ["path"] = @"C:\Windows\System32\notepad.exe" }
            }));

            Assert.Equal("Close chrome", ActionDescriptionHelper.Describe(new ModeAction
            {
                Type = "CloseApp",
                Parameters = new Dictionary<string, string> { ["processName"] = "chrome" }
            }));

            Assert.Equal("Volume: 40%", ActionDescriptionHelper.Describe(new ModeAction
            {
                Type = "SetVolume",
                Parameters = new Dictionary<string, string> { ["volume"] = "40" }
            }));

            Assert.Equal("Wallpaper: desert.png", ActionDescriptionHelper.Describe(new ModeAction
            {
                Type = "SetWallpaper",
                Parameters = new Dictionary<string, string> { ["path"] = @"C:\Users\Test\Pictures\desert.png" }
            }));

            Assert.Equal("Open github.com", ActionDescriptionHelper.Describe(new ModeAction
            {
                Type = "OpenWebsite",
                Parameters = new Dictionary<string, string> { ["url"] = "https://github.com/macmilan-labs/ModeOS" }
            }));
        }

        [Fact]
        public void Describe_ShouldUseClearFallbacks_WhenParametersAreMissing()
        {
            Assert.Equal("Launch app", ActionDescriptionHelper.Describe(new ModeAction { Type = "LaunchApp" }));
            Assert.Equal("Wallpaper: image", ActionDescriptionHelper.Describe(new ModeAction { Type = "SetWallpaper" }));
            Assert.Equal("Volume: ?%", ActionDescriptionHelper.Describe(new ModeAction { Type = "SetVolume" }));
            Assert.Equal("Open ?", ActionDescriptionHelper.Describe(new ModeAction { Type = "OpenWebsite" }));
            Assert.Equal("Open not-a-url", ActionDescriptionHelper.Describe(new ModeAction
            {
                Type = "OpenWebsite",
                Parameters = new Dictionary<string, string> { ["url"] = "not-a-url" }
            }));
        }

        [Fact]
        public void Summarize_ShouldHandleEmptyAndMultipleActions()
        {
            Assert.Equal("No actions configured", ActionDescriptionHelper.Summarize(new List<ModeAction>()));

            var summary = ActionDescriptionHelper.Summarize(new[]
            {
                new ModeAction
                {
                    Type = "SetVolume",
                    Parameters = new Dictionary<string, string> { ["volume"] = "25" }
                },
                new ModeAction
                {
                    Type = "OpenWebsite",
                    Parameters = new Dictionary<string, string> { ["url"] = "https://example.com/docs" }
                }
            });

            Assert.Equal("Volume: 25%  •  Open example.com", summary);
        }
    }
}
