using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using ModeOS.Models;

namespace ModeOS.ViewModels
{
    /// <summary>
    /// Editable, bindable wrapper around a single ModeAction for use inside
    /// the Mode Editor. Knows about the SAME three action types the existing
    /// Windows/ handlers support - it doesn't add any new execution logic,
    /// it just builds a ModeAction with the right Type/Parameters shape.
    /// </summary>
    public class ActionEditorItem : INotifyPropertyChanged
    {
        public static readonly string[] AvailableTypes = { "SetPowerPlan", "LaunchApp", "CloseApp", "SetVolume", "SetWallpaper", "OpenWebsite" };
        public static readonly string[] PowerPlanOptions = { "High performance", "Balanced", "Power saver" };

        private string _actionType;
        public string ActionType
        {
            get => _actionType;
            set
            {
                _actionType = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SummaryText));
                OnPropertyChanged(nameof(TypeIcon));
                OnPropertyChanged(nameof(TypeLabel));
                OnPropertyChanged(nameof(DetailText));
                OnPropertyChanged(nameof(IsPowerPlan));
                OnPropertyChanged(nameof(IsLaunchApp));
                OnPropertyChanged(nameof(IsCloseApp));
                OnPropertyChanged(nameof(IsSetVolume));
                OnPropertyChanged(nameof(IsSetWallpaper));
                OnPropertyChanged(nameof(IsOpenWebsite));
            }
        }

        // Used by the editor XAML to show only the fields relevant to the selected type.
        public bool IsPowerPlan => ActionType == "SetPowerPlan";
        public bool IsLaunchApp => ActionType == "LaunchApp";
        public bool IsCloseApp => ActionType == "CloseApp";
        public bool IsSetVolume => ActionType == "SetVolume";
        public bool IsSetWallpaper => ActionType == "SetWallpaper";
        public bool IsOpenWebsite => ActionType == "OpenWebsite";

        /// <summary>Glyph shown next to the action row / in the config dialog title.</summary>
        public string TypeIcon => ActionType switch
        {
            "SetPowerPlan" => "⚡",
            "LaunchApp" => "🚀",
            "CloseApp" => "🛑",
            "SetVolume" => "🔊",
            "SetWallpaper" => "🖼",
            "OpenWebsite" => "🌐",
            _ => "•"
        };

        /// <summary>Human label for the action type, e.g. "SET POWER PLAN".</summary>
        public string TypeLabel => ActionType switch
        {
            "SetPowerPlan" => "Set Power Plan",
            "LaunchApp" => "Launch Application",
            "CloseApp" => "Close Application",
            "SetVolume" => "Set Volume",
            "SetWallpaper" => "Set Wallpaper",
            "OpenWebsite" => "Open Website",
            _ => ActionType
        };

        /// <summary>Short secondary line describing the configured parameters, e.g. "High performance".</summary>
        public string DetailText => ActionType switch
        {
            "SetPowerPlan" => PowerPlanName,
            "LaunchApp" => string.IsNullOrWhiteSpace(AppPath) ? "No application selected" : System.IO.Path.GetFileName(AppPath),
            "CloseApp" => string.IsNullOrWhiteSpace(ProcessName) ? "No process set" : ProcessName,
            "SetVolume" => $"{Volume}%",
            "SetWallpaper" => string.IsNullOrWhiteSpace(WallpaperPath) ? "No image selected" : System.IO.Path.GetFileName(WallpaperPath),
            "OpenWebsite" => string.IsNullOrWhiteSpace(WebsiteUrl) ? "No URL set" : GetDisplayHost(WebsiteUrl),
            _ => ""
        };

        /// <summary>Instance accessor for XAML binding (XAML can't bind directly to a static field).</summary>
        public string[] PowerPlanOptionsList => PowerPlanOptions;

        /// <summary>Instance accessor for the available action types, for the type picker in the config dialog.</summary>
        public string[] AvailableActionTypesList => AvailableTypes;

        // Backing fields for the three supported action types.
        // Only the ones relevant to the current ActionType are shown/used in the UI.
        private string _powerPlanName = "High performance";
        public string PowerPlanName
        {
            get => _powerPlanName;
            set { _powerPlanName = value; OnPropertyChanged(); OnPropertyChanged(nameof(SummaryText)); OnPropertyChanged(nameof(DetailText)); }
        }

        private string _appPath = "";
        public string AppPath
        {
            get => _appPath;
            set { _appPath = value; OnPropertyChanged(); OnPropertyChanged(nameof(SummaryText)); OnPropertyChanged(nameof(DetailText)); }
        }

        private string _appArguments = "";
        public string AppArguments
        {
            get => _appArguments;
            set { _appArguments = value; OnPropertyChanged(); }
        }

        private string _processName = "";
        public string ProcessName
        {
            get => _processName;
            set { _processName = value; OnPropertyChanged(); OnPropertyChanged(nameof(SummaryText)); OnPropertyChanged(nameof(DetailText)); }
        }

        private int _volume = 50;
        public int Volume
        {
            get => _volume;
            set { _volume = value; OnPropertyChanged(); OnPropertyChanged(nameof(SummaryText)); OnPropertyChanged(nameof(DetailText)); }
        }

        private string _wallpaperPath = "";
        public string WallpaperPath
        {
            get => _wallpaperPath;
            set { _wallpaperPath = value; OnPropertyChanged(); OnPropertyChanged(nameof(SummaryText)); OnPropertyChanged(nameof(DetailText)); }
        }

        private string _websiteUrl = "";
        public string WebsiteUrl
        {
            get => _websiteUrl;
            set { _websiteUrl = value; OnPropertyChanged(); OnPropertyChanged(nameof(SummaryText)); OnPropertyChanged(nameof(DetailText)); }
        }

        /// <summary>Shows just the host for display (e.g. "youtube.com"), falling back to the raw text if it isn't a parseable URL yet.</summary>
        private static string GetDisplayHost(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host : url;

        /// <summary>Human-readable one-liner shown in the action list, e.g. "⚡ Set Power Plan: High performance".</summary>
        public string SummaryText => ActionType switch
        {
            "SetPowerPlan" => $"⚡ Set Power Plan: {PowerPlanName}",
            "LaunchApp" => $"🚀 Launch: {(string.IsNullOrWhiteSpace(AppPath) ? "(no path set)" : System.IO.Path.GetFileName(AppPath))}",
            "CloseApp" => $"🛑 Close: {(string.IsNullOrWhiteSpace(ProcessName) ? "(no process set)" : ProcessName)}",
            "SetVolume" => $"🔊 Set Volume: {Volume}%",
            "SetWallpaper" => $"🖼 Set Wallpaper: {(string.IsNullOrWhiteSpace(WallpaperPath) ? "(no image set)" : System.IO.Path.GetFileName(WallpaperPath))}",
            "OpenWebsite" => $"🌐 Open Website: {(string.IsNullOrWhiteSpace(WebsiteUrl) ? "(no URL set)" : GetDisplayHost(WebsiteUrl))}",
            _ => ActionType
        };

        public ActionEditorItem(string actionType = "SetPowerPlan")
        {
            _actionType = actionType;
        }

        /// <summary>Builds an ActionEditorItem from an existing ModeAction (used when opening the editor to Edit a mode).</summary>
        public static ActionEditorItem FromModeAction(ModeAction action)
        {
            var item = new ActionEditorItem(action.Type);
            switch (action.Type)
            {
                case "SetPowerPlan":
                    if (action.Parameters.TryGetValue("planName", out var plan))
                        item.PowerPlanName = plan;
                    break;
                case "LaunchApp":
                    if (action.Parameters.TryGetValue("path", out var path))
                        item.AppPath = path;
                    if (action.Parameters.TryGetValue("arguments", out var args))
                        item.AppArguments = args;
                    break;
                case "CloseApp":
                    if (action.Parameters.TryGetValue("processName", out var proc))
                        item.ProcessName = proc;
                    break;
                case "SetVolume":
                    if (action.Parameters.TryGetValue("volume", out var vol) && int.TryParse(vol, out var volInt))
                        item.Volume = Math.Clamp(volInt, 0, 100);
                    break;
                case "SetWallpaper":
                    if (action.Parameters.TryGetValue("path", out var wallpaperPath))
                        item.WallpaperPath = wallpaperPath;
                    break;
                case "OpenWebsite":
                    if (action.Parameters.TryGetValue("url", out var url))
                        item.WebsiteUrl = url;
                    break;
            }
            return item;
        }

        /// <summary>Converts this editor item back into a ModeAction ready to persist/execute.</summary>
        public ModeAction ToModeAction()
        {
            var action = new ModeAction { Type = ActionType };

            switch (ActionType)
            {
                case "SetPowerPlan":
                    action.Parameters["planName"] = PowerPlanName;
                    break;
                case "LaunchApp":
                    action.Parameters["path"] = AppPath;
                    if (!string.IsNullOrWhiteSpace(AppArguments))
                        action.Parameters["arguments"] = AppArguments;
                    break;
                case "CloseApp":
                    action.Parameters["processName"] = ProcessName;
                    break;
                case "SetVolume":
                    action.Parameters["volume"] = Volume.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case "SetWallpaper":
                    action.Parameters["path"] = WallpaperPath;
                    break;
                case "OpenWebsite":
                    action.Parameters["url"] = WebsiteUrl;
                    break;
            }

            return action;
        }

        /// <summary>Returns an error message if this action isn't valid to save, or null if it's fine.</summary>
        public string? Validate() => ActionType switch
        {
            "SetPowerPlan" => string.IsNullOrWhiteSpace(PowerPlanName) ? "Power plan name can't be empty." : null,
            "LaunchApp" => string.IsNullOrWhiteSpace(AppPath)
                ? "Application path can't be empty."
                : (!System.IO.File.Exists(AppPath) ? $"Application file not found: '{AppPath}'." : null),
            "CloseApp" => string.IsNullOrWhiteSpace(ProcessName) ? "Process name can't be empty." : null,
            "SetVolume" => (Volume < 0 || Volume > 100) ? "Volume must be between 0 and 100." : null,
            "SetWallpaper" => string.IsNullOrWhiteSpace(WallpaperPath)
                ? "Wallpaper image path can't be empty."
                : (!System.IO.File.Exists(WallpaperPath) ? $"Image file not found: '{WallpaperPath}'." : null),
            "OpenWebsite" => string.IsNullOrWhiteSpace(WebsiteUrl)
                ? "Website URL can't be empty."
                : (!IsValidHttpUrl(WebsiteUrl) ? "Enter a valid http:// or https:// URL." : null),
            _ => $"Unknown action type '{ActionType}'."
        };

        private static bool IsValidHttpUrl(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        /// <summary>
        /// Creates an independent copy of this item. Used by the Action Config
        /// dialog when editing an existing action, so Cancel never mutates the
        /// original that's still shown in the mode editor's action list.
        /// </summary>
        public ActionEditorItem Clone()
        {
            return new ActionEditorItem(ActionType)
            {
                PowerPlanName = PowerPlanName,
                AppPath = AppPath,
                AppArguments = AppArguments,
                ProcessName = ProcessName,
                Volume = Volume,
                WallpaperPath = WallpaperPath,
                WebsiteUrl = WebsiteUrl
            };
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
