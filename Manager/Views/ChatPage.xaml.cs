using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using OasisBot.Manager.Models;

namespace OasisBot.Manager.Views
{
    public partial class ChatPage : UserControl
    {
        private sealed class ChatDisplayMessage
        {
            public string time { get; set; }
            public string text { get; set; }
        }

        private readonly string profile;
        private ChatSettings last;
        private bool available;
        private bool busy;
        private bool hydrating;
        private bool initialized;
        private string selectedKey = "all";
        private string renderedChannelKey;
        private string renderedCharacter;

        public event Action<string, string, string> SendRequested;
        public event Action<string, string> ActionRequested;
        public event Action RefreshRequested;
        public event Action OriginalRequested;

        public ChatPage(string profile)
        {
            InitializeComponent();
            this.profile = profile;
            ProfileText.Text = profile;
            SetSettings(null);
            initialized = true;
        }

        public void SetSettings(ChatSettings value)
        {
            last = value;
            available = value != null;
            ContentGrid.IsEnabled = available && !busy && (value?.profileLoaded ?? false);
            ContentGrid.Opacity = !available ? 0.45 : busy ? 0.72 : value.profileLoaded ? 1.0 : 0.55;
            if (value == null)
            {
                ChannelsList.ItemsSource = Array.Empty<ChatChannelInfo>();
                MessagesList.ItemsSource = Array.Empty<ChatDisplayMessage>();
                ChannelTitle.Text = "All";
                ChannelStatus.Text = "Chat bridge unavailable.";
                RecipientText.Text = string.Empty;
                RecipientText.IsEnabled = false;
                MessageText.IsEnabled = false;
                SetConnectionState(false, false, "DISCONNECTED", "Chat bridge unavailable for this profile.");
                return;
            }

            if (!string.Equals(renderedCharacter, value.character ?? string.Empty, StringComparison.Ordinal))
            {
                renderedCharacter = value.character ?? string.Empty;
                MessageText.Clear();
                RecipientText.Text = value.lastWhisper ?? string.Empty;
            }

            var channels = value.channels ?? Array.Empty<ChatChannelInfo>();
            var previousKey = selectedKey;
            hydrating = true;
            try
            {
                ChannelsList.ItemsSource = channels;
                var selected = channels.FirstOrDefault(channel => channel.key == previousKey)
                    ?? channels.FirstOrDefault();
                if (selected != null)
                {
                    selectedKey = selected.key;
                    ChannelsList.SelectedItem = selected;
                }
            }
            finally
            {
                hydrating = false;
            }

            UpdateConversation(value.playerReady);

            if (!string.IsNullOrWhiteSpace(value.lastActionError))
            {
                SetConnectionState(true, busy, "ATTENTION", value.lastActionError);
                return;
            }

            SetConnectionState(true, busy,
                busy ? "WORKING" : value.playerReady ? "CONNECTED" : "WAITING",
                !value.profileLoaded
                    ? "Connect a character to load this profile's Chat runtime."
                    : !value.playerReady
                        ? "Connect and enter the game to use Chat."
                        : $"{value.character} • {channels.Sum(channel => channel.totalCount):N0} messages in this session");
        }

        private void UpdateConversation(bool playerReady)
        {
            var channels = ChannelsList.ItemsSource?.OfType<ChatChannelInfo>().ToArray() ?? Array.Empty<ChatChannelInfo>();
            var channel = channels.FirstOrDefault(item => item.key == selectedKey) ?? channels.FirstOrDefault();
            if (channel == null)
            {
                ChannelTitle.Text = "All";
                ChannelStatus.Text = "No messages yet.";
                MessagesList.ItemsSource = Array.Empty<ChatDisplayMessage>();
                MessageText.IsEnabled = false;
                RecipientText.IsEnabled = false;
                return;
            }

            selectedKey = channel.key;
            ChannelTitle.Text = channel.name;
            ChannelStatus.Text = channel.truncated
                ? $"Showing the latest {channel.messages?.Length ?? 0} of {channel.totalCount:N0} messages."
                : $"{channel.totalCount:N0} messages • runtime history";

            var atEnd = renderedChannelKey != channel.key || MessagesScroll.ScrollableHeight <= 0 ||
                MessagesScroll.VerticalOffset >= MessagesScroll.ScrollableHeight - 48;
            renderedChannelKey = channel.key;
            var messages = channel.messages ?? Array.Empty<ChatMessageInfo>();
            MessagesList.ItemsSource = messages.Select(message => new ChatDisplayMessage
            {
                time = DateTimeOffset.FromUnixTimeMilliseconds(message.timestamp).ToLocalTime().ToString("HH:mm:ss"),
                text = message.text
            }).ToArray();

            var canCompose = playerReady && channel.canSend && !busy && (last?.profileLoaded ?? false);
            MessageText.IsEnabled = canCompose;
            RecipientText.IsEnabled = canCompose && channel.key == "private";

            if (atEnd)
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => MessagesScroll.ScrollToEnd()));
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

        public void MarkMessageSent()
        {
            MessageText.Clear();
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

        private void ChannelsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (hydrating || !initialized || ChannelsList.SelectedItem is not ChatChannelInfo channel)
                return;
            selectedKey = channel.key;
            if (channel.key == "private" && string.IsNullOrWhiteSpace(RecipientText.Text))
                RecipientText.Text = last?.lastWhisper ?? string.Empty;
            UpdateConversation(last?.playerReady ?? false);
        }

        private void Send_Click(object sender, RoutedEventArgs e) => SendCurrentMessage();

        private void MessageText_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || Keyboard.Modifiers == ModifierKeys.Shift)
                return;
            e.Handled = true;
            SendCurrentMessage();
        }

        private void SendCurrentMessage()
        {
            if (ChannelsList.SelectedItem is not ChatChannelInfo channel || !channel.canSend)
                return;
            var message = MessageText.Text;
            if (string.IsNullOrWhiteSpace(message))
            {
                SetResult("Enter a chat message first.", true);
                return;
            }
            if (channel.key == "private" && string.IsNullOrWhiteSpace(RecipientText.Text))
            {
                SetResult("Enter the private-message recipient first.", true);
                RecipientText.Focus();
                return;
            }

            SendRequested?.Invoke(channel.key, message, channel.key == "private" ? RecipientText.Text.Trim() : null);
        }

        private void ClearConversation_Click(object sender, RoutedEventArgs e)
        {
            if (ChannelsList.SelectedItem is ChatChannelInfo channel)
                ActionRequested?.Invoke("clear", channel.key);
        }

        private void ClearAll_Click(object sender, RoutedEventArgs e)
        {
            var answer = MessageBox.Show(Window.GetWindow(this), "Clear all Chat conversations for this session?",
                "Confirm clear chat", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer == MessageBoxResult.Yes)
                ActionRequested?.Invoke("clearAll", null);
        }
    }
}
