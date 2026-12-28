using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using ModeOS.Windows;
using Xunit;

namespace ModeOS.Tests
{
    /// <summary>
    /// Tests for security validations and boundary checks in action handlers.
    /// </summary>
    public class SecurityTests
    {
        [Fact]
        public void LaunchAppHandler_ShouldRejectInvalidPaths()
        {
            var handler = new LaunchAppHandler();
            var parameters = new Dictionary<string, string>
            {
                ["path"] = "../../../../windows/system32/cmd.exe"
            };

            Assert.Throws<SecurityException>(() => handler.Execute(parameters));
        }

        [Fact]
        public void LaunchAppHandler_ShouldRejectNonexistentFiles()
        {
            var handler = new LaunchAppHandler();
            var parameters = new Dictionary<string, string>
            {
                ["path"] = "C:\\NonexistentFile.exe"
            };

            Assert.Throws<SecurityException>(() => handler.Execute(parameters));
        }

        [Fact]
        public void LaunchAppHandler_ShouldRejectNonExecutableFiles_EvenInSystemDir()
        {
            var nonExePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "drivers", "etc", "hosts");
            if (File.Exists(nonExePath))
                Assert.False(LaunchAppHandler.TryResolveValidExecutablePath(nonExePath, out _));
        }

        [Fact]
        public void SetWallpaperHandler_ShouldRejectInvalidPaths()
        {
            var handler = new SetWallpaperHandler();
            var parameters = new Dictionary<string, string>
            {
                ["path"] = "../../../../windows/system32/shell32.dll"
            };

            Assert.Throws<SecurityException>(() => handler.Execute(parameters));
        }

        [Fact]
        public void SetWallpaperHandler_ShouldRejectNonImageFiles()
        {
            var handler = new SetWallpaperHandler();
            var parameters = new Dictionary<string, string>
            {
                ["path"] = "C:\\Windows\\System32\\notepad.exe"
            };

            Assert.Throws<SecurityException>(() => handler.Execute(parameters));
        }

        [Theory]
        [InlineData("csrss")]
        [InlineData("csrss.exe")]
        [InlineData("  winlogon  ")]
        [InlineData("explorer")]
        [InlineData("svchost")]
        [InlineData("fontdrvhost")]
        public void CloseAppHandler_ShouldRejectProtectedProcesses(string processName)
        {
            var handler = new CloseAppHandler();
            var parameters = new Dictionary<string, string>
            {
                ["processName"] = processName
            };

            Assert.Throws<SecurityException>(() => handler.Execute(parameters));
        }

        [Fact]
        public void SetPowerPlanHandler_ShouldRejectQuotesAndControlCharacters()
        {
            var handler = new SetPowerPlanHandler();

            Assert.Throws<ArgumentException>(() => handler.Execute(new Dictionary<string, string>
            {
                ["planName"] = "Balanced\" /delete foo"
            }));

            Assert.Throws<ArgumentException>(() => handler.Execute(new Dictionary<string, string>
            {
                ["planName"] = "Balanced\n/list"
            }));
        }

        [Fact]
        public void OpenWebsiteHandler_ShouldRejectInvalidUrls()
        {
            var handler = new OpenWebsiteHandler();
            var parameters = new Dictionary<string, string>
            {
                ["url"] = "javascript:alert('xss')"
            };

            Assert.Throws<ArgumentException>(() => handler.Execute(parameters));
        }

        [Fact]
        public void OpenWebsiteHandler_ShouldRejectFileUrls()
        {
            var handler = new OpenWebsiteHandler();
            var parameters = new Dictionary<string, string>
            {
                ["url"] = "file:///C:/windows/system32/cmd.exe"
            };

            Assert.Throws<ArgumentException>(() => handler.Execute(parameters));
        }
    }
}
