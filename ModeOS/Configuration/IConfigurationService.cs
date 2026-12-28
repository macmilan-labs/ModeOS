using ModeOS.Models;

namespace ModeOS.Configuration
{
    /// <summary>
    /// Abstraction for loading and persisting ModeOS configuration.
    /// </summary>
    public interface IConfigurationService
    {
        ModeConfig Load();
        void Save(ModeConfig config);
        string GetConfigFilePath();
    }
}
