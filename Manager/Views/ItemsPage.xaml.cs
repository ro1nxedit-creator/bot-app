using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OasisBot.Manager.Models;
using OasisBot.Manager.Services;
using RSBot.Core.Bridge;

namespace OasisBot.Manager.Views
{
    public partial class ItemsPage : UserControl
    {
        private readonly string profile;
        private readonly Dictionary<string, ImageSource> icons = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> requestedIcons = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<FilterCheckItem> filterChecks = new List<FilterCheckItem>();
        private List<ItemShoppingEntryInfo> shoppingDraft = new List<ItemShoppingEntryInfo>();
        private ItemsSettings last;
        private bool available;
        private bool busy;
        private bool hydrating;
        private bool shoppingDirty;
        private bool shoppingSaving;
        private bool initialized;

        public event Action<string, bool> OptionRequested;
        public event Action<string, string[]> ListRequested;
        public event Action<ItemShoppingEntryInfo[]> ShoppingRequested;
        public event Action<int, string, bool> ProductsRequested;
        public event Action<ItemsFilter> SearchRequested;
        public event Action<string, string, bool> FilterActionRequested;
        public event Action RefreshRequested;
        public event Action<string[]> IconsRequested;
        public event Action OriginalRequested;

        public ItemsPage(string profile)
        {
            InitializeComponent();
            this.profile = profile;
            ProfileText.Text = profile;
            InitializeFilters();
            SetSettings(null);
            initialized = true;
        }

        private void InitializeFilters()
        {
            void Add(ItemsControl target, string key, string label)
            {
                var item = new FilterCheckItem { Key = key, Label = label };
                filterChecks.Add(item);
                target.Items.Add(item);
            }

            Add(WeaponFilters, "sword", "Sword");
            Add(WeaponFilters, "blade", "Blade");
            Add(WeaponFilters, "spear", "Spear");
            Add(WeaponFilters, "glave", "Glave");
            Add(WeaponFilters, "bow", "Bow");
            Add(WeaponFilters, "oneHSword", "1H Sword");
            Add(WeaponFilters, "twoHSword", "2H Sword");
            Add(WeaponFilters, "axe", "Axe");
            Add(WeaponFilters, "wRod", "W-Rod");
            Add(WeaponFilters, "staff", "Staff");
            Add(WeaponFilters, "xBow", "X-Bow");
            Add(WeaponFilters, "dagger", "Dagger");
            Add(WeaponFilters, "harp", "Harp");
            Add(WeaponFilters, "cRod", "C-Rod");
            Add(WeaponFilters, "shield", "Shield");

            Add(ArmorFilters, "clothes", "Clothes");
            Add(ArmorFilters, "light", "Light");
            Add(ArmorFilters, "heavy", "Heavy");
            Add(ArmorFilters, "head", "Head");
            Add(ArmorFilters, "shoulder", "Shoulder");
            Add(ArmorFilters, "chest", "Chest");
            Add(ArmorFilters, "legs", "Leg");
            Add(ArmorFilters, "hand", "Hand");
            Add(ArmorFilters, "boot", "Boot");

            Add(AccessoryFilters, "ring", "Ring");
            Add(AccessoryFilters, "necklace", "Necklace");
            Add(AccessoryFilters, "earring", "Earring");

            Add(GenderFilters, "european", "European");
            Add(GenderFilters, "chinese", "Chinese");
            Add(GenderFilters, "male", "Male");
            Add(GenderFilters, "female", "Female");
            Add(GenderFilters, "rare", "Rare (Sox)");

            Add(OtherFilters, "alchemy", "Alchemy");
            Add(OtherFilters, "quest", "Quest");
            Add(OtherFilters, "ammo", "Ammo");
            Add(OtherFilters, "coin", "Coin");
            Add(OtherFilters, "other", "Other");
        }

        public void SetSettings(ItemsSettings value)
        {
            last = value;
            available = value != null;
            ContentGrid.IsEnabled = available && !busy && (value?.profileLoaded ?? false);
            ContentGrid.Opacity = !available ? 0.45 : busy ? 0.72 : value.profileLoaded ? 1.0 : 0.55;
            if (value == null)
            {
                ProductsGrid.ItemsSource = null;
                ShoppingGrid.ItemsSource = null;
                SearchResultsGrid.ItemsSource = null;
                shoppingDraft = new List<ItemShoppingEntryInfo>();
                ProductsStatus.Text = "Items bridge unavailable.";
                SearchStatus.Text = string.Empty;
                SetConnectionState(false, false, "DISCONNECTED", "Items bridge unavailable for this profile.");
                return;
            }

            hydrating = true;
            try
            {
                ShoppingEnabledCheck.IsChecked = value.shoppingEnabled;
                RepairGearCheck.IsChecked = value.repairGear;
                SellPetCheck.IsChecked = value.sellPetItems;
                StorePetCheck.IsChecked = value.storePetItems;
                UseAbilityPetCheck.IsChecked = value.useAbilityPet;
                JustPickMyItemsCheck.IsChecked = value.justPickMyItems;
                DontPickupBerzerkCheck.IsChecked = !value.pickupInBerzerk;
                DontPickupBottingCheck.IsChecked = !value.pickupWhileBotting;
                PickupGoldCheck.IsChecked = value.pickupGold;
                PickupRareCheck.IsChecked = value.pickupRareItems;
                PickupBlueCheck.IsChecked = value.pickupBlueItems;
                PickupQuestCheck.IsChecked = value.pickupQuestItems;
                PickupEquipsCheck.IsChecked = value.pickupAnyEquips;
                PickupEverythingCheck.IsChecked = value.pickupEverything;
                StoreCombo.SelectedIndex = Math.Clamp(value.productCategory, 0, 4);
                if (!StoreSearchText.IsFocused)
                    StoreSearchText.Text = value.productSearch ?? string.Empty;
                ShowEquipmentCheck.IsChecked = value.showEquipment;
            }
            finally
            {
                hydrating = false;
            }

            var products = value.products ?? Array.Empty<ItemProductInfo>();
            ProductsGrid.ItemsSource = products;
            foreach (var product in products)
                product.Icon = GetCachedIcon(product.iconKey);

            if (!shoppingDirty || shoppingSaving)
            {
                shoppingDraft = (value.shoppingList ?? Array.Empty<ItemShoppingEntryInfo>()).ToList();
                shoppingDirty = false;
                shoppingSaving = false;
            }
            ShoppingGrid.ItemsSource = shoppingDraft.ToArray();
            foreach (var entry in shoppingDraft)
                entry.Icon = GetCachedIcon(entry.iconKey);

            var results = value.searchResults ?? Array.Empty<ItemSearchResultInfo>();
            SearchResultsGrid.ItemsSource = results;
            foreach (var result in results)
                result.Icon = GetCachedIcon(result.iconKey);

            if (!PickupListText.IsFocused)
                PickupListText.Text = ItemsInputValidator.FormatPickupList((value.pickupFilter ?? Array.Empty<ItemPickupEntryInfo>()).Select(entry => (entry.codeName, entry.pickOnlyChar)));
            if (!SellListText.IsFocused)
                SellListText.Text = string.Join(Environment.NewLine, value.sellFilter ?? Array.Empty<string>());
            if (!StoreListText.IsFocused)
                StoreListText.Text = string.Join(Environment.NewLine, value.storeFilter ?? Array.Empty<string>());

            ProductsStatus.Text = value.productsBusy ? "Loading products…"
                : value.productsTruncated ? "Showing the first 2,000 products."
                : products.Length + " products loaded.";
            SearchStatus.Text = value.searchBusy ? "Searching…"
                : value.searchTruncated ? $"Showing 5,000 of {value.searchTotal:N0} results."
                : $"{value.searchTotal:N0} results.";

            RequestMissingIcons(products, shoppingDraft.ToArray(), results);
            SetConnectionState(true, busy || value.productsBusy || value.searchBusy,
                busy ? "WORKING" : value.productsBusy || value.searchBusy ? "LOADING" : "CONNECTED",
                !value.profileLoaded ? "Connect a character to load this profile's Items config."
                    : !value.referenceReady ? "Waiting for game item data…"
                    : $"{shoppingDraft.Count} shopping entries · {value.sellFilter?.Length ?? 0} sell · {value.storeFilter?.Length ?? 0} store · {value.pickupFilter?.Length ?? 0} pickup");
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

            foreach (var product in ProductsGrid.ItemsSource?.OfType<ItemProductInfo>() ?? Enumerable.Empty<ItemProductInfo>())
                product.Icon = GetCachedIcon(product.iconKey);
            foreach (var entry in ShoppingGrid.ItemsSource?.OfType<ItemShoppingEntryInfo>() ?? Enumerable.Empty<ItemShoppingEntryInfo>())
                entry.Icon = GetCachedIcon(entry.iconKey);
            foreach (var result in SearchResultsGrid.ItemsSource?.OfType<ItemSearchResultInfo>() ?? Enumerable.Empty<ItemSearchResultInfo>())
                result.Icon = GetCachedIcon(result.iconKey);
            RequestMissingIcons(ProductsGrid.ItemsSource?.OfType<ItemProductInfo>().ToArray() ?? Array.Empty<ItemProductInfo>(),
                ShoppingGrid.ItemsSource?.OfType<ItemShoppingEntryInfo>().ToArray() ?? Array.Empty<ItemShoppingEntryInfo>(),
                SearchResultsGrid.ItemsSource?.OfType<ItemSearchResultInfo>().ToArray() ?? Array.Empty<ItemSearchResultInfo>());
        }

        public void MarkRequestFailed()
        {
            if (!shoppingSaving) return;
            shoppingSaving = false;
            shoppingDirty = true;
            ShoppingGrid.ItemsSource = shoppingDraft.ToArray();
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

        private void RequestMissingIcons(ItemProductInfo[] products, ItemShoppingEntryInfo[] shopping, ItemSearchResultInfo[] results)
        {
            var keys = products.Select(item => item.iconKey)
                .Concat(shopping.Select(item => item.iconKey))
                .Concat(results.Select(item => item.iconKey))
                .Where(key => !string.IsNullOrWhiteSpace(key))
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

        private void SetConnectionState(bool connected, bool working, string state, string detail)
        {
            StatusDot.Background = new SolidColorBrush(!connected ? Color.FromRgb(0xF5, 0x9E, 0x0B)
                : working ? Color.FromRgb(0xFB, 0xBF, 0x24) : Color.FromRgb(0x34, 0xD3, 0x99));
            ConnectionText.Text = state;
            ConnectionText.Foreground = new SolidColorBrush(connected ? Color.FromRgb(0x7D, 0xF2, 0xC0) : Color.FromRgb(0xFC, 0xD3, 0x4D));
            ConnectionDetail.Text = detail;
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshRequested?.Invoke();
        private void Original_Click(object sender, RoutedEventArgs e) => OriginalRequested?.Invoke();

        private void StoreCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (initialized && !hydrating && StoreCombo.SelectedIndex >= 0)
                RequestProducts();
        }

        private void StoreFilter_Changed(object sender, RoutedEventArgs e)
        {
            if (initialized && !hydrating)
                RequestProducts();
        }

        private void LoadProducts_Click(object sender, RoutedEventArgs e) => RequestProducts();

        private void RequestProducts()
        {
            if (StoreCombo.SelectedIndex < 0)
                return;
            var search = StoreSearchText.Text ?? string.Empty;
            if (search.Length > 128 || search.Any(char.IsControl))
            {
                SetResult("Store search text must be at most 128 characters without control characters.", true);
                return;
            }
            ProductsRequested?.Invoke(StoreCombo.SelectedIndex, search, ShowEquipmentCheck.IsChecked == true);
        }

        private void AddShopping_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsGrid.SelectedItem is not ItemProductInfo product)
                return;
            try
            {
                var amount = ItemsInputValidator.ParseAmount(ShoppingAmountText.Text);
                var existing = shoppingDraft.FirstOrDefault(item => item.packageCodeName == product.packageCodeName);
                if (existing != null)
                    existing.amount = Math.Min(1_000_000, existing.amount + amount);
                else
                    shoppingDraft.Add(new ItemShoppingEntryInfo
                    {
                        category = product.category,
                        packageCodeName = product.packageCodeName,
                        itemCodeName = product.itemCodeName,
                        name = product.name,
                        amount = amount,
                        iconKey = product.iconKey,
                        Icon = product.Icon
                    });
                shoppingDirty = true;
                ShoppingGrid.ItemsSource = shoppingDraft.ToArray();
                SetResult("Shopping list changed locally. Click Save list to apply it.");
            }
            catch (ArgumentException ex)
            {
                SetResult(ex.Message, true);
            }
        }

        private void ChangeShopping_Click(object sender, RoutedEventArgs e)
        {
            if (ShoppingGrid.SelectedItem is not ItemShoppingEntryInfo entry)
                return;
            try
            {
                entry.amount = ItemsInputValidator.ParseAmount(ShoppingAmountText.Text);
                shoppingDirty = true;
                ShoppingGrid.ItemsSource = shoppingDraft.ToArray();
                SetResult("Shopping amount changed locally. Click Save list to apply it.");
            }
            catch (ArgumentException ex)
            {
                SetResult(ex.Message, true);
            }
        }

        private void RemoveShopping_Click(object sender, RoutedEventArgs e)
        {
            if (ShoppingGrid.SelectedItem is not ItemShoppingEntryInfo entry)
                return;
            shoppingDraft.Remove(entry);
            shoppingDirty = true;
            ShoppingGrid.ItemsSource = shoppingDraft.ToArray();
            SetResult("Shopping entry removed locally. Click Save list to apply it.");
        }

        private void SaveShopping_Click(object sender, RoutedEventArgs e)
        {
            shoppingSaving = true;
            shoppingDirty = false;
            ShoppingRequested?.Invoke(shoppingDraft.ToArray());
        }

        private ItemsFilter BuildFilter()
        {
            if (!int.TryParse(DegreeFromText.Text, out var degreeFrom) || !int.TryParse(DegreeToText.Text, out var degreeTo))
                throw new ArgumentException("Degree values must be whole numbers.");
            var filter = new ItemsFilter
            {
                degreeFrom = degreeFrom,
                degreeTo = degreeTo,
                search = ItemSearchText.Text ?? string.Empty
            };
            foreach (var check in filterChecks)
            {
                var property = typeof(ItemsFilter).GetProperty(check.Key, BindingFlags.Instance | BindingFlags.Public);
                property?.SetValue(filter, check.IsChecked);
            }
            var error = ItemsBridgeContract.ValidateFilter(filter);
            if (error != null)
                throw new ArgumentException(error);
            return filter;
        }

        private void SearchItems_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SearchRequested?.Invoke(BuildFilter());
            }
            catch (ArgumentException ex)
            {
                SetResult(ex.Message, true);
            }
        }

        private void ResetFilters_Click(object sender, RoutedEventArgs e)
        {
            foreach (var check in filterChecks)
                check.IsChecked = false;
            DegreeFromText.Text = "0";
            DegreeToText.Text = "0";
            ItemSearchText.Text = string.Empty;
            FilterActionRequested?.Invoke("clearSearch", string.Empty, false);
        }

        private void FilterAction_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || SearchResultsGrid.SelectedItem is not ItemSearchResultInfo item)
                return;
            var action = button.Tag as string;
            if (!string.IsNullOrEmpty(action))
                FilterActionRequested?.Invoke(action, item.codeName, action == "togglePickupOnlyChar");
        }

        private void SaveSellList_Click(object sender, RoutedEventArgs e)
        {
            try { ListRequested?.Invoke("sell", ItemsInputValidator.ParseCodeNameList(SellListText.Text)); }
            catch (ArgumentException ex) { SetResult(ex.Message, true); }
        }

        private void SaveStoreList_Click(object sender, RoutedEventArgs e)
        {
            try { ListRequested?.Invoke("store", ItemsInputValidator.ParseCodeNameList(StoreListText.Text)); }
            catch (ArgumentException ex) { SetResult(ex.Message, true); }
        }

        private void SavePickupList_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ListRequested?.Invoke("pickup", ItemsInputValidator.ParsePickupList(PickupListText.Text));
            }
            catch (ArgumentException ex)
            {
                SetResult(ex.Message, true);
            }
        }

        private void Option_Changed(object sender, RoutedEventArgs e)
        {
            if (hydrating || sender is not CheckBox check || !check.IsChecked.HasValue)
                return;
            var name = check.Name switch
            {
                nameof(ShoppingEnabledCheck) => "shoppingEnabled",
                nameof(RepairGearCheck) => "repairGear",
                nameof(SellPetCheck) => "sellPetItems",
                nameof(StorePetCheck) => "storePetItems",
                nameof(UseAbilityPetCheck) => "useAbilityPet",
                nameof(JustPickMyItemsCheck) => "justPickMyItems",
                nameof(DontPickupBerzerkCheck) => "pickupInBerzerk",
                nameof(DontPickupBottingCheck) => "pickupWhileBotting",
                nameof(PickupGoldCheck) => "pickupGold",
                nameof(PickupRareCheck) => "pickupRareItems",
                nameof(PickupBlueCheck) => "pickupBlueItems",
                nameof(PickupQuestCheck) => "pickupQuestItems",
                nameof(PickupEquipsCheck) => "pickupAnyEquips",
                nameof(PickupEverythingCheck) => "pickupEverything",
                _ => null
            };
            if (name == null)
                return;
            var value = check.IsChecked.Value;
            if (check == DontPickupBerzerkCheck || check == DontPickupBottingCheck)
                value = !value;
            OptionRequested?.Invoke(name, value);
        }
    }

    public class FilterCheckItem : INotifyPropertyChanged
    {
        private bool _isChecked;
        public string Key { get; set; }
        public string Label { get; set; }
        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (_isChecked == value) return;
                _isChecked = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
            }
        }
        public event PropertyChangedEventHandler PropertyChanged;
    }
}
