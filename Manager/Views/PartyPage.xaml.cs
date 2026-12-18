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
    public partial class PartyPage : UserControl
    {
        public event Action<string, bool> OptionRequested;
        public event Action<string, decimal> NumberRequested;
        public event Action<string, string> TextRequested;
        public event Action<string, string[]> ListRequested;
        public event Action<string, string, uint[]> BuffRequested;
        public event Action<string, uint> ActionRequested;
        public event Action OriginalRequested;

        private bool busy;
        private bool available;
        private bool updating;
        private PartySettings last;

        public PartyPage(string profile)
        {
            InitializeComponent();
            ProfileLabel.Text = "Profile: " + profile;
            SetConnectionState(false, "CONNECTING", "Waiting for the Party bridge…", false);
        }

        public void SetSettings(PartySettings settings)
        {
            if (settings == null)
            {
                available = false;
                last = null;
                ContentPanel.IsEnabled = false;
                ContentPanel.Opacity = 0.55;
                DisconnectedPanel.Visibility = Visibility.Visible;
                DisconnectedText.Text = "Install the matching full bot update (bridge protocol v12), then reopen this profile.";
                SessionText.Text = "Party state unavailable";
                SetConnectionState(false, "DISCONNECTED", "Party bridge unavailable", true);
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
            ProfileNoticeText.Text = "Connect a character for this profile before changing Party. Settings are saved per character.";
            SetConnectionState(true, busy ? "SAVING" : "CONNECTED", busy ? "Applying changes…" : "Connected to this profile", false);

            if (!busy)
            {
                updating = true;
                try
                {
                    SetCheck(AllowInvitations, settings.allowInvitations);
                    SetCheck(AcceptAll, settings.acceptAll);
                    SetCheck(AcceptFromListOnly, settings.acceptFromListOnly);
                    SetCheck(AcceptIfBotStopped, settings.acceptIfBotStopped);
                    SetCheck(AcceptOnlyAtTrainingPlace, settings.acceptOnlyAtTrainingPlace);
                    SetCheck(InviteAll, settings.inviteAll);
                    SetCheck(InviteFromListOnly, settings.inviteFromListOnly);
                    SetCheck(ExpAutoShare, settings.expAutoShare);
                    SetCheck(ItemAutoShare, settings.itemAutoShare);
                    SetCheck(AlwaysFollowPartyMaster, settings.alwaysFollowPartyMaster);
                    SetCheck(LeaveIfMasterNotPresent, settings.leaveIfMasterNotPresent);
                    SetCheck(ListenCommandsFromMaster, settings.listenCommandsFromMaster);
                    SetCheck(ListenCommandsOnlyFromList, settings.listenCommandsOnlyFromList);
                    SetCheck(AutoJoinByName, settings.autoJoinByName);
                    SetCheck(AutoJoinByTitle, settings.autoJoinByTitle);
                    SetCheck(AutoReform, settings.autoReform);
                    SetCheck(AutoAccept, settings.autoAccept);
                    SetCheck(HideLowerSkills, settings.hideLowerSkills);

                    SetText(MasterCharacterName, settings.masterCharacterName);
                    SetText(AutoJoinTargetName, settings.autoJoinTargetName);
                    SetText(AutoJoinTargetTitle, settings.autoJoinTargetTitle);
                    SetText(MatchingTitle, settings.matchingTitle);
                    SetNumberText(LevelFrom, settings.levelFrom);
                    SetNumberText(LevelTo, settings.levelTo);
                    if (!MatchingPurpose.IsDropDownOpen)
                        MatchingPurpose.SelectedIndex = settings.purpose;

                    SetListText(AutoPartyList, settings.autoPartyList);
                    SetListText(CommandAllowedPlayers, settings.commandAllowedPlayers);
                    SetListText(BuffGroups, settings.buffGroups);

                    var selectedGroup = settings.selectedBuffGroup;
                    if (!SelectedBuffGroup.IsDropDownOpen)
                    {
                        SelectedBuffGroup.ItemsSource = settings.buffGroups ?? Array.Empty<string>();
                        SelectedBuffGroup.SelectedItem = settings.buffGroups?.FirstOrDefault(group => string.Equals(group, selectedGroup, StringComparison.OrdinalIgnoreCase)) ?? selectedGroup;
                    }

                    var selectedMemberId = (MembersGrid.SelectedItem as PartyMemberInfo)?.memberId;
                    MembersGrid.ItemsSource = settings.members ?? Array.Empty<PartyMemberInfo>();
                    MembersGrid.SelectedItem = (settings.members ?? Array.Empty<PartyMemberInfo>()).FirstOrDefault(member => member.memberId == selectedMemberId);

                    var selectedPartyId = (MatchingGrid.SelectedItem as PartyMatchingEntryInfo)?.id;
                    MatchingGrid.ItemsSource = settings.matchingEntries ?? Array.Empty<PartyMatchingEntryInfo>();
                    MatchingGrid.SelectedItem = (settings.matchingEntries ?? Array.Empty<PartyMatchingEntryInfo>()).FirstOrDefault(entry => entry.id == selectedPartyId);

                    var selectedBuffName = (BuffMembersGrid.SelectedItem as PartyBuffMemberInfo)?.name;
                    var groupMembers = (settings.buffMembers ?? Array.Empty<PartyBuffMemberInfo>())
                        .Where(member => string.Equals(member.group, selectedGroup, StringComparison.OrdinalIgnoreCase)).ToArray();
                    BuffMembersGrid.ItemsSource = groupMembers;
                    BuffMembersGrid.SelectedItem = groupMembers.FirstOrDefault(member => string.Equals(member.name, selectedBuffName, StringComparison.OrdinalIgnoreCase)) ?? groupMembers.FirstOrDefault();

                    if (!BuffSkillsList.IsKeyboardFocusWithin)
                        LoadBuffSkills(settings, BuffMembersGrid.SelectedItem as PartyBuffMemberInfo);
                }
                finally
                {
                    updating = false;
                }
            }

            SessionText.Text = settings.playerReady
                ? settings.botRunning ? "Character ready • bot running" : "Character ready • bot stopped"
                : "Waiting for this profile's character to connect";
            PartyText.Text = settings.isInParty
                ? $"In party • {settings.members?.Length ?? 0} member(s) • Leader: {settings.leaderName}"
                : "Not in a party";
            if (settings.isInParty)
                PartyText.Text += $" • EXP share: {(settings.currentExpAutoShare ? "on" : "off")} • Item share: {(settings.currentItemAutoShare ? "on" : "off")} • Invitations: {(settings.currentAllowInvitations ? "on" : "off")}";
            MatchingText.Text = settings.hasMatchingEntry
                ? $"Matching entry active: {settings.matchingEntryId}" + (settings.matchingBusy ? " • refreshing list…" : "")
                : "Matching entry: none" + (settings.matchingBusy ? " • refreshing list…" : "");
            UpdateActions();

            if (!string.IsNullOrWhiteSpace(settings.lastActionError))
                SetResult(settings.lastActionError, true);
            else if (!string.IsNullOrWhiteSpace(settings.lastActionMessage))
                SetResult(settings.lastActionMessage);
            else if (firstConnection)
                SetResult(settings.profileLoaded
                    ? "Connected. Changes are saved to this character's original Party config."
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

        private static void SetCheck(CheckBox box, bool value) => box.IsChecked = value;
        private static void SetNumberText(TextBox box, int value)
        {
            if (!box.IsKeyboardFocusWithin)
                box.Text = value.ToString(CultureInfo.InvariantCulture);
        }
        private static void SetText(TextBox box, string value)
        {
            if (!box.IsKeyboardFocusWithin)
                box.Text = value ?? string.Empty;
        }
        private static void SetListText(TextBox box, string[] values)
        {
            if (!box.IsKeyboardFocusWithin)
                box.Text = string.Join(Environment.NewLine, values ?? Array.Empty<string>());
        }

        private void UpdateActions()
        {
            bool enabled = available && !busy && last != null && last.profileLoaded;
            bool playerEnabled = enabled && last.playerReady;
            RefreshButton.IsEnabled = enabled;
            LeaveButton.IsEnabled = playerEnabled && last.isInParty;
            BanishButton.IsEnabled = playerEnabled && last.isLeader && MembersGrid.SelectedItem != null;
            CreateMatchingButton.IsEnabled = playerEnabled && !last.isInParty && !last.hasMatchingEntry;
            ChangeMatchingButton.IsEnabled = playerEnabled && last.hasMatchingEntry;
            DeleteMatchingButton.IsEnabled = playerEnabled && last.hasMatchingEntry;
            RefreshMatchingButton.IsEnabled = playerEnabled && !last.matchingBusy;
            JoinMatchingButton.IsEnabled = playerEnabled && !last.isInParty && !last.hasMatchingEntry && MatchingGrid.SelectedItem != null;
            SaveBuffMemberButton.IsEnabled = playerEnabled && BuffMembersGrid.SelectedItem != null && !string.IsNullOrWhiteSpace(SelectedBuffGroup.SelectedItem as string);
            RemoveBuffMemberButton.IsEnabled = SaveBuffMemberButton.IsEnabled;
        }

        private void LoadBuffSkills(PartySettings settings, PartyBuffMemberInfo member)
        {
            var selectedIds = new HashSet<uint>(member?.buffs ?? Array.Empty<uint>());
            var selectedGroup = settings?.selectedBuffGroup ?? SelectedBuffGroup.SelectedItem as string;
            BuffSkillsList.ItemsSource = (settings?.buffSkills ?? Array.Empty<PartyBuffSkillInfo>()).Select(skill => new BuffSkillChoice
            {
                Id = skill.id,
                Name = $"{skill.name} • lv. {skill.level} • " + (skill.remaining == int.MaxValue ? "no limit" : skill.remaining + " remaining"),
                Selected = selectedIds.Contains(skill.id)
            }).ToArray();
            BuffSkillsStatus.Text = member == null
                ? "Select a member to edit their buffs."
                : $"Editing {member.name} in group {selectedGroup}. {selectedIds.Count} buff(s) selected.";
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
            if (input == null || !PartyInputValidator.TryParseWholeNumber(input.Text, out var value))
            {
                SetResult("Enter a whole number within the displayed range.", true);
                return;
            }
            var error = PartyInputValidator.ValidateNumber(name, value);
            if (error == null && (name == "levelFrom" || name == "levelTo"))
            {
                var other = name == "levelFrom" ? LevelTo : LevelFrom;
                if (!PartyInputValidator.TryParseWholeNumber(other.Text, out var otherValue))
                {
                    SetResult("Enter a whole number for the other level first.", true);
                    return;
                }
                error = name == "levelFrom" ? PartyInputValidator.ValidateLevels(value, otherValue) : PartyInputValidator.ValidateLevels(otherValue, value);
            }
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            NumberRequested?.Invoke(name, value);
        }

        private TextBox GetNumberInput(string name) => name switch
        {
            "levelFrom" => LevelFrom,
            "levelTo" => LevelTo,
            _ => null
        };

        private void Text_Click(object sender, RoutedEventArgs e)
        {
            if (updating || sender is not FrameworkElement button || button.Tag is not string name)
                return;
            var input = GetTextInput(name);
            if (input == null)
                return;
            var error = PartyInputValidator.ValidateText(name, input.Text);
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            TextRequested?.Invoke(name, input.Text.Trim());
        }

        private TextBox GetTextInput(string name) => name switch
        {
            "masterCharacterName" => MasterCharacterName,
            "autoJoinTargetName" => AutoJoinTargetName,
            "autoJoinTargetTitle" => AutoJoinTargetTitle,
            "matchingTitle" => MatchingTitle,
            _ => null
        };

        private void List_Click(object sender, RoutedEventArgs e)
        {
            if (updating || sender is not FrameworkElement button || button.Tag is not string name)
                return;
            var input = GetListInput(name);
            if (input == null)
                return;
            var values = PartyInputValidator.ParseNames(input.Text);
            var error = PartyInputValidator.ValidateList(name, values);
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            ListRequested?.Invoke(name, values);
        }

        private TextBox GetListInput(string name) => name switch
        {
            "autoPartyList" => AutoPartyList,
            "commandAllowedPlayers" => CommandAllowedPlayers,
            "buffGroups" => BuffGroups,
            _ => null
        };

        private void Purpose_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!updating && MatchingPurpose.SelectedIndex >= 0)
                NumberRequested?.Invoke("purpose", MatchingPurpose.SelectedIndex);
        }

        private void SelectedBuffGroup_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (updating || busy || SelectedBuffGroup.SelectedItem is not string group)
                return;
            TextRequested?.Invoke("selectedBuffGroup", group);
        }

        private void MembersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateActions();

        private void MatchingGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateActions();

        private void BuffMembersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (updating)
                return;
            LoadBuffSkills(last, BuffMembersGrid.SelectedItem as PartyBuffMemberInfo);
            UpdateActions();
        }

        private void BuffSkill_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox box && box.DataContext is BuffSkillChoice choice)
                choice.Selected = box.IsChecked == true;
        }

        private void AddBuffMember_Click(object sender, RoutedEventArgs e)
        {
            if (updating || busy || SelectedBuffGroup.SelectedItem is not string group)
                return;
            var name = NewBuffMemberName.Text.Trim();
            var error = PartyInputValidator.ValidateMemberName(name, true);
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            if (last?.buffMembers?.Any(member => string.Equals(member.name, name, StringComparison.OrdinalIgnoreCase) && string.Equals(member.group, group, StringComparison.OrdinalIgnoreCase)) == true)
            {
                SetResult("That character is already in this buffing group.", true);
                return;
            }
            BuffRequested?.Invoke(name, group, Array.Empty<uint>());
            NewBuffMemberName.Clear();
        }

        private void SaveBuffMember_Click(object sender, RoutedEventArgs e)
        {
            if (updating || busy || BuffMembersGrid.SelectedItem is not PartyBuffMemberInfo member || SelectedBuffGroup.SelectedItem is not string group)
                return;
            var ids = (BuffSkillsList.ItemsSource as IEnumerable<BuffSkillChoice> ?? Enumerable.Empty<BuffSkillChoice>())
                .Where(choice => choice.Selected).Select(choice => choice.Id).ToArray();
            BuffRequested?.Invoke(member.name, group, ids);
        }

        private void RemoveBuffMember_Click(object sender, RoutedEventArgs e)
        {
            if (updating || busy || BuffMembersGrid.SelectedItem is not PartyBuffMemberInfo member)
                return;
            BuffRequested?.Invoke(member.name, SelectedBuffGroup.SelectedItem as string ?? member.group, null);
        }

        private void Action_Click(object sender, RoutedEventArgs e)
        {
            if (updating || busy || sender is not FrameworkElement button || button.Tag is not string action)
                return;
            uint targetId = 0;
            if (action == "banish" && MembersGrid.SelectedItem is PartyMemberInfo member)
                targetId = member.memberId;
            else if (action == "joinMatching" && MatchingGrid.SelectedItem is PartyMatchingEntryInfo entry)
                targetId = entry.id;
            else if ((action == "banish" || action == "joinMatching") && targetId == 0)
                return;
            ActionRequested?.Invoke(action, targetId);
        }

        private void Original_Click(object sender, RoutedEventArgs e) => OriginalRequested?.Invoke();
    }

    public sealed class BuffSkillChoice
    {
        public uint Id { get; set; }
        public string Name { get; set; }
        public bool Selected { get; set; }
    }
}
