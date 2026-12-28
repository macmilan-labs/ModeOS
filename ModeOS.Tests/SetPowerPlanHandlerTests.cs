using System;
using System.Collections.Generic;
using ModeOS.Windows;
using Xunit;

namespace ModeOS.Tests
{
    public class SetPowerPlanHandlerTests
    {
        private const string SampleListOutput = """
            Existing Power Schemes (* Active)
            -----------------------------------
            Power Scheme GUID: 381b4222-f694-41f0-9685-ff5bb260df2e  (Balanced)
            Power Scheme GUID: 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c  (High performance) *
            Power Scheme GUID: 11111111-2222-3333-4444-555555555555  (Gaming (Max))
            """;

        private sealed class FakePowerCfgRunner : IPowerCfgRunner
        {
            private readonly Func<IReadOnlyList<string>, TimeSpan, PowerCfgResult> _handler;
            public List<string[]> Calls { get; } = new();

            public FakePowerCfgRunner(Func<IReadOnlyList<string>, TimeSpan, PowerCfgResult> handler)
            {
                _handler = handler;
            }

            public PowerCfgResult Run(IReadOnlyList<string> arguments, TimeSpan timeout)
            {
                var copy = new string[arguments.Count];
                for (var i = 0; i < arguments.Count; i++)
                    copy[i] = arguments[i];
                Calls.Add(copy);
                return _handler(arguments, timeout);
            }
        }

        [Theory]
        [InlineData("High performance", "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c")]
        [InlineData("balanced", "381b4222-f694-41f0-9685-ff5bb260df2e")]
        [InlineData("POWER SAVER", "a1841308-3541-4fab-bc81-f71556f20b4a")]
        public void Execute_ShouldActivateBuiltInPlanByGuid_WithoutQueryingList(string name, string expectedGuid)
        {
            var runner = new FakePowerCfgRunner((_, _) => new PowerCfgResult(0, "", ""));

            var handler = new SetPowerPlanHandler(runner);
            handler.Execute(new Dictionary<string, string> { ["planName"] = name });

            Assert.Single(runner.Calls);
            Assert.Equal(new[] { "/setactive", expectedGuid }, runner.Calls[0]);
        }

        [Fact]
        public void Execute_ShouldNormalizeDirectGuidInput_AndActivateWithoutQueryingList()
        {
            var expectedGuid = "11111111-2222-3333-4444-555555555555";
            var runner = new FakePowerCfgRunner((_, _) => new PowerCfgResult(0, "", ""));

            var handler = new SetPowerPlanHandler(runner);
            handler.Execute(new Dictionary<string, string> { ["planName"] = "{11111111-2222-3333-4444-555555555555}".ToUpperInvariant() });

            Assert.Single(runner.Calls);
            Assert.Equal(new[] { "/setactive", expectedGuid }, runner.Calls[0]);
        }

        [Fact]
        public void Execute_ShouldResolveCustomDisplayNameWithParentheses_AndActivateByGuid()
        {
            var expectedGuid = "11111111-2222-3333-4444-555555555555";
            var runner = new FakePowerCfgRunner((args, _) =>
                args[0] == "/list"
                    ? new PowerCfgResult(0, SampleListOutput, "")
                    : new PowerCfgResult(0, "", ""));

            var handler = new SetPowerPlanHandler(runner);
            handler.Execute(new Dictionary<string, string> { ["planName"] = "gaming (max)" });

            Assert.Equal(2, runner.Calls.Count);
            Assert.Equal(new[] { "/list" }, runner.Calls[0]);
            Assert.Equal(new[] { "/setactive", expectedGuid }, runner.Calls[1]);
        }

        [Fact]
        public void Execute_ShouldThrow_WhenCustomPlanNotFound()
        {
            var runner = new FakePowerCfgRunner((_, _) => new PowerCfgResult(0, SampleListOutput, ""));

            var handler = new SetPowerPlanHandler(runner);
            var ex = Assert.Throws<InvalidOperationException>(() =>
                handler.Execute(new Dictionary<string, string> { ["planName"] = "Does Not Exist" }));

            Assert.Contains("Does Not Exist", ex.Message);
            Assert.Single(runner.Calls);
            Assert.Equal(new[] { "/list" }, runner.Calls[0]);
        }

        [Fact]
        public void Execute_ShouldThrow_WhenListOutputIsMalformed()
        {
            var runner = new FakePowerCfgRunner((_, _) => new PowerCfgResult(0, "unexpected garbage output\nno guids here", ""));

            var handler = new SetPowerPlanHandler(runner);
            Assert.Throws<InvalidOperationException>(() =>
                handler.Execute(new Dictionary<string, string> { ["planName"] = "Custom" }));

            Assert.Single(runner.Calls);
            Assert.Equal(new[] { "/list" }, runner.Calls[0]);
        }

        [Fact]
        public void Execute_ShouldThrow_WhenListCommandFails()
        {
            var runner = new FakePowerCfgRunner((_, _) => new PowerCfgResult(1, "", "access denied"));

            var handler = new SetPowerPlanHandler(runner);
            var ex = Assert.Throws<InvalidOperationException>(() =>
                handler.Execute(new Dictionary<string, string> { ["planName"] = "Custom" }));

            Assert.Contains("access denied", ex.Message);
            Assert.Single(runner.Calls);
            Assert.Equal(new[] { "/list" }, runner.Calls[0]);
        }

        [Fact]
        public void Execute_ShouldThrow_WhenSetActiveFails()
        {
            var runner = new FakePowerCfgRunner((_, _) => new PowerCfgResult(1, "", "Invalid Parameters"));

            var handler = new SetPowerPlanHandler(runner);
            var ex = Assert.Throws<InvalidOperationException>(() =>
                handler.Execute(new Dictionary<string, string> { ["planName"] = "Balanced" }));

            Assert.Contains("Invalid Parameters", ex.Message);
        }

        [Fact]
        public void Execute_ShouldPropagateTimeout_AndStartFailure()
        {
            var timeoutRunner = new FakePowerCfgRunner((_, _) => throw new TimeoutException("powercfg.exe timed out"));
            Assert.Throws<TimeoutException>(() =>
                new SetPowerPlanHandler(timeoutRunner).Execute(new Dictionary<string, string> { ["planName"] = "Balanced" }));

            var startFailRunner = new FakePowerCfgRunner((_, _) => throw new InvalidOperationException("Failed to start powercfg.exe"));
            Assert.Throws<InvalidOperationException>(() =>
                new SetPowerPlanHandler(startFailRunner).Execute(new Dictionary<string, string> { ["planName"] = "Balanced" }));
        }

        [Fact]
        public void TerminateTimedOutProcess_ShouldCancelReads_AndReportTerminated_WhenKillSucceeds()
        {
            var outputCancelled = false;
            var errorCancelled = false;
            var killed = false;

            var (outcome, error) = DefaultPowerCfgRunner.TerminateTimedOutProcess(
                isExited: () => false,
                kill: () => killed = true,
                waitForExit: _ => true,
                cancelOutputRead: () => outputCancelled = true,
                cancelErrorRead: () => errorCancelled = true,
                killWaitTimeoutMs: 2000);

            Assert.True(outputCancelled);
            Assert.True(errorCancelled);
            Assert.True(killed);
            Assert.Equal(ProcessTerminationOutcome.Terminated, outcome);
            Assert.Null(error);

            var ex = DefaultPowerCfgRunner.CreateTimeoutException(new[] { "/setactive", "guid" }, TimeSpan.FromSeconds(5), outcome, error);
            Assert.Contains("terminated", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Null(ex.InnerException);
        }

        [Fact]
        public void TerminateTimedOutProcess_ShouldReportStillRunning_WhenWaitExpires()
        {
            var (outcome, error) = DefaultPowerCfgRunner.TerminateTimedOutProcess(
                isExited: () => false,
                kill: () => { },
                waitForExit: _ => false,
                cancelOutputRead: () => throw new InvalidOperationException("already closed"),
                cancelErrorRead: () => { },
                killWaitTimeoutMs: 2000);

            Assert.Equal(ProcessTerminationOutcome.StillRunning, outcome);
            Assert.Null(error);

            var ex = DefaultPowerCfgRunner.CreateTimeoutException(new[] { "/setactive", "guid" }, TimeSpan.FromSeconds(5), outcome, error);
            Assert.Contains("still running", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Null(ex.InnerException);
        }

        [Fact]
        public void TerminateTimedOutProcess_ShouldReportTerminationFailed_AndPreserveInnerError_WhenKillThrows()
        {
            var killError = new System.ComponentModel.Win32Exception(5, "Access is denied");

            var (outcome, error) = DefaultPowerCfgRunner.TerminateTimedOutProcess(
                isExited: () => false,
                kill: () => throw killError,
                waitForExit: _ => true,
                cancelOutputRead: () => { },
                cancelErrorRead: () => { },
                killWaitTimeoutMs: 2000);

            Assert.Equal(ProcessTerminationOutcome.TerminationFailed, outcome);
            Assert.Same(killError, error);

            var ex = DefaultPowerCfgRunner.CreateTimeoutException(new[] { "/setactive", "guid" }, TimeSpan.FromSeconds(5), outcome, error);
            Assert.Contains("Failed to terminate", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Access is denied", ex.Message);
            Assert.Same(killError, ex.InnerException);
        }

        [Fact]
        public void TerminateTimedOutProcess_ShouldReportTerminated_WhenProcessExitsConcurrentlyDuringKill()
        {
            var checks = 0;
            var (outcome, error) = DefaultPowerCfgRunner.TerminateTimedOutProcess(
                isExited: () => ++checks > 1,
                kill: () => throw new InvalidOperationException("Process has exited"),
                waitForExit: _ => true,
                cancelOutputRead: () => { },
                cancelErrorRead: () => { },
                killWaitTimeoutMs: 2000);

            Assert.Equal(ProcessTerminationOutcome.Terminated, outcome);
            Assert.Null(error);
        }
    }
}
