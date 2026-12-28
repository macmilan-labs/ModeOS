using System;
using System.Collections.Generic;
using ModeOS.Models;
using ModeOS.Services;
using ModeOS.Windows;
using Moq;
using Xunit;

namespace ModeOS.Tests
{
    public class ActionExecutorTests
    {
        [Fact]
        public void DefaultExecutor_ShouldRegisterAllSixStandardHandlers()
        {
            var logger = new Mock<IAppLogger>().Object;
            var executor = new ActionExecutor(logger);

            Assert.Contains("LaunchApp", executor.RegisteredActionTypes);
            Assert.Contains("CloseApp", executor.RegisteredActionTypes);
            Assert.Contains("SetPowerPlan", executor.RegisteredActionTypes);
            Assert.Contains("SetVolume", executor.RegisteredActionTypes);
            Assert.Contains("SetWallpaper", executor.RegisteredActionTypes);
            Assert.Contains("OpenWebsite", executor.RegisteredActionTypes);
        }

        [Fact]
        public void Execute_ShouldReturnFailure_ForUnknownActionType()
        {
            var logger = new Mock<IAppLogger>().Object;
            var executor = new ActionExecutor(logger);

            var result = executor.Execute(new ModeAction { Type = "UnknownAction" });

            Assert.False(result.Succeeded);
            Assert.Contains("UnknownAction", result.ErrorMessage);
        }

        [Fact]
        public void Execute_ShouldCaptureHandlerException_AsFailureResult()
        {
            var logger = new Mock<IAppLogger>().Object;
            var handler = new Mock<IActionHandler>();
            handler.SetupGet(h => h.ActionType).Returns("FailAction");
            handler.Setup(h => h.Execute(It.IsAny<Dictionary<string, string>>()))
                .Throws(new InvalidOperationException("handler boom"));

            var executor = new ActionExecutor(logger, new[] { handler.Object });
            var result = executor.Execute(new ModeAction { Type = "FailAction" });

            Assert.False(result.Succeeded);
            Assert.Equal("handler boom", result.ErrorMessage);
        }

        [Fact]
        public void Execute_ShouldReturnSuccess_WhenHandlerCompletes()
        {
            var logger = new Mock<IAppLogger>().Object;
            var handler = new Mock<IActionHandler>();
            handler.SetupGet(h => h.ActionType).Returns("OkAction");

            var executor = new ActionExecutor(logger, new[] { handler.Object });
            var result = executor.Execute(new ModeAction { Type = "OkAction" });

            Assert.True(result.Succeeded);
            Assert.Null(result.ErrorMessage);
            Assert.True(result.Duration >= TimeSpan.Zero);
        }
    }
}
