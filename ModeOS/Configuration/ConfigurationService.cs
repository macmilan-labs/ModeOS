using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using ModeOS.Models;
using ModeOS.Services;

namespace ModeOS.Configuration
{
    /// <summary>
    /// Reads and writes modes.json atomically. This is the ONLY class that knows
    /// how the config file is stored on disk - everything else works with ModeConfig.
    ///
    /// By default, the user's config lives in %AppData%\ModeOS\modes.json. Tests
    /// can pass an isolated directory and logger through the constructor without
    /// mutating static state.
    /// </summary>
    public class ConfigurationService : IConfigurationService
    {
        private readonly string _configDirectory;
        private readonly string _configFilePath;
        private readonly string _defaultConfigPath;
        private readonly IAppLogger _logger;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public ConfigurationService(
            string? configDirectory = null,
            IAppLogger? logger = null,
            string? defaultConfigPath = null)
        {
            _configDirectory = string.IsNullOrWhiteSpace(configDirectory)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ModeOS")
                : configDirectory;
            _configFilePath = Path.Combine(_configDirectory, "modes.json");
            _defaultConfigPath = string.IsNullOrWhiteSpace(defaultConfigPath)
                ? Path.Combine(AppContext.BaseDirectory, "Configuration", "DefaultModes.json")
                : defaultConfigPath;
            _logger = logger ?? Logger.Default;
        }

        public ModeConfig Load()
        {
            try
            {
                EnsureConfigExists();
                var json = File.ReadAllText(_configFilePath);
                var config = JsonSerializer.Deserialize<ModeConfig>(json, JsonOptions);

                if (config == null)
                {
                    _logger.Log("WARNING: Config deserialized to null, falling back to default modes.");
                    return LoadDefaultConfig();
                }

                if (config.Modes == null)
                {
                    _logger.Log("WARNING: Config has null modes list, falling back to default modes.");
                    return LoadDefaultConfig();
                }

                if (config.SchemaVersion <= 0)
                    config.SchemaVersion = ModeConfig.CurrentSchemaVersion;

                config.Modes = config.Modes.Where(m => m != null).ToList();
                return config;
            }
            catch (JsonException ex)
            {
                _logger.Log($"ERROR: Config JSON is corrupted: {ex.Message}. Creating backup and loading defaults.");
                BackupCorruptedConfig();
                return LoadDefaultConfig();
            }
            catch (Exception ex)
            {
                _logger.Log($"ERROR loading config: {ex.Message}. Falling back to default modes.");
                return LoadDefaultConfig();
            }
        }

        /// <summary>
        /// Writes configuration atomically via a temporary file in the same directory.
        /// Logs and rethrows on failure so callers never report a failed save as success.
        /// </summary>
        public void Save(ModeConfig config)
        {
            ArgumentNullException.ThrowIfNull(config);

            if (config.SchemaVersion <= 0)
                config.SchemaVersion = ModeConfig.CurrentSchemaVersion;

            string? tempFilePath = null;
            try
            {
                Directory.CreateDirectory(_configDirectory);
                var json = JsonSerializer.Serialize(config, JsonOptions);

                tempFilePath = Path.Combine(_configDirectory, $".modes.{Environment.ProcessId}.{Guid.NewGuid():N}.tmp");
                File.WriteAllText(tempFilePath, json);
                File.Move(tempFilePath, _configFilePath, overwrite: true);
                tempFilePath = null;
            }
            catch (Exception ex)
            {
                _logger.Log($"ERROR saving config: {ex.Message}");
                throw;
            }
            finally
            {
                if (tempFilePath != null && File.Exists(tempFilePath))
                {
                    try { File.Delete(tempFilePath); } catch { }
                }
            }
        }

        public string GetConfigFilePath() => _configFilePath;

        private ModeConfig LoadDefaultConfig()
        {
            try
            {
                if (File.Exists(_defaultConfigPath))
                {
                    var json = File.ReadAllText(_defaultConfigPath);
                    var defaultConfig = JsonSerializer.Deserialize<ModeConfig>(json, JsonOptions);
                    if (defaultConfig?.Modes != null)
                    {
                        if (defaultConfig.SchemaVersion <= 0)
                            defaultConfig.SchemaVersion = ModeConfig.CurrentSchemaVersion;

                        _logger.Log("Loaded default configuration successfully.");
                        return defaultConfig;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Log($"ERROR loading default config: {ex.Message}");
            }

            _logger.Log("Creating minimal fallback configuration.");
            return new ModeConfig();
        }

        private void BackupCorruptedConfig()
        {
            try
            {
                if (File.Exists(_configFilePath))
                {
                    var backupPath = _configFilePath + $".corrupted.{DateTime.Now:yyyyMMdd-HHmmss}";
                    File.Copy(_configFilePath, backupPath, overwrite: true);
                    _logger.Log($"Backed up corrupted config to: {backupPath}");
                }
            }
            catch (Exception ex)
            {
                _logger.Log($"Failed to backup corrupted config: {ex.Message}");
            }
        }

        private void EnsureConfigExists()
        {
            if (File.Exists(_configFilePath))
                return;

            Directory.CreateDirectory(_configDirectory);

            if (File.Exists(_defaultConfigPath))
            {
                File.Copy(_defaultConfigPath, _configFilePath);
                _logger.Log($"Created default config at {_configFilePath}");
            }
            else
            {
                Save(new ModeConfig());
                _logger.Log("DefaultModes.json not found next to exe - created empty config instead.");
            }
        }
    }
}
