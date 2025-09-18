using System.IO;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace WoWLauncher
{
    public partial class ServerConfigDialog : Window
    {
        public ServerConfig ServerConfig { get; private set; }

        public ServerConfigDialog()
        {
            InitializeComponent();
            ServerConfig = new ServerConfig();
            SetupEventHandlers();
            UpdateDetectionLabels();
        }

        public ServerConfigDialog(ServerConfig config)
        {
            InitializeComponent();
            ServerConfig = new ServerConfig
            {
                Name = config.Name,
                GameDirectory = config.GameDirectory,
                ExecutableName = config.ExecutableName,
                LaunchArgs = config.LaunchArgs,
                Realmlist = config.Realmlist,
                CustomRealmlistPath = config.CustomRealmlistPath,
                OverrideRealmlistDetection = config.OverrideRealmlistDetection
            };

            LoadConfigToUI();
            SetupEventHandlers();
            UpdateDetectionLabels();
        }

        private void LoadConfigToUI()
        {
            NameTextBox.Text = ServerConfig.Name;
            DirectoryTextBox.Text = ServerConfig.GameDirectory;
            ExecutableTextBox.Text = ServerConfig.ExecutableName;
            RealmlistTextBox.Text = ServerConfig.Realmlist;
            LaunchArgsTextBox.Text = ServerConfig.LaunchArgs;
            OverrideCheckBox.IsChecked = ServerConfig.OverrideRealmlistDetection;
            CustomPathTextBox.Text = ServerConfig.CustomRealmlistPath;
        }

        private void SetupEventHandlers()
        {
            DirectoryTextBox.TextChanged += (s, e) => {
                ServerConfig.GameDirectory = DirectoryTextBox.Text;
                UpdateDetectionLabels();
            };

            ExecutableTextBox.TextChanged += (s, e) => {
                ServerConfig.ExecutableName = ExecutableTextBox.Text;
                UpdateDetectionLabels();
            };

            CustomPathTextBox.TextChanged += (s, e) => UpdateDetectionLabels();
        }

        private void UpdateDetectionLabels()
        {
            ServerConfig.UpdateVersionInfo();
            VersionLabel.Text = ServerConfig.DetectedVersion;

            if (ServerConfig.DetectedVersion == "Unknown" || ServerConfig.DetectedVersion == "Error" || ServerConfig.DetectedVersion == "File not found")
            {
                VersionLabel.Foreground = Brushes.Red;
            }
            else
            {
                VersionLabel.Foreground = Brushes.Green;
            }

            string realmlistPath = ServerConfig.GetRealmlistPath();
            if (OverrideCheckBox.IsChecked == true && !string.IsNullOrEmpty(CustomPathTextBox.Text))
            {
                RealmlistPathLabel.Text = CustomPathTextBox.Text;
                RealmlistPathLabel.Foreground = Brushes.Orange;
            }
            else if (!string.IsNullOrEmpty(realmlistPath))
            {
                RealmlistPathLabel.Text = realmlistPath;
                RealmlistPathLabel.Foreground = Brushes.Green;
            }
            else
            {
                RealmlistPathLabel.Text = "Not detected";
                RealmlistPathLabel.Foreground = Brushes.Red;
            }
        }

        private void BrowseDirectoryButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Executable Files (*.exe)|*.exe|All Files (*.*)|*.*",
                Title = "Select WoW Executable"
            };

            if (dialog.ShowDialog() == true)
            {
                DirectoryTextBox.Text = Path.GetDirectoryName(dialog.FileName);
                ExecutableTextBox.Text = Path.GetFileName(dialog.FileName);
            }
        }

        private void BrowseRealmlistButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "WTF Files (*.wtf)|*.wtf|All Files (*.*)|*.*",
                Title = "Select Realmlist File Location",
                FileName = "realmlist.wtf"
            };

            if (dialog.ShowDialog() == true)
            {
                CustomPathTextBox.Text = dialog.FileName;
            }
        }

        private void OverrideCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            OverridePanel.Visibility = Visibility.Visible;
            UpdateDetectionLabels();
        }

        private void OverrideCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            OverridePanel.Visibility = Visibility.Collapsed;
            UpdateDetectionLabels();
        }

        private void OKButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                MessageBox.Show("Please enter a server name.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(DirectoryTextBox.Text))
            {
                MessageBox.Show("Please select a game directory.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(RealmlistTextBox.Text))
            {
                MessageBox.Show("Please enter a realmlist.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string execPath = Path.Combine(DirectoryTextBox.Text, ExecutableTextBox.Text);
            if (!File.Exists(execPath))
            {
                var result = MessageBox.Show("The specified executable does not exist. Continue anyway?",
                    "File Not Found", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result == MessageBoxResult.No) return;
            }

            if (OverrideCheckBox.IsChecked == true && string.IsNullOrWhiteSpace(CustomPathTextBox.Text))
            {
                MessageBox.Show("Please specify a custom realmlist path when override is enabled.",
                    "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ServerConfig.Name = NameTextBox.Text.Trim();
            ServerConfig.GameDirectory = DirectoryTextBox.Text.Trim();
            ServerConfig.ExecutableName = ExecutableTextBox.Text.Trim();
            ServerConfig.LaunchArgs = LaunchArgsTextBox.Text.Trim();
            ServerConfig.Realmlist = RealmlistTextBox.Text.Trim();
            ServerConfig.OverrideRealmlistDetection = OverrideCheckBox.IsChecked == true;
            ServerConfig.CustomRealmlistPath = CustomPathTextBox.Text.Trim();

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}