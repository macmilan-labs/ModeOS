using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace ModeOS.Windows
{
    internal sealed record PowerCfgResult(int ExitCode, string StandardOutput, string StandardError);

    internal interface IPowerCfgRunner
    {
        PowerCfgResult Run(IReadOnlyList<string> arguments, TimeSpan timeout);
    }

    internal enum ProcessTerminationOutcome
    {
        Terminated,
        StillRunning,
        TerminationFailed
    }

    internal sealed class DefaultPowerCfgRunner : IPowerCfgRunner
    {
        internal const int KillWaitTimeoutMs = 2000;

        public PowerCfgResult Run(IReadOnlyList<string> arguments, TimeSpan timeout)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            foreach (var arg in arguments)
                startInfo.ArgumentList.Add(arg);

            Process? process;
            try
            {
                process = Process.Start(startInfo);
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                throw new InvalidOperationException($"Failed to start powercfg.exe: {ex.Message}", ex);
            }

            if (process == null)
                throw new InvalidOperationException("Failed to start powercfg.exe.");

            using (process)
            {
                var outputBuffer = new StringBuilder();
                var errorBuffer = new StringBuilder();
                var outputLock = new object();
                var errorLock = new object();

                process.OutputDataReceived += (_, e) =>
                {
                    if (e.Data == null)
                        return;
                    lock (outputLock)
                        outputBuffer.AppendLine(e.Data);
                };

                process.ErrorDataReceived += (_, e) =>
                {
                    if (e.Data == null)
                        return;
                    lock (errorLock)
                        errorBuffer.AppendLine(e.Data);
                };

                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                var timeoutMs = (int)Math.Max(1, timeout.TotalMilliseconds);
                if (!process.WaitForExit(timeoutMs))
                {
                    var (outcome, terminationError) = TerminateTimedOutProcess(
                        () => process.HasExited,
                        () => process.Kill(),
                        ms => process.WaitForExit(ms),
                        () => process.CancelOutputRead(),
                        () => process.CancelErrorRead(),
                        KillWaitTimeoutMs);

                    throw CreateTimeoutException(arguments, timeout, outcome, terminationError);
                }

                // Wait without timeout so async stdout/stderr callbacks finish draining.
                process.WaitForExit();

                string stdOut;
                string stdErr;
                lock (outputLock)
                    stdOut = outputBuffer.ToString();
                lock (errorLock)
                    stdErr = errorBuffer.ToString();

                return new PowerCfgResult(process.ExitCode, stdOut, stdErr);
            }
        }

        internal static (ProcessTerminationOutcome Outcome, Exception? Error) TerminateTimedOutProcess(
            Func<bool> isExited,
            Action kill,
            Func<int, bool> waitForExit,
            Action cancelOutputRead,
            Action cancelErrorRead,
            int killWaitTimeoutMs)
        {
            SafeCancelRead(cancelOutputRead);
            SafeCancelRead(cancelErrorRead);

            try
            {
                if (isExited())
                    return (ProcessTerminationOutcome.Terminated, null);
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                return (ProcessTerminationOutcome.TerminationFailed, ex);
            }

            try
            {
                kill();
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                try
                {
                    if (isExited())
                        return (ProcessTerminationOutcome.Terminated, null);
                }
                catch
                {
                    // Preserve the original kill failure when exit state cannot be confirmed.
                }

                return (ProcessTerminationOutcome.TerminationFailed, ex);
            }

            try
            {
                return waitForExit(killWaitTimeoutMs)
                    ? (ProcessTerminationOutcome.Terminated, null)
                    : (ProcessTerminationOutcome.StillRunning, null);
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                return (ProcessTerminationOutcome.TerminationFailed, ex);
            }
        }

        internal static TimeoutException CreateTimeoutException(
            IReadOnlyList<string> arguments,
            TimeSpan timeout,
            ProcessTerminationOutcome outcome,
            Exception? terminationError)
        {
            var baseMessage = $"powercfg.exe timed out after {timeout.TotalSeconds:0.#}s while running '{string.Join(" ", arguments)}'.";

            return outcome switch
            {
                ProcessTerminationOutcome.Terminated =>
                    new TimeoutException($"{baseMessage} The process was terminated."),
                ProcessTerminationOutcome.StillRunning =>
                    new TimeoutException($"{baseMessage} Termination was attempted, but the process was still running after waiting {KillWaitTimeoutMs} ms."),
                ProcessTerminationOutcome.TerminationFailed =>
                    new TimeoutException($"{baseMessage} Failed to terminate the process: {terminationError?.Message}", terminationError),
                _ => new TimeoutException(baseMessage)
            };
        }

        private static void SafeCancelRead(Action cancelRead)
        {
            try
            {
                cancelRead();
            }
            catch (InvalidOperationException)
            {
                // Async reads were not started or have already completed.
            }
        }
    }

    /// <summary>
    /// Switches the active Windows power plan using powercfg.exe (the standard
    /// supported way to do this without P/Invoke).
    /// Parameters: "planName" (required) - one of the built-in names below,
    /// a power scheme GUID, or a custom power-plan display name resolved via
    /// "powercfg /list". Always activates by resolved GUID.
    /// </summary>
    public class SetPowerPlanHandler : IActionHandler
    {
        public string ActionType => "SetPowerPlan";

        private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(5);

        private static readonly Dictionary<string, string> BuiltInPlans = new(StringComparer.OrdinalIgnoreCase)
        {
            { "High performance", "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c" },
            { "Balanced", "381b4222-f694-41f0-9685-ff5bb260df2e" },
            { "Power saver", "a1841308-3541-4fab-bc81-f71556f20b4a" }
        };

        // Matches e.g. "Power Scheme GUID: 381b4222-...  (Balanced)" or localized equivalents,
        // including custom display names containing parentheses and optional trailing "*".
        private static readonly Regex PowerSchemeLineRegex = new(
            @"([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\s+\((.+)\)\s*\*?\s*$",
            RegexOptions.Compiled);

        private readonly IPowerCfgRunner _runner;

        public SetPowerPlanHandler()
            : this(new DefaultPowerCfgRunner())
        {
        }

        internal SetPowerPlanHandler(IPowerCfgRunner runner)
        {
            _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        public void Execute(Dictionary<string, string> parameters)
        {
            if (parameters == null || !parameters.TryGetValue("planName", out var rawPlanName) || string.IsNullOrWhiteSpace(rawPlanName))
                throw new ArgumentException("SetPowerPlan requires a 'planName' parameter.");

            var planName = rawPlanName.Trim();
            if (HasUnsafeCharacters(planName))
                throw new ArgumentException($"SetPowerPlan 'planName' contains invalid characters: '{planName}'.");

            var resolvedGuid = ResolvePlanGuid(planName);

            var setResult = _runner.Run(new[] { "/setactive", resolvedGuid }, CommandTimeout);
            if (setResult.ExitCode != 0)
            {
                var detail = string.IsNullOrWhiteSpace(setResult.StandardError)
                    ? ""
                    : $" ({setResult.StandardError.Trim()})";
                throw new InvalidOperationException(
                    $"powercfg exited with code {setResult.ExitCode} while activating power plan '{planName}' ({resolvedGuid}){detail}.");
            }
        }

        private string ResolvePlanGuid(string planName)
        {
            if (BuiltInPlans.TryGetValue(planName, out var knownGuid))
                return knownGuid;

            if (Guid.TryParse(planName, out var parsedGuid))
                return parsedGuid.ToString("D");

            var listResult = _runner.Run(new[] { "/list" }, CommandTimeout);
            if (listResult.ExitCode != 0)
            {
                var detail = string.IsNullOrWhiteSpace(listResult.StandardError)
                    ? ""
                    : $" ({listResult.StandardError.Trim()})";
                throw new InvalidOperationException(
                    $"Failed to query Windows power plans (powercfg /list exited with code {listResult.ExitCode}){detail}.");
            }

            if (TryFindPlanGuid(listResult.StandardOutput, planName, out var matchedGuid))
                return matchedGuid;

            throw new InvalidOperationException(
                $"Power plan '{planName}' was not found. Use a built-in name, an existing plan display name, or a valid power scheme GUID.");
        }

        internal static bool TryFindPlanGuid(string listOutput, string requestedName, out string guid)
        {
            guid = "";
            if (string.IsNullOrWhiteSpace(listOutput) || string.IsNullOrWhiteSpace(requestedName))
                return false;

            var lines = listOutput.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                var match = PowerSchemeLineRegex.Match(line);
                if (!match.Success)
                    continue;

                var candidateName = match.Groups[2].Value.Trim();
                if (!string.Equals(candidateName, requestedName, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (Guid.TryParse(match.Groups[1].Value, out var parsed))
                {
                    guid = parsed.ToString("D");
                    return true;
                }
            }

            return false;
        }

        private static bool HasUnsafeCharacters(string value)
        {
            foreach (var c in value)
            {
                if (char.IsControl(c) || c == '"' || c == '\'')
                    return true;
            }
            return false;
        }
    }
}
