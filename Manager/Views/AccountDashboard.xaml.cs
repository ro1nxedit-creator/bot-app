using System;
using System.Windows;
using System.Windows.Controls;
using OasisBot.Manager.Models;

namespace OasisBot.Manager.Views
{
    public partial class AccountDashboard : UserControl
    {
        public event Action<bool> CommandRequested;
        private bool busy;
        private BotStatus last;
        public AccountDashboard(string profile) { InitializeComponent(); Title.Text = profile; }
        public void SetStatus(BotStatus status, string message)
        {
            last = status;
            Subtitle.Text = message;
            Character.Text = string.IsNullOrEmpty(status?.character) ? "Not in game" : status.character;
            BotState.Text = status == null ? "Disconnected" : status.botRunning ? "Running" : "Stopped";
            Level.Text = status == null || !status.online ? "—" : status.level.ToString();
            HealthText.Text = status == null ? "HP  —" : $"HP  {status.hp} / {status.hpMax}";
            ManaText.Text = status == null ? "MP  —" : $"MP  {status.mp} / {status.mpMax}";
            Health.Value = status == null || status.hpMax <= 0 ? 0 : Math.Clamp(100.0 * status.hp / status.hpMax, 0, 100);
            Mana.Value = status == null || status.mpMax <= 0 ? 0 : Math.Clamp(100.0 * status.mp / status.mpMax, 0, 100);
            UpdateButtons();
        }
        public void SetBusy(bool value) { busy = value; UpdateButtons(); }
        public void SetResult(string value) { Result.Text = value; }
        private void UpdateButtons()
        {
            StartButton.IsEnabled = !busy && last != null && last.online && last.ready && !last.botRunning && !string.IsNullOrWhiteSpace(last.botbase);
            StopButton.IsEnabled = !busy && last != null && last.botRunning;
        }
        private void Start_Click(object sender, RoutedEventArgs e) => CommandRequested?.Invoke(true);
        private void Stop_Click(object sender, RoutedEventArgs e) => CommandRequested?.Invoke(false);
    }
}
