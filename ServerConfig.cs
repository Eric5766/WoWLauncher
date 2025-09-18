using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Media;
using JsonIgnoreAttribute = Newtonsoft.Json.JsonIgnoreAttribute;

namespace WoWLauncher
{
    public class ServerConfig : INotifyPropertyChanged
    {
        private string _name;
        private string _gameDirectory;
        private string _executableName = "WoW.exe";
        private string _launchArgs = "";
        private string _realmlist;
        private string _customRealmlistPath;
        private bool _overrideRealmlistDetection;
        private string _detectedVersion = "Unknown";
        private string _detectionStatus = "Auto";
        private Brush _detectionStatusColor = Brushes.Green;
        private Brush _statusColor = Brushes.Gray;
        private string _statusTooltip = "Unknown";

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public string GameDirectory
        {
            get => _gameDirectory;
            set { _gameDirectory = value; OnPropertyChanged(); UpdateVersionInfo(); }
        }

        public string ExecutableName
        {
            get => _executableName;
            set { _executableName = value; OnPropertyChanged(); UpdateVersionInfo(); }
        }

        public string LaunchArgs
        {
            get => _launchArgs;
            set { _launchArgs = value; OnPropertyChanged(); }
        }

        public string Realmlist
        {
            get => _realmlist;
            set { _realmlist = value; OnPropertyChanged(); }
        }

        public string CustomRealmlistPath
        {
            get => _customRealmlistPath;
            set { _customRealmlistPath = value; OnPropertyChanged(); }
        }

        public bool OverrideRealmlistDetection
        {
            get => _overrideRealmlistDetection;
            set { _overrideRealmlistDetection = value; OnPropertyChanged(); UpdateDetectionStatus(); }
        }

        [JsonIgnore]
        public string DetectedVersion
        {
            get => _detectedVersion;
            private set { _detectedVersion = value; OnPropertyChanged(); }
        }

        [JsonIgnore]
        public string DetectionStatus
        {
            get => _detectionStatus;
            private set { _detectionStatus = value; OnPropertyChanged(); }
        }

        [JsonIgnore]
        public Brush DetectionStatusColor
        {
            get => _detectionStatusColor;
            private set { _detectionStatusColor = value; OnPropertyChanged(); }
        }

        [JsonIgnore]
        public Brush StatusColor
        {
            get => _statusColor;
            private set { _statusColor = value; OnPropertyChanged(); }
        }

        [JsonIgnore]
        public string StatusTooltip
        {
            get => _statusTooltip;
            private set { _statusTooltip = value; OnPropertyChanged(); }
        }

        public void UpdateVersionInfo()
        {
            try
            {
                if (string.IsNullOrEmpty(GameDirectory) || string.IsNullOrEmpty(ExecutableName))
                {
                    DetectedVersion = "Unknown";
                    UpdateDetectionStatus();
                    return;
                }

                string execPath = Path.Combine(GameDirectory, ExecutableName);
                if (!File.Exists(execPath))
                {
                    DetectedVersion = "File not found";
                    UpdateDetectionStatus();
                    return;
                }

                var versionInfo = FileVersionInfo.GetVersionInfo(execPath);
                DetectedVersion = versionInfo.FileVersion ?? "Unknown";
                UpdateDetectionStatus();
            }
            catch (Exception)
            {
                DetectedVersion = "Error";
                UpdateDetectionStatus();
            }
        }

        private void UpdateDetectionStatus()
        {
            if (OverrideRealmlistDetection)
            {
                DetectionStatus = "Override";
                DetectionStatusColor = Brushes.Orange;
            }
            else if (DetectedVersion == "Unknown" || DetectedVersion == "Error" || DetectedVersion == "File not found")
            {
                DetectionStatus = "Failed";
                DetectionStatusColor = Brushes.Red;
            }
            else
            {
                DetectionStatus = "Auto";
                DetectionStatusColor = Brushes.Green;
            }
        }

        public string GetRealmlistPath()
        {
            if (OverrideRealmlistDetection && !string.IsNullOrEmpty(CustomRealmlistPath))
            {
                return CustomRealmlistPath;
            }

            if (string.IsNullOrEmpty(GameDirectory) || DetectedVersion == "Unknown - Use realmlist override" || DetectedVersion == "Error")
            {
                return null;
            }

            try
            {
                var version = DetectedVersion;
                var match = Regex.Match(version, @"(\d+)[,.] (\d+)[,.] (\d+)[,.] (\d+)");
                if (!match.Success) return null;

                int buildNumber = int.Parse(match.Groups[4].Value);

                if (buildNumber < 9056)
                {
                    return Path.Combine(GameDirectory, "realmlist.wtf");
                }
                else
                {
                    string configPath = Path.Combine(GameDirectory, "WTF", "Config.wtf");
                    if (!File.Exists(configPath)) return null;

                    string configContent = File.ReadAllText(configPath);
                    var localeMatch = Regex.Match(configContent, @"SET locale ""([^""]+)""", RegexOptions.IgnoreCase);
 
                    string locale = localeMatch.Success ? localeMatch.Groups[1].Value : "enUS";
                    return Path.Combine(GameDirectory, "Data", locale, "realmlist.wtf");
                }
            }
            catch
            {
                return null;
            }
        }

        public bool WriteRealmlist()
        {
            try
            {
                string realmlistPath = GetRealmlistPath();
                if (string.IsNullOrEmpty(realmlistPath))
                {
                    return false;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(realmlistPath));
                File.WriteAllText(realmlistPath, $"set realmlist {Realmlist}");
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task CheckConnectivity()
        {
            try
            {
                if (string.IsNullOrEmpty(Realmlist))
                {
                    StatusColor = Brushes.Gray;
                    StatusTooltip = "No realmlist specified";
                    return;
                }

                string host = Realmlist.Split(':')[0];
                using (var ping = new Ping())
                {
                    var reply = await ping.SendPingAsync(host, 3000);
                    if (reply.Status == IPStatus.Success)
                    {
                        StatusColor = Brushes.LightGreen;
                        StatusTooltip = $"Online - {reply.RoundtripTime}ms";
                    }
                    else
                    {
                        StatusColor = Brushes.Red;
                        StatusTooltip = $"Offline - {reply.Status}";
                    }
                }
            }
            catch (Exception ex)
            {
                StatusColor = Brushes.Red;
                StatusTooltip = $"Error - {ex.Message}";
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}