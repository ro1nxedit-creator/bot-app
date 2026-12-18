using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OasisBot.Manager.Models;
using OasisBot.Manager.Services;

namespace OasisBot.Manager.Views
{
    public partial class SkillsPage : UserControl
    {
        public event Action<string, bool> OptionRequested;
        public event Action<string, decimal> NumberRequested;
        public event Action<string, uint> SkillRequested;
        public event Action<uint[]> AttackListRequested;
        public event Action<uint[]> BuffListRequested;
        public event Action<string, uint, uint?> ActionRequested;
        public event Action<string[]> IconsRequested;
        public event Action OriginalRequested;

        private bool busy;
        private bool available;
        private bool updating;
        private SkillsSettings last;
        private int attackRarityIndex;
        private readonly Dictionary<string, ImageSource> icons = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> requestedIcons = new(StringComparer.OrdinalIgnoreCase);
        private List<SkillRow> knownRows = new();
        private List<SkillRow> attackRows = new();
        private List<SkillRow> buffRows = new();
        private List<SkillRow> activeRows = new();

        public int CurrentAttackRarityIndex => attackRarityIndex;

        public SkillsPage(string profile)
        {
            InitializeComponent();
            ProfileLabel.Text = "Profile: " + profile;
            SetConnectionState(false, "CONNECTING", "Waiting for the Skills bridge…", false);
        }

        public void SetSettings(SkillsSettings settings)
        {
            if (settings == null)
            {
                available = false;
                last = null;
                ContentPanel.IsEnabled = false;
                ContentPanel.Opacity = 0.55;
                DisconnectedPanel.Visibility = Visibility.Visible;
                DisconnectedText.Text = "Install the matching full bot update (bridge protocol v11), then reopen this profile.";
                SessionText.Text = "Skills state unavailable";
                SetConnectionState(false, "DISCONNECTED", "Skills bridge unavailable", true);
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
            ProfileNoticeText.Text = "Connect a character for this profile before changing Skills. Skill lists are saved per character.";
            SetConnectionState(true, busy ? "SAVING" : "CONNECTED", busy ? "Applying changes…" : "Connected to this profile", false);

            if (!busy)
            {
                uint? selectedKnownId = (KnownSkills.SelectedItem as SkillRow)?.Id;
                uint? selectedAttackId = (AttackSkills.SelectedItem as SkillRow)?.Id;
                uint? selectedBuffId = (BuffSkills.SelectedItem as SkillRow)?.Id;
                uint? selectedMemberId = (PartyMembers.SelectedItem as PartyMemberInfo)?.memberId;
                requestedIcons.Clear();
                updating = true;
                try
                {
                    UseSkillsInOrder.IsChecked = settings.useSkillsInOrder;
                    UseDefaultAttack.IsChecked = settings.useDefaultAttack;
                    DoNotAttack.IsChecked = settings.doNotAttack;
                    CastBuffsBetweenAttacks.IsChecked = settings.castBuffsBetweenAttacks;
                    CastBuffsDuringWalkBack.IsChecked = settings.castBuffsDuringWalkBack;
                    CastBuffsInTowns.IsChecked = settings.castBuffsInTowns;
                    UseTeleportSkill.IsChecked = settings.useTeleportSkill;
                    WarlockMode.IsChecked = settings.warlockMode;
                    AcceptResurrection.IsChecked = settings.acceptResurrection;
                    ResurrectPartyMembers.IsChecked = settings.resurrectPartyMembers;
                    AutoLearnMastery.IsChecked = settings.autoLearnMastery;
                    LearnMasteryWhenBotStopped.IsChecked = settings.learnMasteryWhenBotStopped;
                    ShowAttacks.IsChecked = settings.showAttacks;
                    ShowBuffs.IsChecked = settings.showBuffs;
                    HideLowerLevelSkills.IsChecked = settings.hideLowerLevelSkills;

                    if (!ResDelay.IsKeyboardFocusWithin) ResDelay.Text = settings.resDelaySeconds.ToString(CultureInfo.InvariantCulture);
                    if (!ResRadius.IsKeyboardFocusWithin) ResRadius.Text = settings.resRadius.ToString(CultureInfo.InvariantCulture);
                    if (!MasteryGap.IsKeyboardFocusWithin) MasteryGap.Text = settings.masteryGap.ToString(CultureInfo.InvariantCulture);

                    var rarities = (settings.attackLists ?? Array.Empty<SkillListInfo>())
                        .Select(item => new { item.rarityIndex, item.label })
                        .Prepend(new { rarityIndex = 0, label = "General (Default)" })
                        .GroupBy(item => item.rarityIndex)
                        .Select(group => group.First())
                        .OrderBy(item => item.rarityIndex)
                        .Select(item => new SkillRarityRow { RarityIndex = item.rarityIndex, Label = item.label })
                        .ToArray();
                    if (!AttackRarity.IsKeyboardFocusWithin && !AttackRarity.IsDropDownOpen)
                    {
                        AttackRarity.ItemsSource = rarities;
                        AttackRarity.SelectedValue = attackRarityIndex;
                    }

                    SetSkillChoices(ImbueSkill, settings.imbueSkills, settings.imbueSkillId, true);
                    SetSkillChoices(ResurrectionSkill, settings.resurrectionSkills, settings.resurrectionSkillId, true);
                    SetSkillChoices(TeleportSkill, settings.teleportSkills, settings.teleportSkillId, true);
                    SetSkillChoices(LearnMastery, settings.masteries?.Select(item => new SkillChoice
                    {
                        id = item.id,
                        name = item.name,
                        level = item.level
                    }), settings.masteries?.FirstOrDefault(item => item.nameCode == settings.selectedMastery)?.id ?? 0, true);

                    if (!PartyMembers.IsKeyboardFocusWithin && !PartyMembers.IsDropDownOpen)
                    {
                        PartyMembers.ItemsSource = settings.partyMembers ?? Array.Empty<PartyMemberInfo>();
                        PartyMembers.SelectedValuePath = "memberId";
                        PartyMembers.SelectedValue = selectedMemberId;
                    }

                    var byId = (settings.knownSkills ?? Array.Empty<SkillInfo>()).ToDictionary(item => item.id, item => item);
                    knownRows = (settings.knownSkills ?? Array.Empty<SkillInfo>()).Where(PassesFilter).Select(item => ToRow(item, byId)).ToList();
                    attackRows = GetAttackIds(settings, attackRarityIndex).Where(byId.ContainsKey).Select(id => ToRow(byId[id], byId)).ToList();
                    buffRows = (settings.buffs ?? Array.Empty<uint>()).Where(byId.ContainsKey).Select(id => ToRow(byId[id], byId)).ToList();
                    activeRows = (settings.activeBuffs ?? Array.Empty<ActiveBuffInfo>()).Select(item => new SkillRow
                    {
                        Id = item.id,
                        Name = item.name,
                        LevelText = item.level > 0 ? "lv. " + item.level : string.Empty,
                        Meta = "Active",
                        IconKey = item.iconKey,
                        Icon = GetCachedIcon(item.iconKey)
                    }).ToList();
                    ApplyRowsToLists();
                    RestoreSelection(KnownSkills, selectedKnownId);
                    RestoreSelection(AttackSkills, selectedAttackId);
                    RestoreSelection(BuffSkills, selectedBuffId);
                }
                finally
                {
                    updating = false;
                }
            }

            SessionText.Text = settings.playerReady
                ? settings.botRunning ? "Character ready • bot running" : "Character ready • bot stopped"
                : "Waiting for this profile's character to connect";
            ActiveBuffStatus.Text = activeRows.Count == 0 ? "No active buffs." : activeRows.Count + " active buff(s).";
            UpdateActions();
            RequestMissingIcons();

            if (!string.IsNullOrWhiteSpace(settings.lastActionError))
                SetResult(settings.lastActionError, true);
            else if (!string.IsNullOrWhiteSpace(settings.lastActionMessage))
                SetResult(settings.lastActionMessage);
            else if (firstConnection)
                SetResult(settings.profileLoaded
                    ? "Connected. Changes are saved to this character's original Skills config."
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

        public void SetIcons(Dictionary<string, string> values)
        {
            if (values == null)
                return;
            foreach (var pair in values)
            {
                if (string.IsNullOrWhiteSpace(pair.Value))
                    continue;
                try
                {
                    var bytes = Convert.FromBase64String(pair.Value);
                    using var stream = new MemoryStream(bytes);
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.StreamSource = stream;
                    image.EndInit();
                    image.Freeze();
                    icons[pair.Key] = image;
                    requestedIcons.Remove(pair.Key);
                }
                catch
                {
                    requestedIcons.Remove(pair.Key);
                }
            }

            foreach (var row in knownRows.Concat(attackRows).Concat(buffRows).Concat(activeRows))
                row.Icon = GetCachedIcon(row.IconKey);
            ApplyRowsToLists();
            RequestMissingIcons();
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

        private void SetSkillChoices(ComboBox combo, IEnumerable<SkillChoice> choices, uint selectedId, bool includeNone)
        {
            if (combo.IsKeyboardFocusWithin || combo.IsDropDownOpen)
                return;
            var items = new List<SkillChoice>();
            if (includeNone)
                items.Add(new SkillChoice { id = 0, name = "None", level = 0 });
            items.AddRange(choices ?? Enumerable.Empty<SkillChoice>());
            combo.ItemsSource = items;
            combo.SelectedValue = selectedId;
        }

        private bool PassesFilter(SkillInfo skill)
        {
            if (skill.isAttack && !(last?.showAttacks ?? true))
                return false;
            if (!skill.isAttack && !(last?.showBuffs ?? true))
                return false;
            if (last?.hideLowerLevelSkills == true && skill.isLowLevel)
                return false;
            return true;
        }

        private SkillRow ToRow(SkillInfo skill, Dictionary<uint, SkillInfo> byId)
        {
            return new SkillRow
            {
                Id = skill.id,
                Name = skill.name,
                LevelText = "lv. " + skill.level,
                Meta = string.IsNullOrWhiteSpace(skill.group) ? (skill.isAttack ? "Attack" : "Buff") : skill.group + " • " + (skill.isAttack ? "Attack" : "Buff"),
                Overlap = skill.overlap,
                IsAttack = skill.isAttack,
                IconKey = skill.iconKey,
                Icon = GetCachedIcon(skill.iconKey)
            };
        }

        private ImageSource GetCachedIcon(string key)
        {
            return key != null && icons.TryGetValue(key, out var image) ? image : null;
        }

        private static uint[] GetAttackIds(SkillsSettings settings, int index)
        {
            return settings.attackLists?.FirstOrDefault(item => item.rarityIndex == index)?.skillIds ?? Array.Empty<uint>();
        }

        private void ApplyRowsToLists()
        {
            KnownSkills.ItemsSource = knownRows;
            AttackSkills.ItemsSource = attackRows;
            BuffSkills.ItemsSource = buffRows;
            ActiveBuffs.ItemsSource = activeRows;
        }

        private static void RestoreSelection(ListBox list, uint? id)
        {
            if (!id.HasValue || list.ItemsSource is not IEnumerable<SkillRow> rows)
                return;
            list.SelectedItem = rows.FirstOrDefault(row => row.Id == id.Value);
        }

        private void RequestMissingIcons()
        {
            var keys = knownRows.Concat(attackRows).Concat(buffRows).Concat(activeRows)
                .Select(row => row.IconKey)
                .Where(key => !string.IsNullOrWhiteSpace(key) && GetCachedIcon(key) == null && !requestedIcons.Contains(key))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(40)
                .ToArray();
            if (keys.Length == 0)
            {
                IconStatus.Text = "Skill icons ready.";
                return;
            }

            foreach (var key in keys)
                requestedIcons.Add(key);
            IconStatus.Text = "Loading " + keys.Length + " skill icon(s)…";
            IconsRequested?.Invoke(keys);
        }

        private void UpdateActions()
        {
            bool enabled = available && !busy && last != null && last.profileLoaded;
            bool playerEnabled = enabled && last.playerReady;
            RefreshButton.IsEnabled = enabled;
            PartyMembers.IsEnabled = playerEnabled && (last.partyMembers?.Length ?? 0) > 0;

            var known = KnownSkills.SelectedItem as SkillRow;
            AddAttackButton.IsEnabled = playerEnabled && known != null && known.IsAttack;
            AddBuffButton.IsEnabled = playerEnabled && known != null && !known.IsAttack;
            UseSelfButton.IsEnabled = playerEnabled && known != null && !known.IsAttack;
            UsePartyButton.IsEnabled = playerEnabled && known != null && !known.IsAttack && PartyMembers.SelectedItem is PartyMemberInfo member && member.spawned;

            AttackUpButton.IsEnabled = enabled && AttackSkills.SelectedItem is SkillRow attackUp && attackRows.IndexOf(attackUp) > 0;
            AttackDownButton.IsEnabled = enabled && AttackSkills.SelectedItem is SkillRow attackDown && attackRows.IndexOf(attackDown) >= 0 && attackRows.IndexOf(attackDown) < attackRows.Count - 1;
            AttackRemoveButton.IsEnabled = enabled && AttackSkills.SelectedItem is SkillRow;
            BuffUpButton.IsEnabled = enabled && BuffSkills.SelectedItem is SkillRow buffUp && buffRows.IndexOf(buffUp) > 0;
            BuffDownButton.IsEnabled = enabled && BuffSkills.SelectedItem is SkillRow buffDown && buffRows.IndexOf(buffDown) >= 0 && buffRows.IndexOf(buffDown) < buffRows.Count - 1;
            BuffRemoveButton.IsEnabled = enabled && BuffSkills.SelectedItem is SkillRow;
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
            string text = name switch
            {
                "resDelaySeconds" => ResDelay.Text,
                "resRadius" => ResRadius.Text,
                "masteryGap" => MasteryGap.Text,
                _ => null
            };
            if (!SkillsInputValidator.TryParseWholeNumber(text, out var value))
            {
                SetResult("Enter a whole number within the displayed range.", true);
                return;
            }
            var error = SkillsInputValidator.ValidateNumber(name, value);
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            NumberRequested?.Invoke(name, value);
        }

        private void Skill_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (updating || sender is not ComboBox combo || combo.Tag is not string name || combo.SelectedValue is not uint id)
                return;
            SkillRequested?.Invoke(name, id);
        }

        private void AttackRarity_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (updating || AttackRarity.SelectedValue is not int index)
                return;
            attackRarityIndex = index;
            if (last == null)
                return;
            var byId = (last.knownSkills ?? Array.Empty<SkillInfo>()).ToDictionary(item => item.id, item => item);
            attackRows = GetAttackIds(last, attackRarityIndex).Where(byId.ContainsKey).Select(id => ToRow(byId[id], byId)).ToList();
            ApplyRowsToLists();
            UpdateActions();
        }

        private void KnownSkills_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateActions();
        private void AttackSkills_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateActions();
        private void BuffSkills_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateActions();
        private void PartyMembers_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateActions();

        private void AddAttack_Click(object sender, RoutedEventArgs e)
        {
            if (KnownSkills.SelectedItem is not SkillRow row)
                return;
            var error = ValidateCandidate(row, attackRows, true);
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            attackRows.Add(row);
            CommitAttack();
        }

        private void AddBuff_Click(object sender, RoutedEventArgs e)
        {
            if (KnownSkills.SelectedItem is not SkillRow row)
                return;
            var error = ValidateCandidate(row, buffRows, false);
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            buffRows.Add(row);
            CommitBuff();
        }

        private static string ValidateCandidate(SkillRow row, List<SkillRow> current, bool attack)
        {
            if (current.Any(item => item.Id == row.Id))
                return "That skill is already in the list.";
            if (row.Overlap != 0 && current.Any(item => item.Overlap == row.Overlap))
                return "A skill with the same overlap is already in this list.";
            if (attack && !row.IsAttack)
                return "Select an attack skill.";
            if (!attack && row.IsAttack)
                return "Select a buff skill.";
            return null;
        }

        private void AttackMove_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement button || button.Tag is not string text || !int.TryParse(text, out var direction))
                return;
            if (AttackSkills.SelectedItem is not SkillRow row)
                return;
            int index = attackRows.IndexOf(row);
            int target = index + direction;
            if (index < 0 || target < 0 || target >= attackRows.Count)
                return;
            attackRows.RemoveAt(index);
            attackRows.Insert(target, row);
            AttackSkills.SelectedItem = row;
            CommitAttack();
        }

        private void BuffMove_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement button || button.Tag is not string text || !int.TryParse(text, out var direction))
                return;
            if (BuffSkills.SelectedItem is not SkillRow row)
                return;
            int index = buffRows.IndexOf(row);
            int target = index + direction;
            if (index < 0 || target < 0 || target >= buffRows.Count)
                return;
            buffRows.RemoveAt(index);
            buffRows.Insert(target, row);
            BuffSkills.SelectedItem = row;
            CommitBuff();
        }

        private void AttackRemove_Click(object sender, RoutedEventArgs e)
        {
            if (AttackSkills.SelectedItem is not SkillRow row)
                return;
            attackRows.Remove(row);
            CommitAttack();
        }

        private void BuffRemove_Click(object sender, RoutedEventArgs e)
        {
            if (BuffSkills.SelectedItem is not SkillRow row)
                return;
            buffRows.Remove(row);
            CommitBuff();
        }

        private void CommitAttack()
        {
            var ids = attackRows.Select(row => row.Id).ToArray();
            var error = SkillsInputValidator.ValidateSkillList(ids);
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            AttackListRequested?.Invoke(ids);
        }

        private void CommitBuff()
        {
            var ids = buffRows.Select(row => row.Id).ToArray();
            var error = SkillsInputValidator.ValidateSkillList(ids);
            if (error != null)
            {
                SetResult(error, true);
                return;
            }
            BuffListRequested?.Invoke(ids);
        }

        private void UseSelf_Click(object sender, RoutedEventArgs e)
        {
            if (KnownSkills.SelectedItem is SkillRow row)
                ActionRequested?.Invoke("castSelf", row.Id, null);
        }

        private void UseParty_Click(object sender, RoutedEventArgs e)
        {
            if (KnownSkills.SelectedItem is SkillRow row && PartyMembers.SelectedItem is PartyMemberInfo member)
                ActionRequested?.Invoke("castParty", row.Id, member.memberId);
        }

        private void Action_Click(object sender, RoutedEventArgs e)
        {
            if (!updating && available && !busy && sender is FrameworkElement button && button.Tag is string action)
                ActionRequested?.Invoke(action, 0, null);
        }

        private void Original_Click(object sender, RoutedEventArgs e) => OriginalRequested?.Invoke();
    }

    public class SkillRow
    {
        public uint Id { get; set; }
        public string Name { get; set; }
        public string LevelText { get; set; }
        public string Meta { get; set; }
        public int Overlap { get; set; }
        public bool IsAttack { get; set; }
        public string IconKey { get; set; }
        public ImageSource Icon { get; set; }
        public Visibility IconMissingVisibility => Icon == null ? Visibility.Visible : Visibility.Collapsed;
    }

    public class SkillRarityRow
    {
        public int RarityIndex { get; set; }
        public string Label { get; set; }
    }
}
