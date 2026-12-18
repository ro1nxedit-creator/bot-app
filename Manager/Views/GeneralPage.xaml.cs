using System;
using System.Windows;
using System.Windows.Controls;
using OasisBot.Manager.Models;

namespace OasisBot.Manager.Views
{
    public partial class GeneralPage : UserControl
    {
        public event Action<string, bool> OptionRequested;
        public event Action<string, decimal> NumberRequested;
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
                StayConnected.IsChecked = settings.stayConnected;
                TrayMinimized.IsChecked = settings.trayMinimized;
                StaticCaptchaEnabled.IsChecked = settings.staticCaptchaEnabled;
                AutoSelect.IsChecked = settings.autoSelect;
                SelectFirst.IsChecked = settings.autoSelectFirst;
                SelectHigher.IsChecked = settings.autoSelectHigher;
                LoginDelayEnabled.IsChecked = settings.loginDelayEnabled;
                WaitAfterDcEnabled.IsChecked = settings.waitAfterDcEnabled;
                HidePending.IsChecked = settings.hidePending;
                QueueLogs.IsChecked = settings.queueLogs;
                QueueNotification.IsChecked = settings.queueNotification;
                if (!LoginDelay.IsKeyboardFocusWithin) LoginDelay.Text = settings.loginDelay.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (!WaitAfterDc.IsKeyboardFocusWithin) WaitAfterDc.Text = settings.waitAfterDc.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (!QueueLeft.IsKeyboardFocusWithin) QueueLeft.Text = settings.queueLeft.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            IsEnabled = available && !busy;
        }
        public void SetBusy(bool value) { busy = value; IsEnabled = available && !busy; }
        public void SetResult(string value) { Result.Text = value; }
        private void Number_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is FrameworkElement button) || !(button.Tag is string name)) return;
            string text = name == "loginDelay" ? LoginDelay.Text : name == "waitAfterDc" ? WaitAfterDc.Text : QueueLeft.Text;
            if (!decimal.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var value))
            { Result.Text = "Enter a whole number within the displayed range."; return; }
            NumberRequested?.Invoke(name, value);
        }
        private void Option_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Primitives.ToggleButton box && box.Tag is string name && box.IsChecked.HasValue)
                OptionRequested?.Invoke(name, box.IsChecked.Value);
        }
    }
}
