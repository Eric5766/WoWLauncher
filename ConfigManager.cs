using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace WoWLauncher
{
    public class ConfigManager
    {
        private readonly string _configPath;

        public ConfigManager()
        {
            _configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "servers.json");
        }

        public List<ServerConfig> LoadServers()
        {
            if (!File.Exists(_configPath))
            {
                return new List<ServerConfig>();
            }

            try
            {
                string json = File.ReadAllText(_configPath);
                return JsonConvert.DeserializeObject<List<ServerConfig>>(json) ?? new List<ServerConfig>();
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to load configuration: {ex.Message}", ex);
            }
        }

        public void SaveServers(IEnumerable<ServerConfig> servers)
        {
            try
            {
                string json = JsonConvert.SerializeObject(servers, Formatting.Indented);
                File.WriteAllText(_configPath, json);
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to save configuration: {ex.Message}", ex);
            }
        }
    }
}