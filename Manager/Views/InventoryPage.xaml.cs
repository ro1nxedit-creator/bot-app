using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OasisBot.Manager.Models;
using OasisBot.Manager.Services;
using RSBot.Core.Bridge;

namespace OasisBot.Manager.Views
{
    public partial class InventoryPage : UserControl
    {
        private readonly string profile;
        private readonly Dictionary<string, ImageSource> icons = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> requestedIcons = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private InventorySettings last;
        private bool available;
        private bool busy;
        private bool hydrating;
        private int currentContainer;

        public event Action<string, bool> OptionRequested;
        public event Action<string, string[]> ListRequested;
        public event Action<string, int, int, int, string> ActionRequested;

        private static string ItemFingerprint(InventoryItemInfo item) =>
            InventoryBridgeContract.ItemFingerprint(item.itemId, item.amount, item.optLevel, item.durability);
        public event Action<string[]> IconsRequested;
        public event Action OriginalRequested;

        public int CurrentContainer => currentContainer;

        public InventoryPage(string profile)
        {
            InitializeComponent();
            this.profile = profile;
            ProfileText.Text = profile;
            SetSettings(null);
        }

        public void SetSettings(InventorySettings value)
        {
            last = value;
            available = value != null;
            ContentGrid.IsEnabled = available && !busy && (value?.profileLoaded ?? false);
            ContentGrid.Opacity = !available ? 0.45 : busy ? 0.72 : value.profileLoaded ? 1.0 : 0.55;
            if (value == null)
            {
                ContainerList.ItemsSource = null;
                ItemsGrid.ItemsSource = Array.Empty<InventoryItemInfo>();
                GoldText.Text = "0";
                SlotsText.Text = "—";
                SelectedName.Text = "No item selected";
                SelectedMeta.Text = "Choose a row to use the original item actions.";
                TeleportCombo.ItemsSource = null;
                UpdateActions();
                SetConnectionState(false, false, "DISCONNECTED", "Inventory bridge unavailable for this profile.");
                return;
            }

            currentContainer = value.containerIndex;
            hydrating = true;
            try
            {
                ContainerList.ItemsSource = value.containers ?? Array.Empty<InventoryContainerInfo>();
                ContainerList.SelectedValue = currentContainer;
            }
            finally
            {
                hydrating = false;
            }

            var rows = (value.items ?? Array.Empty<InventoryItemInfo>()).OrderBy(item => item.slot).ToArray();
            var selectedSlot = SelectedItem?.slot;
            ItemsGrid.ItemsSource = rows;
            if (selectedSlot.HasValue)
                ItemsGrid.SelectedItem = rows.FirstOrDefault(item => item.slot == selectedSlot.Value);
            foreach (var row in rows)
                row.Icon = GetCachedIcon(row.iconKey);
            RequestMissingIcons(rows);

            var container = value.containers?.FirstOrDefault(item => item.index == currentContainer);
            GoldText.Text = value.gold.ToString("N0");
            SlotsText.Text = container != null
                ? (container.capacity > 0 ? container.freeSlots + " / " + container.capacity : container.itemCount.ToString() + " items")
                : "—";
            TeleportCombo.ItemsSource = value.optionalTeleports ?? Array.Empty<InventoryTeleportInfo>();
            if (TeleportCombo.Items.Count > 0 && TeleportCombo.SelectedIndex < 0)
                TeleportCombo.SelectedIndex = 0;

            if (!TrainingListText.IsFocused)
                TrainingListText.Text = string.Join(Environment.NewLine, value.itemsAtTrainplace ?? Array.Empty<string>());
            if (!PurposeListText.IsFocused)
                PurposeListText.Text = string.Join(Environment.NewLine, value.autoUseAccordingToPurpose ?? Array.Empty<string>());
            if (!AutoSortCheck.IsFocused)
                AutoSortCheck.IsChecked = value.autoSort;

            UpdateActions();
            SetConnectionState(true, busy, busy ? "WORKING" : "CONNECTED",
                !value.profileLoaded ? "Connect a character to load this profile's Inventory config."
                    : !value.playerReady ? "Waiting for the character to enter the game."
                    : value.sorting ? "Sorting inventory…"
                    : container?.name + " · " + container.itemCount + " visible items", false);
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

            foreach (var row in ItemsGrid.ItemsSource?.OfType<InventoryItemInfo>() ?? Enumerable.Empty<InventoryItemInfo>())
                row.Icon = GetCachedIcon(row.iconKey);
            RequestMissingIcons(ItemsGrid.ItemsSource?.OfType<InventoryItemInfo>().ToArray() ?? Array.Empty<InventoryItemInfo>());
        }

        public void SetResult(string value, bool isError = false)
        {
            Result.Text = value ?? string.Empty;
            Result.Foreground = new SolidColorBrush(isError ? Color.FromRgb(0xFC, 0xA5, 0xA5) : Color.FromRgb(0xAF, 0xC0, 0xD7));
        }

        private ImageSource GetCachedIcon(string key)
        {
            return key != null && icons.TryGetValue(key, out var image) ? image : null;
        }

        private void RequestMissingIcons(InventoryItemInfo[] rows)
        {
            var keys = rows
                .Where(row => row != null && !string.IsNullOrWhiteSpace(row.iconKey))
                .Select(row => row.iconKey)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(key => !icons.ContainsKey(key) && !requestedIcons.Contains(key))
                .Take(250)
                .ToArray();
            if (keys.Length == 0)
                return;
            foreach (var key in keys)
                requestedIcons.Add(key);
            IconsRequested?.Invoke(keys);
        }

        private void SetConnectionState(bool connected, bool working, string state, string detail, bool error = false)
        {
            StatusDot.Background = new SolidColorBrush(error
                ? Color.FromRgb(0xF8, 0x71, 0x71)
                : !connected ? Color.FromRgb(0xF5, 0x9E, 0x0B)
                : working ? Color.FromRgb(0xFB, 0xBF, 0x24) : Color.FromRgb(0x34, 0xD3, 0x99));
            ConnectionText.Text = state;
            ConnectionText.Foreground = new SolidColorBrush(error ? Color.FromRgb(0xFC, 0xA5, 0xA5) : connected ? Color.FromRgb(0x7D, 0xF2, 0xC0) : Color.FromRgb(0xFC, 0xD3, 0x4D));
            ConnectionDetail.Text = detail;
        }

        private InventoryItemInfo SelectedItem => ItemsGrid.SelectedItem as InventoryItemInfo;

        private void ItemsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var item = SelectedItem;
            if (item == null)
            {
                SelectedName.Text = "No item selected";
                SelectedMeta.Text = "Choose a row to use the original item actions.";
                UpdateActions();
                return;
            }

            SelectedName.Text = item.name + (item.optLevel > 0 ? " (+" + item.optLevel + ")" : string.Empty);
            SelectedMeta.Text = $"Slot {item.slot} · {item.amount} · {item.rarity}" +
                (item.durability > 0 ? $" · Durability {item.durability}" : string.Empty) +
                $"\n{item.codeName} · ID {item.itemId} · Type {item.type1}/{item.type2}/{item.type3}/{item.type4}";
            UpdateActions();
        }

        private void UpdateActions()
        {
            var item = SelectedItem;
            var enabled = available && !busy && last?.profileLoaded == true && last.playerReady && item != null;
            UseButton.IsEnabled = enabled && currentContainer == 0 && item.canUse && !item.isReverseScroll;
            RecallButton.IsEnabled = enabled && currentContainer == 0 && item.canUse && item.isReverseScroll;
            DeathButton.IsEnabled = enabled && currentContainer == 0 && item.canUse && item.isReverseScroll;
            TeleportButton.IsEnabled = enabled && currentContainer == 0 && item.canUse && item.isReverseScroll && TeleportCombo.SelectedItem is InventoryTeleportInfo;
            DropButton.IsEnabled = enabled && item.canDrop && (currentContainer == 0 || currentContainer == 3);
            MovePetButton.IsEnabled = enabled && currentContainer == 0;
            MovePlayerButton.IsEnabled = enabled && currentContainer == 3;
            TrainingToggleButton.IsEnabled = enabled && currentContainer == 0 && item.canUse;
            PurposeToggleButton.IsEnabled = enabled && currentContainer == 0 && item.canUse;
            TrainingToggleButton.Content = item?.useAtTrainingPlace == true ? "Remove from training-place list" : "Add to training-place list";
            PurposeToggleButton.Content = item?.autoUseAccordingToPurpose == true ? "Remove from purpose-use list" : "Add to purpose-use list";
            SortButton.IsEnabled = available && !busy && last?.profileLoaded == true && last.playerReady && currentContainer == 0 && !last.sorting;
            TeleportCombo.IsEnabled = enabled && currentContainer == 0 && item.isReverseScroll;
        }

        private void ContainerList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (hydrating || ContainerList.SelectedValue is not int index || index == currentContainer)
                return;
            currentContainer = index;
            ItemsGrid.SelectedItem = null;
            ItemsGrid.ItemsSource = Array.Empty<InventoryItemInfo>();
            SetResult("Loading " + (ContainerList.SelectedItem as InventoryContainerInfo)?.name + "…");
            ActionRequested?.Invoke("refresh", CurrentContainer, -1, -1, null);
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            ActionRequested?.Invoke("refresh", CurrentContainer, -1, -1, null);
        }

        private void Original_Click(object sender, RoutedEventArgs e)
        {
            OriginalRequested?.Invoke();
        }

        private void Use_Click(object sender, RoutedEventArgs e) => SendSlotAction("use");
        private void Recall_Click(object sender, RoutedEventArgs e) => SendSlotAction("useRecall");
        private void Death_Click(object sender, RoutedEventArgs e) => SendSlotAction("useDeath");
        private void MovePet_Click(object sender, RoutedEventArgs e) => SendSlotAction("moveToPet");
        private void MovePlayer_Click(object sender, RoutedEventArgs e) => SendSlotAction("moveToPlayer");
        private void TrainingToggle_Click(object sender, RoutedEventArgs e) => SendSlotAction("toggleTrainingItem");
        private void PurposeToggle_Click(object sender, RoutedEventArgs e) => SendSlotAction("togglePurposeItem");

        private void SendSlotAction(string action)
        {
            var item = SelectedItem;
            if (item != null)
                ActionRequested?.Invoke(action, CurrentContainer, item.slot, -1, ItemFingerprint(item));
        }

        private void Drop_Click(object sender, RoutedEventArgs e)
        {
            var item = SelectedItem;
            if (item == null)
                return;
            var container = CurrentContainer;
            var fingerprint = ItemFingerprint(item);
            var answer = MessageBox.Show($"Drop {item.name} from slot {item.slot}? This uses the original server action and cannot be undone.",
                "Confirm item drop", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer == MessageBoxResult.Yes)
                ActionRequested?.Invoke("drop", container, item.slot, -1, fingerprint);
        }

        private void Teleport_Click(object sender, RoutedEventArgs e)
        {
            var item = SelectedItem;
            if (item != null && TeleportCombo.SelectedItem is InventoryTeleportInfo teleport)
                ActionRequested?.Invoke("useMap", CurrentContainer, item.slot, teleport.id, ItemFingerprint(item));
        }

        private void Sort_Click(object sender, RoutedEventArgs e)
        {
            ActionRequested?.Invoke("sort", CurrentContainer, -1, -1, null);
        }

        private void AutoSort_Changed(object sender, RoutedEventArgs e)
        {
            if (!hydrating && AutoSortCheck.IsChecked.HasValue)
                OptionRequested?.Invoke("autoSort", AutoSortCheck.IsChecked.Value);
        }

        private void SaveTrainingList_Click(object sender, RoutedEventArgs e) => SaveList(true);
        private void SavePurposeList_Click(object sender, RoutedEventArgs e) => SaveList(false);

        private void SaveList(bool training)
        {
            try
            {
                var values = InventoryInputValidator.ParseCodeNameList(training ? TrainingListText.Text : PurposeListText.Text);
                ListRequested?.Invoke(training ? "itemsAtTrainplace" : "autoUseAccordingToPurpose", values);
            }
            catch (ArgumentException ex)
            {
                SetResult(ex.Message, true);
            }
        }
    }
}
