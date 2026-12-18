using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OasisBot.Manager.Models;
using OasisBot.Manager.Services;

namespace OasisBot.Manager.Views
{
    public partial class GeneralPage : UserControl
    {
        public event Action<string, bool> OptionRequested;
        public event Action<string, decimal> NumberRequested;
        public event Action BrowseRequested;
        public event Action<string> PathRequested;
        public event Action<int> ClientTypeRequested;
        public event Action<string> ActionRequested;
        public event Action PendingRequested;
        public event Action OriginalRequested;

        private bool busy;
        private bool available;
        private bool updating;
        private GeneralSettings last;

        public GeneralPage(string profile)
        {
            InitializeComponent();
            ProfileLabel.Text = "Profile: " + profile;
            SetConnectionState(false, "CONNECTING", "Waiting for the General bridge…", false);
        }

        public void SetClientTypes(string[] clientTypes)
        {
            if (clientTypes == null || clientTypes.Length == 0) return;
            ClientType.ItemsSource = clientTypes;
            if (last != null && last.clientType >= 0 && last.clientType < clientTypes.Length)
                ClientType.SelectedIndex = last.clientType;
        }

        public void SetSettings(GeneralSettings settings)
        {
            if (settings == null)
            {
                available = false;
                last = null;
                ContentPanel.IsEnabled = false;
                ContentPanel.Opacity = 0.55;
                DisconnectedPanel.Visibility = Visibility.Visible;
                DisconnectedText.Text = "Install the matching full bot update, then reopen this profile. Manager-only updates require bridge protocol v12.";
                SessionText.Text = "Client state unavailable";
                SetConnectionState(false, "DISCONNECTED", "General bridge unavailable", true);
                UpdateActions();
                return;
            }

            bool firstConnection = !available;
            available = true;
            last = settings;
            DisconnectedPanel.Visibility = Visibility.Collapsed;
            ContentPanel.IsEnabled = !busy;
            ContentPanel.Opacity = busy ? 0.55 : 1.0;
            SetConnectionState(true, busy ? "SAVING" : "CONNECTED", busy ? "Applying changes…" : "Connected to this profile", false);

            if (!busy)
            {
                updating = true;
                try
                {
                    AutoLogin.IsChecked = settings.autoLogin;
                    StartBot.IsChecked = settings.startBot;
                    HideClient.IsChecked = settings.hideClient;
                    UseReturn.IsChecked = settings.useReturnScroll;
                    StayConnected.IsChecked = settings.stayConnected;
                    TrayMinimized.IsChecked = settings.trayMinimized;
                    AutoSelect.IsChecked = settings.autoSelect;
                    SelectFirst.IsChecked = settings.autoSelectFirst;
                    SelectHigher.IsChecked = settings.autoSelectHigher;
                    LoginDelayEnabled.IsChecked = settings.loginDelayEnabled;
                    WaitAfterDcEnabled.IsChecked = settings.waitAfterDcEnabled;
                    HidePending.IsChecked = settings.hidePending;
                    QueueLogs.IsChecked = settings.queueLogs;
                    QueueNotification.IsChecked = settings.queueNotification;

                    if (!SilkroadPath.IsKeyboardFocusWithin)
                        SilkroadPath.Text = settings.silkroadPath ?? string.Empty;
                    if (!LoginDelay.IsKeyboardFocusWithin)
                        LoginDelay.Text = settings.loginDelay.ToString(CultureInfo.InvariantCulture);
                    if (!WaitAfterDc.IsKeyboardFocusWithin)
                        WaitAfterDc.Text = settings.waitAfterDc.ToString(CultureInfo.InvariantCulture);
                    if (!QueueLeft.IsKeyboardFocusWithin)
                        QueueLeft.Text = settings.queueLeft.ToString(CultureInfo.InvariantCulture);
                    if (!ClientType.IsDropDownOpen && !ClientType.IsKeyboardFocusWithin && ClientType.ItemsSource != null)
                        ClientType.SelectedIndex = settings.clientType;
                }
                finally
                {
                    updating = false;
                }
            }

            SelectFirst.IsEnabled = !busy && settings.autoSelect;
            SelectHigher.IsEnabled = !busy && settings.autoSelect;
            PathStatus.Text = settings.pathValid ? "Executable found." : "Executable not found. Choose a valid sro_client.exe.";
            PathStatus.Foreground = settings.pathValid ? new SolidColorBrush(Color.FromRgb(0x8D, 0xD8, 0xB4)) : new SolidColorBrush(Color.FromRgb(0xFC, 0xA5, 0xA5));
            SessionText.Text = settings.clientless
                ? "Clientless mode"
                : settings.clientRunning
                    ? "Client running • " + (settings.clientVisible ? "visible" : "hidden")
                    : "Client stopped";
            VisibilityButton.Content = settings.clientVisible ? "Hide client" : "Show client";

            if (!string.IsNullOrWhiteSpace(settings.lastActionError))
                SetResult(settings.lastActionError, true);
            else if (firstConnection)
                SetResult("Connected. Changes are applied to this profile and saved by the original General handlers.");

            UpdateActions();
        }

        public void SetBusy(bool value)
        {
            busy = value;
            if (!value && available && last != null)
            {
                SetSettings(last);
                return;
            }
            if (available)
            {
                ContentPanel.IsEnabled = !value;
                ContentPanel.Opacity = value ? 0.55 : 1.0;
                SetConnectionState(true, value ? "SAVING" : "CONNECTED", value ? "Applying changes…" : "Connected to this profile", false);
            }
            UpdateActions();
        }

        public void SetResult(string value, bool isError = false)
        {
            Result.Text = value ?? string.Empty;
            Result.Foreground = new SolidColorBrush(isError ? Color.FromRgb(0xFC, 0xA5, 0xA5) : Color.FromRgb(0xAF, 0xC0, 0xD7));
        }

        private void SetConnectionState(bool connected, string label, string tooltip, bool error)
        {
            StateText.Text = label;
            StateBadge.ToolTip = tooltip;
            var background = connected ? Color.FromRgb(0x12, 0x30, 0x2C) : Color.FromRgb(0x2A, 0x18, 0x22);
            var foreground = connected ? Color.FromRgb(0x86, 0xEF, 0xAC) : Color.FromRgb(0xFC, 0xA5, 0xA5);
            StateBadge.Background = new SolidColorBrush(background);
            StateText.Foreground = new SolidColorBrush(foreground);
            StateDot.Fill = new SolidColorBrush(error ? Color.FromRgb(0xF8, 0x71, 0x71) : connected ? Color.FromRgb(0x2D, 0xD4, 0xBF) : Color.FromRgb(0x94, 0xA3, 0xB8));
        }

        private void UpdateActions()
        {
            bool enabled = available && !busy && last != null;
            StartClientButton.IsEnabled = enabled && !last.clientless && !last.clientRunning;
            StartClientlessButton.IsEnabled = enabled && !last.clientless && !last.clientRunning && last.autoLogin;
            StartClientlessButton.ToolTip = last != null && !last.autoLogin
                ? "Enable automated login and select a saved account in Original bot first."
                : "Start this profile without the game client.";
            KillClientButton.IsEnabled = enabled && last.clientRunning && !last.clientless;
            DisconnectButton.IsEnabled = enabled && last.clientless;
            GoClientlessButton.IsEnabled = enabled && last.clientRunning && !last.clientless;
            VisibilityButton.IsEnabled = enabled && last.clientRunning && !last.clientless;
            PendingButton.IsEnabled = enabled && last.pending;
        }

        private void Option_Click(object sender, RoutedEventArgs e)
        {
            if (updating || sender is not System.Windows.Controls.Primitives.ToggleButton box || box.Tag is not string name || !box.IsChecked.HasValue)
                return;
            OptionRequested?.Invoke(name, box.IsChecked.Value);
        }

        private void Number_Click(object sender, RoutedEventArgs e)
        {
            if (updating || sender is not FrameworkElement button || button.Tag is not string name)
                return;

            string text = name switch
            {
                "loginDelay" => LoginDelay.Text,
                "waitAfterDc" => WaitAfterDc.Text,
                "queueLeft" => QueueLeft.Text,
                _ => null
            };
            if (!GeneralInputValidator.TryParseWholeNumber(text, out var value))
            {
                SetResult("Enter a whole number within the displayed range.", true);
                return;
            }

            var error = GeneralInputValidator.ValidateNumber(name, value);
            if (error != null)
            {
                SetResult(error, true);
                return;
            }

            NumberRequested?.Invoke(name, value);
        }

        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            if (!updating && available && !busy)
                BrowseRequested?.Invoke();
        }

        private void ApplyPath_Click(object sender, RoutedEventArgs e)
        {
            if (!updating && available && !busy)
                PathRequested?.Invoke(SilkroadPath.Text.Trim());
        }

        private void ClientType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!updating && available && !busy && ClientType.SelectedIndex >= 0)
                ClientTypeRequested?.Invoke(ClientType.SelectedIndex);
        }

        private void Action_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement button && button.Tag is string action && available && !busy)
                ActionRequested?.Invoke(action);
        }

        private void Pending_Click(object sender, RoutedEventArgs e)
        {
            if (available && !busy)
                PendingRequested?.Invoke();
        }

        private void Original_Click(object sender, RoutedEventArgs e) => OriginalRequested?.Invoke();
    }
}
