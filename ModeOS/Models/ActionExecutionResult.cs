using System;
using System.Collections.Generic;
using System.Linq;

namespace ModeOS.Models
{
    /// <summary>
    /// Structured outcome of executing a single ModeAction.
    /// </summary>
    public sealed record ActionExecutionResult(
        string ActionType,
        bool Succeeded,
        string? ErrorMessage,
        TimeSpan Duration);

    /// <summary>
    /// Aggregated outcome of activating a mode.
    /// </summary>
    public sealed class ModeExecutionReport
    {
        public string ModeId { get; }
        public string ModeName { get; }
        public bool WasFound { get; }
        public bool WasSkippedAsBusy { get; }
        public IReadOnlyList<ActionExecutionResult> Results { get; }

        public int SucceededCount => Results.Count(r => r.Succeeded);
        public int FailedCount => Results.Count(r => !r.Succeeded);
        public bool AllSucceeded => WasFound && !WasSkippedAsBusy && FailedCount == 0;
        public bool HasAnyFailure => FailedCount > 0;
        public bool ShouldMarkActive => WasFound && !WasSkippedAsBusy && (Results.Count == 0 || SucceededCount > 0);

        public ModeExecutionReport(
            string modeId,
            string modeName,
            IReadOnlyList<ActionExecutionResult> results,
            bool wasFound = true,
            bool wasSkippedAsBusy = false)
        {
            ModeId = modeId;
            ModeName = modeName;
            Results = results;
            WasFound = wasFound;
            WasSkippedAsBusy = wasSkippedAsBusy;
        }

        public static ModeExecutionReport NotFound(string modeId) =>
            new(modeId, modeId, Array.Empty<ActionExecutionResult>(), wasFound: false);

        public static ModeExecutionReport Busy(string modeId) =>
            new(modeId, modeId, Array.Empty<ActionExecutionResult>(), wasFound: true, wasSkippedAsBusy: true);
    }
}
