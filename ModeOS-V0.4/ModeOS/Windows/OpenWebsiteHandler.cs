using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace ModeOS.Windows
{
    /// <summary>
    /// Opens a URL in the user's default Windows browser.
    /// Parameters: "url" (required) - an http/https URL.
    /// Uses Process.Start with UseShellExecute so Windows resolves the URL
    /// through whatever browser is registered as default - no third-party
    /// package or browser-specific logic needed, same pattern LaunchAppHandler
    /// already uses for opening arbitrary paths.
    /// </summary>
    public class OpenWebsiteHandler : IActionHandler
    {
        public string ActionType => "OpenWebsite";

        public void Execute(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("url", out var url) || string.IsNullOrWhiteSpace(url))
                throw new ArgumentException("OpenWebsite requires a 'url' parameter.");

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException($"OpenWebsite 'url' must be a valid http:// or https:// URL, got '{url}'.");

            var startInfo = new ProcessStartInfo
            {
                FileName = uri.ToString(),
                UseShellExecute = true
            };

            Process.Start(startInfo);
        }
    }
}
