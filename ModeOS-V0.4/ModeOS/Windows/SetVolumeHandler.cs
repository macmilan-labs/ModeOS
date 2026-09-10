using System;
using System.Collections.Generic;
using System.Globalization;

namespace ModeOS.Windows
{
    /// <summary>
    /// Sets the Windows system (master) output volume to a percentage.
    /// Parameters: "volume" (required) - a whole number from 0 to 100.
    /// Uses the Windows Core Audio API via AudioEndpointVolume (see that file
    /// for the COM interop) - no third-party package needed.
    /// </summary>
    public class SetVolumeHandler : IActionHandler
    {
        public string ActionType => "SetVolume";

        public void Execute(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("volume", out var raw) || string.IsNullOrWhiteSpace(raw))
                throw new ArgumentException("SetVolume requires a 'volume' parameter.");

            if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var volume))
                throw new ArgumentException($"SetVolume 'volume' must be a whole number, got '{raw}'.");

            if (volume < 0 || volume > 100)
                throw new ArgumentOutOfRangeException(nameof(parameters), $"SetVolume 'volume' must be between 0 and 100, got {volume}.");

            AudioEndpointVolume.SetMasterVolumeScalar(volume / 100f);
        }
    }
}
