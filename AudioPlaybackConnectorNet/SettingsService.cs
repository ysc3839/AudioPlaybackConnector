using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AudioPlaybackConnectorNet
{
    public class AppSettings
    {
        public bool ShouldReconnectOnStartup { get; set; } = false; // Default to false
        public List<string> LastConnectedDeviceIds { get; set; } = new List<string>();
    }

    public class SettingsService
    {
        private static readonly string ConfigFileName = "AudioPlaybackConnectorNet.settings.json";
        private static readonly string AppName = "AudioPlaybackConnectorNet";

        // Combine parts safely to form the path
        private static string GetConfigFilePath()
        {
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string appFolderPath = Path.Combine(appDataPath, AppName);
            return Path.Combine(appFolderPath, ConfigFileName);
        }

        private readonly string _configFilePath;

        public SettingsService()
        {
            _configFilePath = GetConfigFilePath();
        }

        public AppSettings LoadSettings()
        {
            try
            {
                if (File.Exists(_configFilePath))
                {
                    string json = File.ReadAllText(_configFilePath);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json);
                    return settings ?? new AppSettings();
                }
            }
            catch (Exception ex)
            {
                // Log error (e.g., Console.Error.WriteLine or a proper logging mechanism)
                Console.Error.WriteLine($"Error loading settings from {_configFilePath}: {ex.Message}");
            }
            return new AppSettings(); // Return default settings if file doesn't exist or error occurs
        }

        public void SaveSettings(AppSettings settings)
        {
            try
            {
                string appFolderPath = Path.GetDirectoryName(_configFilePath);
                if (appFolderPath != null && !Directory.Exists(appFolderPath))
                {
                    Directory.CreateDirectory(appFolderPath);
                }

                string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_configFilePath, json);
            }
            catch (Exception ex)
            {
                // Log error
                Console.Error.WriteLine($"Error saving settings to {_configFilePath}: {ex.Message}");
            }
        }
    }
}
