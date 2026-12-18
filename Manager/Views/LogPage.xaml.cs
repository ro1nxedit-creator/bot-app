using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using OasisBot.Manager.Models;

namespace OasisBot.Manager.Views
{
    public partial class LogPage : UserControl
    {
        private sealed class LogDisplayEntry
        {
            public string time { get; set; }
            public string level { get; set; }
            public string text { get; set; }
            public Brush levelColor { get; set; }
        }

        private readonly string profile;
        private LogSettings last;
        private bool available;
        private bool busy;
        private bool hydrating;
        private long renderedSequence;
        private string renderedCharacter;

        public event Action<string, bool> OptionRequested;
        public event Action<string> ActionRequested;
        public event Action RefreshRequested;
        public event Action OriginalRequested;

        public LogPage(string profile)
        {
            InitializeComponent();
            this.profile = profile;
            ProfileText.Text = profile;
            SetSettings(null);
        }

        public void SetSettings(LogSettings value)
        {
            last = value;
            available = value != null;
            ContentGrid.IsEnabled = available && !busy && (value?.profileLoaded ?? false);
            ContentGrid.Opacity = !available ? 0.45 : busy ? 0.72 : value.profileLoaded ? 1.0 : 0.55;
            if (value == null)
            {
                LogEntries.ItemsSource = Array.Empty<LogDisplayEntry>();
                TotalText.Text = "0 entries";
                TruncationText.Text = "Log bridge unavailable";
                CharacterText.Text = string.Empty;
                LogPathText.Text = string.Empty;
                SetConnectionState(false, false, "DISCONNECTED", "Log bridge unavailable for this profile.");
                return;
            }

            var character = value.character ?? string.Empty;
            if (!string.Equals(renderedCharacter, character, StringComparison.Ordinal))
            {
                renderedCharacter = character;
                renderedSequence = 0;
            }

            hydrating = true;
            try
            {
                EnabledCheck.IsChecked = value.enabled;
                NormalCheck.IsChecked = value.normal;
                DebugCheck.IsChecked = value.debug;
                DebugCheck.IsEnabled = value.debugMode;
                WarningCheck.IsChecked = value.warning;
                ErrorCheck.IsChecked = value.error;
            }
            finally { hydrating = false; }

            TotalText.Text = value.totalCount.ToString("N0") + " entries";
            TruncationText.Text = value.truncated
                ? $"Latest {value.entries?.Length ?? 0} retained entries"
                : "All session entries";
            CharacterText.Text = string.IsNullOrEmpty(character) ? "Environment session" : character;
            LogPathText.Text = value.logDirectory ?? string.Empty;
            LogPathText.ToolTip = value.logDirectory ?? string.Empty;
            RenderEntries(value);

            if (!string.IsNullOrWhiteSpace(value.lastActionError))
            {
                SetConnectionState(true, busy, "ATTENTION", value.lastActionError);
                return;
            }
            SetConnectionState(true, busy,
                busy ? "WORKING" : value.enabled ? "MONITORING" : "PAUSED",
                !value.profileLoaded ? "Open this profile to load its original log runtime."
                    : !value.enabled ? "Original display and file logging are disabled; Manager keeps recent diagnostics."
                    : value.playerReady ? $"{character} • original logging active" : "Environment log session • waiting for character");
        }

        private void RenderEntries(LogSettings value)
        {
            var entries = value.entries ?? Array.Empty<LogEntryInfo>();
            var visible = entries.Where(entry =>
                (entry.level == "normal" && NormalCheck.IsChecked == true) ||
                (entry.level == "debug" && DebugCheck.IsChecked == true && value.debugMode) ||
                (entry.level == "warning" && WarningCheck.IsChecked == true) ||
                (entry.level == "error" && ErrorCheck.IsChecked == true)).ToArray();
            var atEnd = renderedSequence == 0 || LogScroll.ScrollableHeight <= 0 ||
                LogScroll.VerticalOffset >= LogScroll.ScrollableHeight - 48;
            renderedSequence = entries.Length == 0 ? 0 : entries[^1].sequence;
            LogEntries.ItemsSource = visible.Select(entry => new LogDisplayEntry
            {
                time = DateTimeOffset.FromUnixTimeMilliseconds(entry.timestamp).ToLocalTime().ToString("HH:mm:ss"),
                level = entry.level?.ToUpperInvariant() ?? "NORMAL",
                text = entry.text,
                levelColor = new SolidColorBrush(entry.level == "error" ? Color.FromRgb(0xFB, 0x71, 0x85)
                    : entry.level == "warning" ? Color.FromRgb(0xFB, 0xBF, 0x24)
                    : entry.level == "debug" ? Color.FromRgb(0x22, 0xD3, 0xEE)
                    : Color.FromRgb(0x34, 0xD3, 0x99))
            }).ToArray();
            if (atEnd)
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => LogScroll.ScrollToEnd()));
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

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (hydrating || !available || busy) return;
            if (ReferenceEquals(sender, EnabledCheck)) OptionRequested?.Invoke("enabled", EnabledCheck.IsChecked == true);
            else if (ReferenceEquals(sender, NormalCheck)) OptionRequested?.Invoke("normal", NormalCheck.IsChecked == true);
            else if (ReferenceEquals(sender, DebugCheck)) OptionRequested?.Invoke("debug", DebugCheck.IsChecked == true);
            else if (ReferenceEquals(sender, WarningCheck)) OptionRequested?.Invoke("warning", WarningCheck.IsChecked == true);
            else if (ReferenceEquals(sender, ErrorCheck)) OptionRequested?.Invoke("error", ErrorCheck.IsChecked == true);
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            var answer = MessageBox.Show(Window.GetWindow(this), "Clear the visible log history and the original Log window? Existing daily log files are not deleted.",
                "Confirm clear log", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer == MessageBoxResult.Yes) ActionRequested?.Invoke("clear");
        }
    }
}
