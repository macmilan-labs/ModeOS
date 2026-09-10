using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using ModeOS.Models;
using ModeOS.Services;

namespace ModeOS.Configuration
{
    /// <summary>
    /// Reads and writes modes.json. This is the ONLY class that knows where
    /// the config file lives on disk - everything else just gets a ModeConfig object.
    ///
    /// The user's real config lives in %AppData%\ModeOS\modes.json so it survives
    /// app reinstalls/updates. On first run we copy the DefaultModes.json that
    /// ships next to the exe, so there's always something sensible to start from.
    /// </summary>
    public class ConfigurationService
    {
        private static readonly string ConfigDirectory =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ModeOS");

        private static readonly string ConfigFilePath = Path.Combine(ConfigDirectory, "modes.json");

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public ModeConfig Load()
        {
            try
            {
                EnsureConfigExists();
                var json = File.ReadAllText(ConfigFilePath);
                var config = JsonSerializer.Deserialize<ModeConfig>(json, JsonOptions);
                
                if (config == null)
                {
                    Logger.Log("WARNING: Config deserialized to null, falling back to default modes.");
                    return LoadDefaultConfig();
                }

                // Validate that modes list exists and has valid entries
                if (config.Modes == null)
                {
                    Logger.Log("WARNING: Config has null modes list, falling back to default modes.");
                    return LoadDefaultConfig();
                }

                // Clean up any null entries in modes list
                config.Modes = config.Modes.Where(m => m != null).ToList();
                
                return config;
            }
            catch (JsonException ex)
            {
                Logger.Log($"ERROR: Config JSON is corrupted: {ex.Message}. Creating backup and loading defaults.");
                BackupCorruptedConfig();
                return LoadDefaultConfig();
            }
            catch (Exception ex)
            {
                Logger.Log($"ERROR loading config: {ex.Message}. Falling back to default modes.");
                return LoadDefaultConfig();
            }
        }

        private ModeConfig LoadDefaultConfig()
        {
            try
            {
                var defaultConfigPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "DefaultModes.json");
                if (File.Exists(defaultConfigPath))
                {
                    var json = File.ReadAllText(defaultConfigPath);
                    var defaultConfig = JsonSerializer.Deserialize<ModeConfig>(json, JsonOptions);
                    if (defaultConfig?.Modes != null)
                    {
                        Logger.Log("Loaded default configuration successfully.");
                        return defaultConfig;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"ERROR loading default config: {ex.Message}");
            }

            // Last resort: create minimal config
            Logger.Log("Creating minimal fallback configuration.");
            return new ModeConfig();
        }

        private void BackupCorruptedConfig()
        {
            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    var backupPath = ConfigFilePath + $".corrupted.{DateTime.Now:yyyyMMdd-HHmmss}";
                    File.Copy(ConfigFilePath, backupPath);
                    Logger.Log($"Backed up corrupted config to: {backupPath}");
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"Failed to backup corrupted config: {ex.Message}");
            }
        }

        public void Save(ModeConfig config)
        {
            try
            {
                Directory.CreateDirectory(ConfigDirectory);
                var json = JsonSerializer.Serialize(config, JsonOptions);
                File.WriteAllText(ConfigFilePath, json);
            }
            catch (Exception ex)
            {
                Logger.Log($"ERROR saving config: {ex.Message}");
            }
        }

        public string GetConfigFilePath() => ConfigFilePath;

        private void EnsureConfigExists()
        {
            if (File.Exists(ConfigFilePath))
                return;

            Directory.CreateDirectory(ConfigDirectory);

            var defaultConfigPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "DefaultModes.json");

            if (File.Exists(defaultConfigPath))
            {
                File.Copy(defaultConfigPath, ConfigFilePath);
                Logger.Log($"Created default config at {ConfigFilePath}");
            }
            else
            {
                // Last-resort fallback if DefaultModes.json wasn't deployed for some reason.
                Save(new ModeConfig());
                Logger.Log("DefaultModes.json not found next to exe - created empty config instead.");
            }
        }
    }
}
