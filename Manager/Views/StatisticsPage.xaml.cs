using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OasisBot.Manager.Models;

namespace OasisBot.Manager.Views
{
    public partial class StatisticsPage : UserControl
    {
        private readonly string profile;
        private StatisticsSettings last;
        private bool available;
        private bool busy;
        private bool hydrating;
        private bool initialized;

        public event Action<string, bool> OptionRequested;
        public event Action<string, string> ResetRequested;
        public event Action RefreshRequested;
        public event Action OriginalRequested;

        public StatisticsPage(string profile)
        {
            InitializeComponent();
            this.profile = profile;
            ProfileText.Text = profile;
            SetSettings(null);
            initialized = true;
        }

        public void SetSettings(StatisticsSettings value)
        {
            last = value;
            available = value != null;
            ContentGrid.IsEnabled = available && !busy && (value?.profileLoaded ?? false);
            ContentGrid.Opacity = !available ? 0.45 : busy ? 0.72 : value.profileLoaded ? 1.0 : 0.55;
            if (value == null)
            {
                StatisticsGrid.ItemsSource = Array.Empty<StatisticInfo>();
                StatisticsGrid.SelectedItem = null;
                CharacterText.Text = "—";
                SessionText.Text = "No active tracking session";
                ActiveText.Text = "0";
                BottingTimeText.Text = "—";
                BotStateText.Text = "—";
                StatisticsStatus.Text = "Statistics bridge unavailable.";
                ResetSelectedButton.IsEnabled = false;
                SetConnectionState(false, false, "DISCONNECTED", "Statistics bridge unavailable for this profile.");
                return;
            }

            hydrating = true;
            try
            {
                SPPerHourCheck.IsChecked = value.SPPerHour;
                ItemsPerHourCheck.IsChecked = value.ItemsPerHour;
                KillsPerHourCheck.IsChecked = value.KillsPerHour;
                GoldPerHourCheck.IsChecked = value.GoldPerHour;
                EXPPerHourCheck.IsChecked = value.EXPPerHour;
                SPGainedCheck.IsChecked = value.SPGained;
                ItemsPickedCheck.IsChecked = value.ItemsPicked;
                LevelUpsCheck.IsChecked = value.LevelUps;
                KillsCheck.IsChecked = value.Kills;
                GoldGainedCheck.IsChecked = value.GoldGained;
                EXPGainedCheck.IsChecked = value.EXPGained;
                DeathsCheck.IsChecked = value.Deaths;
                BottingTimeCheck.IsChecked = value.BottingTime;
            }
            finally
            {
                hydrating = false;
            }

            var all = value.statistics ?? Array.Empty<StatisticInfo>();
            var selectedName = (StatisticsGrid.SelectedItem as StatisticInfo)?.name;
            var active = all.Where(statistic => statistic.active).ToArray();
            StatisticsGrid.ItemsSource = active;
            if (selectedName != null)
                StatisticsGrid.SelectedItem = active.FirstOrDefault(statistic => statistic.name == selectedName);

            CharacterText.Text = string.IsNullOrWhiteSpace(value.character) ? "—" : value.character;
            CharacterText.ToolTip = value.character;
            SessionText.Text = value.sessionStartedAt > 0
                ? "Started " + DateTimeOffset.FromUnixTimeMilliseconds(value.sessionStartedAt).ToLocalTime().ToString("HH:mm:ss")
                : "No active tracking session";
            ActiveText.Text = active.Length.ToString();
            var bottingTime = all.FirstOrDefault(statistic => statistic.name == "BottingTime");
            BottingTimeText.Text = bottingTime?.value ?? "—";
            BotStateText.Text = value.botRunning ? "Running" : "Stopped";
            BotStateText.Foreground = new SolidColorBrush(value.botRunning ? Color.FromRgb(0x34, 0xD3, 0x99) : Color.FromRgb(0xFB, 0xBF, 0x24));
            StatisticsStatus.Text = value.playerReady
                ? $"{active.Length} active • Session {value.sessionId} • Updated {DateTimeOffset.FromUnixTimeMilliseconds(value.timestamp).ToLocalTime():HH:mm:ss}"
                : "Enter the game to start collecting Statistics.";
            ResetSelectedButton.IsEnabled = value.playerReady && StatisticsGrid.SelectedItem is StatisticInfo;

            if (!string.IsNullOrWhiteSpace(value.lastActionError))
            {
                SetConnectionState(true, busy, "ATTENTION", value.lastActionError);
                return;
            }

            SetConnectionState(true, busy,
                busy ? "WORKING" : value.playerReady ? "CONNECTED" : "WAITING",
                !value.profileLoaded
                    ? "Connect a character to load this profile's Statistics config."
                    : !value.playerReady
                        ? "Connect and enter the game to start tracking."
                        : $"{value.character} • Bot {(value.botRunning ? "running" : "stopped")} • {active.Length} active statistics");
        }

        public void SetBusy(bool value)
        {
            busy = value;
            if (!value && available && last != null)
            {
                SetSettings(last);
                return;
            }
            ContentGrid.IsEnabled = available && !value && (last?.profileLoaded ?? false);
            ContentGrid.Opacity = value || !available ? 0.55 : 1.0;
        }

        public void SetResult(string value, bool isError = false)
        {
            Result.Text = value ?? string.Empty;
            Result.Foreground = new SolidColorBrush(isError ? Color.FromRgb(0xFB, 0x71, 0x85) : Color.FromRgb(0xA7, 0xB7, 0xD0));
        }

        private void SetConnectionState(bool connected, bool working, string state, string detail)
        {
            StatusDot.Background = new SolidColorBrush(!connected ? Color.FromRgb(0xFB, 0xBF, 0x24)
                : state == "ATTENTION" ? Color.FromRgb(0xFB, 0x71, 0x85)
                : working ? Color.FromRgb(0xFB, 0xBF, 0x24) : Color.FromRgb(0x34, 0xD3, 0x99));
            ConnectionText.Text = state;
            ConnectionText.Foreground = new SolidColorBrush(state == "ATTENTION" ? Color.FromRgb(0xFB, 0x71, 0x85)
                : connected ? Color.FromRgb(0x34, 0xD3, 0x99) : Color.FromRgb(0xFB, 0xBF, 0x24));
            ConnectionDetail.Text = detail;
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshRequested?.Invoke();
        private void Original_Click(object sender, RoutedEventArgs e) => OriginalRequested?.Invoke();

        private void Option_Changed(object sender, RoutedEventArgs e)
        {
            if (hydrating || initialized == false || sender is not CheckBox check || !check.IsChecked.HasValue)
                return;

            string name = check.Name switch
            {
                nameof(SPPerHourCheck) => "SPPerHour",
                nameof(ItemsPerHourCheck) => "ItemsPerHour",
                nameof(KillsPerHourCheck) => "KillsPerHour",
                nameof(GoldPerHourCheck) => "GoldPerHour",
                nameof(EXPPerHourCheck) => "EXPPerHour",
                nameof(SPGainedCheck) => "SPGained",
                nameof(ItemsPickedCheck) => "ItemsPicked",
                nameof(LevelUpsCheck) => "LevelUps",
                nameof(KillsCheck) => "Kills",
                nameof(GoldGainedCheck) => "GoldGained",
                nameof(EXPGainedCheck) => "EXPGained",
                nameof(DeathsCheck) => "Deaths",
                nameof(BottingTimeCheck) => "BottingTime",
                _ => null
            };
            if (name != null)
                OptionRequested?.Invoke(name, check.IsChecked.Value);
        }

        private void ResetAll_Click(object sender, RoutedEventArgs e)
        {
            var answer = MessageBox.Show(Window.GetWindow(this),
                "Reset all statistics for the current character?", "Confirm statistics reset",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer == MessageBoxResult.Yes)
                ResetRequested?.Invoke("resetAll", null);
        }

        private void ResetSelected_Click(object sender, RoutedEventArgs e)
        {
            if (StatisticsGrid.SelectedItem is not StatisticInfo statistic)
                return;
            var answer = MessageBox.Show(Window.GetWindow(this),
                "Reset “" + statistic.label + "” for the current character?", "Confirm statistics reset",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer == MessageBoxResult.Yes)
                ResetRequested?.Invoke("resetStatistic", statistic.name);
        }

        private void StatisticsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ResetSelectedButton.IsEnabled = !hydrating && (last?.playerReady ?? false) && StatisticsGrid.SelectedItem is StatisticInfo;
        }
    }
}
