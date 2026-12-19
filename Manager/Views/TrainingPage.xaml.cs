using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OasisBot.Manager.Models;
using OasisBot.Manager.Services;

namespace OasisBot.Manager.Views
{
    public partial class TrainingPage : UserControl
    {
        public event Action<string, bool> OptionRequested;
        public event Action<string, decimal> NumberRequested;
        public event Action<string> PathRequested;
        public event Action<float, float, int, int> AreaRequested;
        public event Action<string> ModeRequested;
        public event Action<string, string> AvoidanceRequested;
        public event Action<string, int?, string, int?> ActionRequested;
        public event Action BrowseRequested;
        public event Action OriginalRequested;

        private bool busy;
        private bool available;
        private bool updating;
        private TrainingSettings last;

        public TrainingPage(string profile)
        {
            InitializeComponent();
            ProfileLabel.Text = "Profile: " + profile;
            SetConnectionState(false, "CONNECTING", "Waiting for the Training bridge…", false);
        }

        public void SetSettings(TrainingSettings settings)
        {
            if (settings == null)
            {
                available = false;
                last = null;
                ContentPanel.IsEnabled = false;
                ContentPanel.Opacity = 0.55;
                DisconnectedPanel.Visibility = Visibility.Visible;
                DisconnectedText.Text = "Install the matching full bot update (bridge protocol v12), then reopen this profile.";
                SessionText.Text = "Training state unavailable";
                SetConnectionState(false, "DISCONNECTED", "Training bridge unavailable", true);
                UpdateActions();
                return;
            }

            bool firstConnection = !available;
            available = true;
            last = settings;
            DisconnectedPanel.Visibility = Visibility.Collapsed;
            ContentPanel.IsEnabled = !busy && settings.profileLoaded;
            ContentPanel.Opacity = busy || !settings.profileLoaded ? 0.55 : 1.0;
            ProfileNotice.Visibility = settings.profileLoaded ? Visibility.Collapsed : Visibility.Visible;
            ProfileNoticeText.Text = "Connect a character for this profile before changing Training settings. Training config is saved per character.";
            SetConnectionState(true, busy ? "SAVING" : "CONNECTED", busy ? "Applying changes…" : "Connected to this profile", false);

            if (!busy)
            {
                updating = true;
                try
                {
                    CastBuffs.IsChecked = settings.castBuffs;
                    UseMount.IsChecked = settings.useMount;
                    UseSpeedDrug.IsChecked = settings.useSpeedDrug;
                    UseReverseScroll.IsChecked = settings.useReverseScroll;
                    BerserkWhenFull.IsChecked = settings.berserkWhenFull;
                    BerserkOnMonsterAmount.IsChecked = settings.berserkOnMonsterAmount;
                    BerserkOnMonsterRarity.IsChecked = settings.berserkOnMonsterRarity;
                    BerserkAvoidance.IsChecked = settings.berserkAvoidance;
                    IgnoreDimensionPillar.IsChecked = settings.ignoreDimensionPillar;
                    AttackWeakerFirst.IsChecked = settings.attackWeakerFirst;
                    DontFollowMobs.IsChecked = settings.dontFollowMobs;
                    WalkAround.IsChecked = settings.walkAround;
                    ReturnToCenter.IsChecked = settings.returnToCenter;

                    if (!AreaX.IsKeyboardFocusWithin) AreaX.Text = settings.x.ToString("0.0", CultureInfo.InvariantCulture);
                    if (!AreaY.IsKeyboardFocusWithin) AreaY.Text = settings.y.ToString("0.0", CultureInfo.InvariantCulture);
                    if (!AreaRegion.IsKeyboardFocusWithin) AreaRegion.Text = settings.region.ToString(CultureInfo.InvariantCulture);
                    if (!AreaRadius.IsKeyboardFocusWithin) AreaRadius.Text = settings.radius.ToString(CultureInfo.InvariantCulture);
                    if (!BerserkAmount.IsKeyboardFocusWithin) BerserkAmount.Text = settings.minBerserkMonsterAmount.ToString(CultureInfo.InvariantCulture);
                    if (!WalkbackPath.IsKeyboardFocusWithin) WalkbackPath.Text = settings.walkbackFile ?? string.Empty;

                    if (!Areas.IsKeyboardFocusWithin)
                    {
                        int selected = Areas.SelectedIndex;
                        Areas.ItemsSource = settings.areas ?? Array.Empty<TrainingAreaInfo>();
                        if (selected >= 0 && selected < (settings.areas?.Length ?? 0))
                            Areas.SelectedIndex = selected;
                    }

                    if (!AvoidanceList.IsKeyboardFocusWithin)
                        AvoidanceList.ItemsSource = settings.avoidance ?? Array.Empty<TrainingAvoidanceInfo>();
                }
                finally
                {
                    updating = false;
                }
            }

            SessionText.Text = settings.trainingSelected
                ? settings.botRunning ? "Training bot running" : "Training selected • bot stopped"
                : "Training config ready • another botbase is selected";
            AreaStatus.Text = settings.hasActiveArea
                ? "Active: " + (settings.areas?[settings.activeAreaIndex]?.Name ?? "Training area")
                : "No active training area. Apply coordinates or add the current position.";
            WalkbackStatus.Text = string.IsNullOrWhiteSpace(settings.walkbackFile)
                ? "No walkback script selected."
                : settings.walkbackFileExists ? "Walkback script found." : "Walkback script not found on this PC.";
            WalkbackStatus.Foreground = string.IsNullOrWhiteSpace(settings.walkbackFile) || settings.walkbackFileExists
                ? new SolidColorBrush(Color.FromRgb(0x93, 0xA5, 0xC1))
                : new SolidColorBrush(Color.FromRgb(0xFC, 0xA5, 0xA5));

            if (!string.IsNullOrWhiteSpace(settings.lastActionError))
                SetResult(settings.lastActionError, true);
            else if (!string.IsNullOrWhiteSpace(settings.lastActionMessage))
                SetResult(settings.lastActionMessage);
            else if (firstConnection)
                SetResult(settings.profileLoaded
                    ? "Connected. Changes are saved to this character's original Training config."
                    : "Waiting for this profile's character config to load.");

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
                ContentPanel.IsEnabled = !value && last.profileLoaded;
                ContentPanel.Opacity = value || !last.profileLoaded ? 0.55 : 1.0;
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
            StateBadge.Background = new SolidColorBrush(connected ? Color.FromRgb(0x12, 0x30, 0x2C) : Color.FromRgb(0x2A, 0x18, 0x22));
            StateText.Foreground = new SolidColorBrush(connected ? Color.FromRgb(0x86, 0xEF, 0xAC) : Color.FromRgb(0xFC, 0xA5, 0xA5));
            StateDot.Fill = new SolidColorBrush(error ? Color.FromRgb(0xF8, 0x71, 0x71) : connected ? Color.FromRgb(0x2D, 0xD4, 0xBF) : Color.FromRgb(0x94, 0xA3, 0xB8));
        }

        private void UpdateActions()
        {
            bool enabled = available && !busy && last != null && last.profileLoaded;
            bool positionEnabled = enabled && last.playerReady;
            CurrentPositionButton.IsEnabled = positionEnabled;
            AddAreaButton.IsEnabled = positionEnabled;
            RecordButton.IsEnabled = positionEnabled;
            WalkbackRecordButton.IsEnabled = positionEnabled;
            UpdateNavLinkButton.IsEnabled = enabled;
            SelectAreaButton.IsEnabled = enabled && Areas.SelectedItem is TrainingAreaInfo;
            RemoveAreaButton.IsEnabled = enabled && Areas.SelectedItem is TrainingAreaInfo && (last.areas?.Length ?? 0) > 1;
        }

        private void Option_Click(object sender, RoutedEventArgs e)
        {
            if (updating || sender is not System.Windows.Controls.Primitives.ToggleButton box || box.Tag is not string name || !box.IsChecked.HasValue)
                return;
            OptionRequested?.Invoke(name, box.IsChecked.Value);
        }

        private void Mode_Click(object sender, RoutedEventArgs e)
        {
            if (!updating && available && !busy && sender is FrameworkElement item && item.Tag is string mode)
                ModeRequested?.Invoke(mode);
        }

        private void Number_Click(object sender, RoutedEventArgs e)
        {
            if (updating || sender is not FrameworkElement button || button.Tag is not string name)
                return;
            string text = name == "minBerserkMonsterAmount" ? BerserkAmount.Text : null;
            if (!TrainingInputValidator.TryParseWholeNumber(text, out var value))
            {
                SetResult("Enter a whole number within the displayed range.", true);
                return;
            }
            var error = TrainingInputValidator.ValidateNumber(name, value);
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            NumberRequested?.Invoke(name, value);
        }

        private void ApplyArea_Click(object sender, RoutedEventArgs e)
        {
            if (updating || !available || busy)
                return;
            if (!TrainingInputValidator.TryParseCoordinate(AreaX.Text, out var x) ||
                !TrainingInputValidator.TryParseCoordinate(AreaY.Text, out var y) ||
                !TrainingInputValidator.TryParseWholeNumber(AreaRegion.Text, out var region) ||
                !TrainingInputValidator.TryParseWholeNumber(AreaRadius.Text, out var radius))
            {
                SetResult("Enter valid X, Y, region and radius values.", true);
                return;
            }
            var error = TrainingInputValidator.ValidateArea(x, y, region, radius);
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            AreaRequested?.Invoke(x, y, region, radius);
        }

        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            if (!updating && available && !busy)
                BrowseRequested?.Invoke();
        }

        private void ApplyPath_Click(object sender, RoutedEventArgs e)
        {
            if (updating || !available || busy)
                return;
            var error = TrainingInputValidator.ValidatePath(WalkbackPath.Text);
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            PathRequested?.Invoke(WalkbackPath.Text.Trim());
        }

        private void Action_Click(object sender, RoutedEventArgs e)
        {
            if (!updating && available && !busy && sender is FrameworkElement button && button.Tag is string action)
                ActionRequested?.Invoke(action, null, null, null);
        }

        private void Areas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateActions();
        }

        private void SelectArea_Click(object sender, RoutedEventArgs e)
        {
            if (!updating && available && !busy && Areas.SelectedItem is TrainingAreaInfo area)
                ActionRequested?.Invoke("selectArea", area.Index, null, null);
        }

        private void RemoveArea_Click(object sender, RoutedEventArgs e)
        {
            if (!updating && available && !busy && Areas.SelectedItem is TrainingAreaInfo area)
                ActionRequested?.Invoke("removeArea", area.Index, null, null);
        }

        private void AddArea_Click(object sender, RoutedEventArgs e)
        {
            if (updating || !available || busy)
                return;
            var nameError = TrainingInputValidator.ValidateAreaName(NewAreaName.Text);
            if (nameError != null)
            {
                SetResult(nameError, true);
                return;
            }
            if (!TrainingInputValidator.TryParseWholeNumber(NewAreaRadius.Text, out var radius))
            {
                SetResult("Enter a whole-number radius between 5 and 100.", true);
                return;
            }
            var radiusError = TrainingInputValidator.ValidateNumber("radius", radius);
            if (radiusError != null)
            {
                SetResult(radiusError, true);
                return;
            }
            ActionRequested?.Invoke("addCurrentArea", null, NewAreaName.Text.Trim(), radius);
        }

        private void Avoidance_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (updating || !available || busy || last?.profileLoaded != true ||
                sender is not ComboBox combo || combo.Tag is not string key ||
                combo.DataContext is not TrainingAvoidanceInfo row || combo.SelectedValue is not string behavior ||
                !TrainingInputValidator.IsNewAvoidanceSelection(row.Behavior, behavior))
                return;
            // Data templates may raise SelectionChanged while being created or refreshed.
            // Only a focused/open control can represent an explicit user selection.
            if (!combo.IsKeyboardFocusWithin && !combo.IsDropDownOpen)
                return;
            AvoidanceRequested?.Invoke(key, behavior);
        }

        private void Original_Click(object sender, RoutedEventArgs e) => OriginalRequested?.Invoke();
    }
}
