using System.Collections.Generic;
using System.IO;
using System.Linq;
using ModeOS.Models;

namespace ModeOS.Converters
{
    /// <summary>
    /// Turns a ModeAction (or a list of them) into short human-readable text
    /// for display on mode cards and the active-mode banner. This is display
    /// formatting only - it doesn't read or change any persisted data.
    /// </summary>
    public static class ActionDescriptionHelper
    {
        public static string Describe(ModeAction action)
        {
            return action.Type switch
            {
                "SetPowerPlan" => $"Power: {GetParam(action, "planName", "?")}",
                "LaunchApp" => $"Launch {FileName(GetParam(action, "path", "?"), "app")}",
                "CloseApp" => $"Close {GetParam(action, "processName", "?")}",
                "SetVolume" => $"Volume: {GetParam(action, "volume", "?")}%",
                "SetWallpaper" => $"Wallpaper: {FileName(GetParam(action, "path", "?"), "image")}",
                "OpenWebsite" => $"Open {DisplayHost(GetParam(action, "url", "?"))}",
                _ => action.Type
            };
        }

        /// <summary>One-line summary of a mode's actions, e.g. "Launch Steam.exe • Power: High performance".</summary>
        public static string Summarize(IEnumerable<ModeAction> actions)
        {
            var descriptions = actions.Select(Describe).ToList();
            if (descriptions.Count == 0)
                return "No actions configured";

            return string.Join("  •  ", descriptions);
        }

        private static string GetParam(ModeAction action, string key, string fallback) =>
            action.Parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : fallback;

        private static string FileName(string path, string fallback)
        {
            if (string.IsNullOrWhiteSpace(path) || path == "?")
                return fallback;
            try { return Path.GetFileName(path); }
            catch { return path; }
        }

        private static string DisplayHost(string url) =>
            System.Uri.TryCreate(url, System.UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Host)
                ? uri.Host
                : url;
    }
}
