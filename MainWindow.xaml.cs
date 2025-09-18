using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;

namespace WoWLauncher
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private ObservableCollection<ServerConfig> _servers;
        private ConfigManager _configManager;
        private DispatcherTimer _connectivityTimer;
        private NotifyIcon _trayIcon;

        public MainWindow()
        {
            InitializeComponent();
            _servers = new ObservableCollection<ServerConfig>();
            _configManager = new ConfigManager();
            ServersGrid.ItemsSource = _servers;

            LoadConfiguration();
            SetupTrayIcon();
            StartConnectivityCheck();
        }

        private void LoadConfiguration()
        {
            try
            {
                var servers = _configManager.LoadServers();
                _servers.Clear();
                foreach (var server in servers)
                {
                    _servers.Add(server);
                }
                UpdateServerVersions();
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error loading configuration: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void UpdateServerVersions()
        {
            foreach (var server in _servers)
            {
                await Task.Run(() => server.UpdateVersionInfo());
            }
        }

        private void SetupTrayIcon()
        {
            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = System.Drawing.SystemIcons.Application;
            _trayIcon.Text = "WoW Server Launcher";
            _trayIcon.Visible = false;

            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add("Open", null, (s, e) => {
                Show();
                WindowState = WindowState.Normal;
                _trayIcon.Visible = false;
            });
            contextMenu.Items.Add("Exit", null, (s, e) => System.Windows.Application.Current.Shutdown());
            _trayIcon.ContextMenuStrip = contextMenu;

            _trayIcon.DoubleClick += (s, e) => {
                Show();
                WindowState = WindowState.Normal;
                _trayIcon.Visible = false;
            };
        }

        private void StartConnectivityCheck()
        {
            _connectivityTimer = new DispatcherTimer();
            _connectivityTimer.Interval = TimeSpan.FromSeconds(30);
            _connectivityTimer.Tick += async (s, e) => await CheckConnectivity();
            _connectivityTimer.Start();

            Task.Run(async () => await CheckConnectivity());
        }

        private async Task CheckConnectivity()
        {
            foreach (var server in _servers)
            {
                await Task.Run(() => server.CheckConnectivity());
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ServerConfigDialog();
            if (dialog.ShowDialog() == true)
            {
                _servers.Add(dialog.ServerConfig);
                SaveConfiguration();
                // Check connectivity immediately for the new server
                Task.Run(async () => await dialog.ServerConfig.CheckConnectivity());
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (ServersGrid.SelectedItem is ServerConfig selected)
            {
                var dialog = new ServerConfigDialog(selected);
                if (dialog.ShowDialog() == true)
                {
                    var index = _servers.IndexOf(selected);
                    _servers[index] = dialog.ServerConfig;
                    SaveConfiguration();
                    // Check connectivity immediately for the updated server
                    Task.Run(async () => await dialog.ServerConfig.CheckConnectivity());
                }
            }
            else
            {
                System.Windows.MessageBox.Show("Please select a server to edit.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void RemoveButton_Click(object sender, RoutedEventArgs e)
        {
            if (ServersGrid.SelectedItem is ServerConfig selected)
            {
                if (System.Windows.MessageBox.Show($"Remove server '{selected.Name}'?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    _servers.Remove(selected);
                    SaveConfiguration();
                }
            }
            else
            {
                System.Windows.MessageBox.Show("Please select a server to remove.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void LaunchButton_Click(object sender, RoutedEventArgs e)
        {
            if (ServersGrid.SelectedItem is ServerConfig selected)
            {
                try
                {
                    StatusText.Text = "Launching...";

                    if (!selected.WriteRealmlist())
                    {
                        System.Windows.MessageBox.Show("Failed to write realmlist file.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        StatusText.Text = "Ready";
                        return;
                    }

                    var startInfo = new ProcessStartInfo
                    {
                        FileName = Path.Combine(selected.GameDirectory, selected.ExecutableName),
                        Arguments = selected.LaunchArgs,
                        WorkingDirectory = selected.GameDirectory
                    };

                    Process.Start(startInfo);

                    if (MinimizeToTrayCheck.IsChecked == true)
                    {
                        Hide();
                        _trayIcon.Visible = true;
                        _trayIcon.ShowBalloonTip(2000, "WoW Launcher", $"Launched {selected.Name}", ToolTipIcon.Info);
                    }

                    StatusText.Text = $"Launched {selected.Name}";
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"Error launching game: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    StatusText.Text = "Ready";
                }
            }
            else
            {
                System.Windows.MessageBox.Show("Please select a server to launch.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void SaveConfiguration()
        {
            try
            {
                _configManager.SaveServers(_servers);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error saving configuration: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            _trayIcon?.Dispose();
            _connectivityTimer?.Stop();
            base.OnClosing(e);
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}