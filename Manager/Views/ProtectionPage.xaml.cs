using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OasisBot.Manager.Models;
using OasisBot.Manager.Services;

namespace OasisBot.Manager.Views
{
    public partial class ProtectionPage : UserControl
    {
        public event Action<string, bool> OptionRequested;
        public event Action<string, decimal> NumberRequested;
        public event Action<string, uint> SkillRequested;
        public event Action<string> ActionRequested;
        public event Action OriginalRequested;

        private bool busy;
        private bool available;
        private bool updating;
        private ProtectionSettings last;

        public ProtectionPage(string profile)
        {
            InitializeComponent();
            ProfileLabel.Text = "Profile: " + profile;
            SetConnectionState(false, "CONNECTING", "Waiting for the Protection bridge…", false);
        }

        public void SetSettings(ProtectionSettings settings)
        {
            if (settings == null)
            {
                available = false;
                last = null;
                ContentPanel.IsEnabled = false;
                ContentPanel.Opacity = 0.55;
                DisconnectedPanel.Visibility = Visibility.Visible;
                DisconnectedText.Text = "Install the matching full bot update (bridge protocol v12), then reopen this profile.";
                SessionText.Text = "Protection state unavailable";
                SetConnectionState(false, "DISCONNECTED", "Protection bridge unavailable", true);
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
            ProfileNoticeText.Text = "Connect a character for this profile before changing Protection. Settings are saved per character.";
            SetConnectionState(true, busy ? "SAVING" : "CONNECTED", busy ? "Applying changes…" : "Connected to this profile", false);

            if (!busy)
            {
                updating = true;
                try
                {
                    UseHpPotions.IsChecked = settings.useHpPotions;
                    UseMpPotions.IsChecked = settings.useMpPotions;
                    UseVigorHp.IsChecked = settings.useVigorHp;
                    UseVigorMp.IsChecked = settings.useVigorMp;
                    UseSkillHp.IsChecked = settings.useSkillHp;
                    UseSkillMp.IsChecked = settings.useSkillMp;
                    UseUniversalPills.IsChecked = settings.useUniversalPills;
                    UseBadStatusSkill.IsChecked = settings.useBadStatusSkill;
                    UseAbnormalStatePotion.IsChecked = settings.useAbnormalStatePotion;
                    UsePetHp.IsChecked = settings.usePetHp;
                    UsePetHgp.IsChecked = settings.usePetHgp;
                    AutoSummonAttackPet.IsChecked = settings.autoSummonAttackPet;
                    AutoReviveAttackPet.IsChecked = settings.autoReviveAttackPet;
                    ReturnOnFullPetInventory.IsChecked = settings.returnOnFullPetInventory;
                    CheckDead.IsChecked = settings.checkDead;
                    CheckDurability.IsChecked = settings.checkDurability;
                    CheckInventoryFull.IsChecked = settings.checkInventoryFull;
                    CheckNoArrows.IsChecked = settings.checkNoArrows;
                    CheckNoHpPotions.IsChecked = settings.checkNoHpPotions;
                    CheckNoMpPotions.IsChecked = settings.checkNoMpPotions;
                    CheckLevelUp.IsChecked = settings.checkLevelUp;
                    StopBotOnReturnToTown.IsChecked = settings.stopBotOnReturnToTown;
                    CheckShardFatigue.IsChecked = settings.checkShardFatigue;
                    IncreaseWhenBotStopped.IsChecked = settings.increaseWhenBotStopped;
                    AutoIncreaseStr.IsChecked = settings.autoIncreaseStr;
                    AutoIncreaseInt.IsChecked = settings.autoIncreaseInt;

                    SetNumberText(MinHpPotionPercent, settings.minHpPotionPercent);
                    SetNumberText(MinMpPotionPercent, settings.minMpPotionPercent);
                    SetNumberText(MinPlayerHpVigorPercent, settings.minPlayerHpVigorPercent);
                    SetNumberText(MinPlayerMpVigorPercent, settings.minPlayerMpVigorPercent);
                    SetNumberText(MinSkillHpPercent, settings.minSkillHpPercent);
                    SetNumberText(MinSkillMpPercent, settings.minSkillMpPercent);
                    SetNumberText(MinPetHpPercent, settings.minPetHpPercent);
                    SetNumberText(MinPetHgpPercent, settings.minPetHgpPercent);
                    SetNumberText(DeadTimeoutSeconds, settings.deadTimeoutSeconds);
                    SetNumberText(MinHpPotionsLeft, settings.minHpPotionsLeft);
                    SetNumberText(MinMpPotionsLeft, settings.minMpPotionsLeft);
                    SetNumberText(PointsToStr, settings.pointsToStr);
                    SetNumberText(PointsToInt, settings.pointsToInt);
                    SetNumberText(ShardFatigueMinToDc, settings.shardFatigueMinToDc);

                    SetSkillChoices(HpSkill, settings.protectionSkills, settings.hpSkillId);
                    SetSkillChoices(MpSkill, settings.protectionSkills, settings.mpSkillId);
                    SetSkillChoices(BadStatusSkill, settings.protectionSkills, settings.badStatusSkillId);
                }
                finally
                {
                    updating = false;
                }
            }

            SessionText.Text = settings.playerReady
                ? settings.botRunning ? "Character ready • bot running" : "Character ready • bot stopped"
                : "Waiting for this profile's character to connect";
            VitalsText.Text = settings.playerReady
                ? $"HP {settings.playerHp} / {settings.playerHpMax}  •  MP {settings.playerMp} / {settings.playerMpMax}"
                : "HP — / —  •  MP — / —";
            PetText.Text = settings.playerReady
                ? $"Growth pet: {(settings.growthPetPresent ? "summoned" : "not summoned")}  •  Fellow pet: {(settings.fellowPetPresent ? "summoned" : "not summoned")}"
                : "Pet status unavailable";
            StatStatus.Text = settings.playerReady
                ? settings.statIncreaseRunning
                    ? $"Stat increase running • {settings.statPoints} point(s) available"
                    : $"{settings.statPoints} stat point(s) available"
                : "Stat points unavailable";
            UpdateActions();

            if (!string.IsNullOrWhiteSpace(settings.lastActionError))
                SetResult(settings.lastActionError, true);
            else if (!string.IsNullOrWhiteSpace(settings.lastActionMessage))
                SetResult(settings.lastActionMessage);
            else if (firstConnection)
                SetResult(settings.profileLoaded
                    ? "Connected. Changes are saved to this character's original Protection config."
                    : "Waiting for this profile's character config to load.");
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
            Result.Foreground = new System.Windows.Media.SolidColorBrush(isError
                ? System.Windows.Media.Color.FromRgb(0xFB, 0x71, 0x85)
                : System.Windows.Media.Color.FromRgb(0xA7, 0xB7, 0xD0));
        }

        private void SetConnectionState(bool connected, string label, string tooltip, bool error)
        {
            StateText.Text = label;
            StateBadge.ToolTip = tooltip;
            StateBadge.Background = new System.Windows.Media.SolidColorBrush(connected ? System.Windows.Media.Color.FromRgb(0x17, 0x35, 0x2E) : System.Windows.Media.Color.FromRgb(0x33, 0x1B, 0x2A));
            StateText.Foreground = new System.Windows.Media.SolidColorBrush(connected ? System.Windows.Media.Color.FromRgb(0x34, 0xD3, 0x99) : System.Windows.Media.Color.FromRgb(0xFB, 0x71, 0x85));
            StateDot.Fill = new System.Windows.Media.SolidColorBrush(error ? System.Windows.Media.Color.FromRgb(0xFB, 0x71, 0x85) : connected ? System.Windows.Media.Color.FromRgb(0x22, 0xD3, 0xEE) : System.Windows.Media.Color.FromRgb(0x7F, 0x93, 0xB2));
        }

        private static void SetNumberText(TextBox box, int value)
        {
            if (!box.IsKeyboardFocusWithin)
                box.Text = value.ToString(CultureInfo.InvariantCulture);
        }

        private static void SetSkillChoices(ComboBox combo, IEnumerable<SkillChoice> choices, uint selectedId)
        {
            if (combo.IsKeyboardFocusWithin || combo.IsDropDownOpen)
                return;
            var items = new List<SkillChoice> { new SkillChoice { id = 0, name = "None", level = 0 } };
            items.AddRange(choices ?? Enumerable.Empty<SkillChoice>());
            combo.ItemsSource = items;
            combo.SelectedValue = selectedId;
        }

        private void UpdateActions()
        {
            bool enabled = available && !busy && last != null && last.profileLoaded;
            bool playerEnabled = enabled && last.playerReady;
            RefreshButton.IsEnabled = enabled;
            CancelStatsButton.IsEnabled = playerEnabled && last.statIncreaseRunning;

            int stepSize = last?.pointsToInt + last?.pointsToStr ?? 0;
            bool hasEnabledStat = (last?.autoIncreaseStr == true && last.pointsToStr > 0)
                || (last?.autoIncreaseInt == true && last.pointsToInt > 0);
            IncreaseStatsButton.IsEnabled = playerEnabled
                && !last.statIncreaseRunning
                && stepSize > 0
                && hasEnabledStat
                && last.statPoints >= stepSize;
        }

        private void Option_Click(object sender, RoutedEventArgs e)
        {
            if (updating || sender is not CheckBox box || box.Tag is not string name || !box.IsChecked.HasValue)
                return;
            OptionRequested?.Invoke(name, box.IsChecked.Value);
        }

        private void Number_Click(object sender, RoutedEventArgs e)
        {
            if (updating || sender is not FrameworkElement button || button.Tag is not string name)
                return;
            var input = GetNumberInput(name);
            if (input == null || !ProtectionInputValidator.TryParseWholeNumber(input.Text, out var value))
            {
                SetResult("Enter a whole number within the displayed range.", true);
                return;
            }

            var error = ProtectionInputValidator.ValidateNumber(name, value);
            if (error == null && (name == "pointsToStr" || name == "pointsToInt"))
            {
                var otherInput = name == "pointsToStr" ? PointsToInt : PointsToStr;
                if (!ProtectionInputValidator.TryParseWholeNumber(otherInput.Text, out var otherValue))
                {
                    SetResult("Enter a whole number for the other stat field first.", true);
                    return;
                }
                error = name == "pointsToStr"
                    ? ProtectionInputValidator.ValidateStatSplit(value, otherValue)
                    : ProtectionInputValidator.ValidateStatSplit(otherValue, value);
            }
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            NumberRequested?.Invoke(name, value);
        }

        private TextBox GetNumberInput(string name)
        {
            return name switch
            {
                "minHpPotionPercent" => MinHpPotionPercent,
                "minMpPotionPercent" => MinMpPotionPercent,
                "minPlayerHpVigorPercent" => MinPlayerHpVigorPercent,
                "minPlayerMpVigorPercent" => MinPlayerMpVigorPercent,
                "minSkillHpPercent" => MinSkillHpPercent,
                "minSkillMpPercent" => MinSkillMpPercent,
                "minPetHpPercent" => MinPetHpPercent,
                "minPetHgpPercent" => MinPetHgpPercent,
                "deadTimeoutSeconds" => DeadTimeoutSeconds,
                "minHpPotionsLeft" => MinHpPotionsLeft,
                "minMpPotionsLeft" => MinMpPotionsLeft,
                "pointsToStr" => PointsToStr,
                "pointsToInt" => PointsToInt,
                "shardFatigueMinToDc" => ShardFatigueMinToDc,
                _ => null
            };
        }

        private void Skill_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (updating || sender is not ComboBox combo || combo.Tag is not string name || combo.SelectedValue is not uint id)
                return;
            SkillRequested?.Invoke(name, id);
        }

        private void Action_Click(object sender, RoutedEventArgs e)
        {
            if (!updating && available && !busy && sender is FrameworkElement button && button.Tag is string action)
                ActionRequested?.Invoke(action);
        }

        private void Original_Click(object sender, RoutedEventArgs e) => OriginalRequested?.Invoke();
    }
}
