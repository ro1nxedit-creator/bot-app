using System;
using System.Windows;
using System.Windows.Controls;
using OasisBot.Manager.Models;

namespace OasisBot.Manager.Views
{
    public partial class GeneralPage : UserControl
    {
        public event Action<string, bool> OptionRequested;
        private bool busy;
        private bool available;
        public GeneralPage(string profile) { InitializeComponent(); ProfileLabel.Text = "Profile: " + profile; IsEnabled = false; }
        public void SetSettings(GeneralSettings settings)
        {
            bool wasAvailable = available;
            available = settings != null;
            if (available && !wasAvailable) Result.Text = "Connected. Changes are saved to this profile.";
            if (settings != null && !busy)
            {
                AutoLogin.IsChecked = settings.autoLogin;
                StartBot.IsChecked = settings.startBot;
                HideClient.IsChecked = settings.hideClient;
                UseReturn.IsChecked = settings.useReturnScroll;
            }
            IsEnabled = available && !busy;
        }
        public void SetBusy(bool value) { busy = value; IsEnabled = available && !busy; }
        public void SetResult(string value) { Result.Text = value; }
        private void Option_Click(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox box && box.Tag is string name && box.IsChecked.HasValue)
                OptionRequested?.Invoke(name, box.IsChecked.Value);
        }
    }
}
