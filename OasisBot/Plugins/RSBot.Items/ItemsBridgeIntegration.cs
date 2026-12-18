using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RSBot.Core;
using RSBot.Core.Bridge;
using RSBot.Core.Client;
using RSBot.Core.Client.ReferenceObjects;
using RSBot.Core.Components;
using RSBot.Core.Objects;
using RSBot.Core.PlayerConfigProfile;
using Action = System.Action;

namespace RSBot.Items;

internal static class ItemsBridgeIntegration
{
    private static SynchronizationContext _uiContext;
    private static ItemProductInfo[] _products = Array.Empty<ItemProductInfo>();
    private static ItemSearchResultInfo[] _searchResults = Array.Empty<ItemSearchResultInfo>();
    private static int _productVersion;
    private static int _searchVersion;
    private static bool _productsBusy;
    private static bool _searchBusy;
    private static bool _productsTruncated;
    private static bool _searchTruncated;
    private static int _searchTotal;
    private static int _productCategory;
    private static string _productSearch = string.Empty;
    private static bool _showEquipment;
    private static string _productKey = string.Empty;

    private static readonly string[] StoreNames = { "Potion trader", "Stable keeper", "Protector trader", "Weapon trader", "Accessory trader" };

    public static void Register()
    {
        _uiContext = SynchronizationContext.Current;
        ItemsBridge.GetState = BuildState;
        ItemsBridge.SetOption = SetOption;
        ItemsBridge.SetList = SetList;
        ItemsBridge.SetShopping = SetShopping;
        ItemsBridge.LoadProducts = LoadProducts;
        ItemsBridge.Search = Search;
        ItemsBridge.RunAction = RunAction;
        ItemsBridge.LastActionError = null;
        ItemsBridge.LastActionMessage = null;
        Core.Event.EventManager.SubscribeEvent("OnAgentServerDisconnected", new Action(HandleDisconnected));
        Core.Event.EventManager.SubscribeEvent("OnLoadCharacter", new Action(HandleDisconnected));
    }

    private static void HandleDisconnected()
    {
        RunOnUi(() =>
        {
            ++_productVersion;
            ++_searchVersion;
            _products = Array.Empty<ItemProductInfo>();
            _searchResults = Array.Empty<ItemSearchResultInfo>();
            _productsBusy = false;
            _searchBusy = false;
            _productsTruncated = false;
            _searchTruncated = false;
            _searchTotal = 0;
            _productKey = string.Empty;
            ItemsBridge.LastActionError = null;
            ItemsBridge.LastActionMessage = null;
        });
    }

    private static ItemsSettings BuildState()
    {
        ItemsSettings state = null;
        RunOnUi(() => state = BuildStateCore());
        return state;
    }

    private static ItemsSettings BuildStateCore()
    {
        var shoppingDefaults = new TownConfig();
        var pickupDefaults = new PickupConfig();
        var state = new ItemsSettings
        {
            profileLoaded = HasActiveCharacterConfig(),
            playerReady = Game.Player != null && Game.Ready,
            referenceReady = Game.ReferenceManager != null && Game.ReferenceManager.ItemData.Count > 0,
            botRunning = Kernel.Bot?.Running ?? false,
            shoppingEnabled = shoppingDefaults.Enabled,
            repairGear = shoppingDefaults.RepairGear,
            sellPetItems = shoppingDefaults.SellPetItems,
            storePetItems = shoppingDefaults.StorePetItems,
            pickupGold = pickupDefaults.PickupGold,
            pickupRareItems = pickupDefaults.PickupRareItems,
            pickupBlueItems = pickupDefaults.PickupBlueItems,
            pickupQuestItems = pickupDefaults.PickupQuestItems,
            pickupAnyEquips = pickupDefaults.PickupAnyEquips,
            pickupEverything = pickupDefaults.PickupEverything,
            pickupWhileBotting = pickupDefaults.PickupWhileBotting,
            pickupWhileAttacking = pickupDefaults.PickupWhileAttacking,
            pickupInBerzerk = pickupDefaults.PickupInBerzerk,
            justPickMyItems = pickupDefaults.JustPickMyItems,
            useAbilityPet = pickupDefaults.UseAbilityPet,
            shoppingList = Array.Empty<ItemShoppingEntryInfo>(),
            sellFilter = Array.Empty<string>(),
            storeFilter = Array.Empty<string>(),
            pickupFilter = Array.Empty<ItemPickupEntryInfo>(),
            products = _products,
            productsBusy = _productsBusy,
            productsTruncated = _productsTruncated,
            productCategory = _productCategory,
            productSearch = _productSearch,
            showEquipment = _showEquipment,
            searchResults = ApplyFilterFlags(_searchResults),
            searchBusy = _searchBusy,
            searchTruncated = _searchTruncated,
            searchTotal = _searchTotal,
            lastActionError = ItemsBridge.LastActionError,
            lastActionMessage = ItemsBridge.LastActionMessage
        };

        if (!state.profileLoaded)
            return state;

        var shopping = PlayerConfig.Profile.Shopping;
        var pickup = PlayerConfig.Profile.Pickup;
        state.shoppingEnabled = shopping.Enabled;
        state.repairGear = shopping.RepairGear;
        state.sellPetItems = shopping.SellPetItems;
        state.storePetItems = shopping.StorePetItems;
        state.pickupGold = pickup.PickupGold;
        state.pickupRareItems = pickup.PickupRareItems;
        state.pickupBlueItems = pickup.PickupBlueItems;
        state.pickupQuestItems = pickup.PickupQuestItems;
        state.pickupAnyEquips = pickup.PickupAnyEquips;
        state.pickupEverything = pickup.PickupEverything;
        state.pickupWhileBotting = pickup.PickupWhileBotting;
        state.pickupWhileAttacking = pickup.PickupWhileAttacking;
        state.pickupInBerzerk = pickup.PickupInBerzerk;
        state.justPickMyItems = pickup.JustPickMyItems;
        state.useAbilityPet = pickup.UseAbilityPet;
        state.shoppingList = BuildShoppingList(shopping);
        state.sellFilter = shopping.SellList?.ToArray() ?? Array.Empty<string>();
        state.storeFilter = shopping.StoreList?.ToArray() ?? Array.Empty<string>();
        state.pickupFilter = ParsePickupFilter(shopping.PickupList);
        return state;
    }

    private static ItemShoppingEntryInfo[] BuildShoppingList(TownConfig shopping)
    {
        var result = new List<ItemShoppingEntryInfo>();
        var groups = new[] { shopping.PotionGroup, shopping.StableGroup, shopping.ProtectorGroup, shopping.WeaponGroup, shopping.AccessoryGroup };
        for (var category = 0; category < groups.Length; category++)
        {
            if (groups[category] == null)
                continue;
            foreach (var value in groups[category])
            {
                var parts = value.Split('|');
                if (parts.Length != 2 || !int.TryParse(parts[1], out var amount) || amount <= 0)
                    continue;
                var product = ResolveProduct(parts[0]);
                if (product == null)
                    continue;
                result.Add(new ItemShoppingEntryInfo
                {
                    category = category,
                    packageCodeName = parts[0],
                    itemCodeName = product.itemCodeName,
                    name = product.name,
                    amount = amount,
                    iconKey = product.iconKey
                });
            }
        }
        return result.ToArray();
    }

    private static ItemPickupEntryInfo[] ParsePickupFilter(List<string> values)
    {
        if (values == null)
            return Array.Empty<ItemPickupEntryInfo>();
        var result = new List<ItemPickupEntryInfo>();
        foreach (var value in values)
        {
            var parts = value?.Split('|');
            if (parts != null && parts.Length == 2 && bool.TryParse(parts[1], out var pickOnlyChar))
                result.Add(new ItemPickupEntryInfo { codeName = parts[0], pickOnlyChar = pickOnlyChar });
        }
        return result.ToArray();
    }

    private static ItemProductInfo ResolveProduct(string packageCodeName)
    {
        try
        {
            var good = Game.ReferenceManager?.GetRefShopGood(packageCodeName);
            var package = Game.ReferenceManager?.GetRefPackageItem(good?.RefPackageItemCodeName);
            var item = Game.ReferenceManager?.GetRefItem(package?.RefItemCodeName);
            if (item == null)
                return null;
            return new ItemProductInfo
            {
                packageCodeName = packageCodeName,
                itemCodeName = item.CodeName,
                name = item.GetRealName(),
                maxStack = item.MaxStack,
                iconKey = "perk:" + item.ID
            };
        }
        catch
        {
            return null;
        }
    }

    private static bool HasActiveCharacterConfig() =>
        PlayerConfig.IsLoaded && Game.Ready && Game.Player != null &&
        string.Equals(PlayerConfig.LoadedCharacter, Game.Player.Name, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(PlayerConfig.LoadedServer, Game.JoinedServer, StringComparison.OrdinalIgnoreCase);

    private static void RequireCharacter(RSBot.Core.Objects.Player expectedPlayer)
    {
        if (!HasActiveCharacterConfig() || !ReferenceEquals(expectedPlayer, Game.Player))
            throw new InvalidOperationException("Character changed or disconnected; reconnect and try again.");
    }

    private static string SetOption(string name, bool value)
    {
        if (!ItemsBridgeContract.IsOption(name))
            return "Unknown Items option: " + name;
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Items config is loaded.";

        var expectedPlayer = Game.Player;
        try
        {
            RunOnUi(() =>
            {
                RequireCharacter(expectedPlayer);
                var shopping = PlayerConfig.Profile.Shopping;
                var pickup = PlayerConfig.Profile.Pickup;
                switch (name)
                {
                    case "shoppingEnabled": shopping.Enabled = value; ShoppingManager.Enabled = value; break;
                    case "repairGear": shopping.RepairGear = value; ShoppingManager.RepairGear = value; break;
                    case "sellPetItems": shopping.SellPetItems = value; ShoppingManager.SellPetItems = value; break;
                    case "storePetItems": shopping.StorePetItems = value; ShoppingManager.StorePetItems = value; break;
                    case "pickupGold": pickup.PickupGold = value; break;
                    case "pickupRareItems": pickup.PickupRareItems = value; break;
                    case "pickupBlueItems": pickup.PickupBlueItems = value; break;
                    case "pickupQuestItems": pickup.PickupQuestItems = value; break;
                    case "pickupAnyEquips": pickup.PickupAnyEquips = value; break;
                    case "pickupEverything": pickup.PickupEverything = value; break;
                    case "pickupWhileBotting":
                        pickup.PickupWhileBotting = value;
                        pickup.PickupWhileAttacking = value;
                        break;
                    case "pickupWhileAttacking": pickup.PickupWhileAttacking = value; break;
                    case "pickupInBerzerk": pickup.PickupInBerzerk = value; break;
                    case "justPickMyItems": pickup.JustPickMyItems = value; break;
                    case "useAbilityPet": pickup.UseAbilityPet = value; break;
                }
                PlayerConfig.Save();
            });
            ItemsBridge.LastActionError = null;
            ItemsBridge.LastActionMessage = null;
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            ItemsBridge.LastActionError = ex.Message;
            ItemsBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static string SetList(string name, string[] values)
    {
        var validationError = ItemsBridgeContract.ValidateList(name, values);
        if (validationError != null)
            return validationError;
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Items config is loaded.";

        var expectedPlayer = Game.Player;
        try
        {
            RunOnUi(() =>
            {
                RequireCharacter(expectedPlayer);
                var shopping = PlayerConfig.Profile.Shopping;
                if (name == "pickup" && ItemsBridgeContract.ValidateList("pickup", shopping.PickupList?.ToArray() ?? Array.Empty<string>()) != null)
                    throw new InvalidOperationException("Existing pickup data is malformed; review it in Original bot before editing.");
                switch (name)
                {
                    case "sell":
                        shopping.SellList = values.ToList();
                        ShoppingManager.SellFilter = new List<string>(shopping.SellList);
                        ShoppingManager.SaveFilters();
                        break;
                    case "store":
                        shopping.StoreList = values.ToList();
                        ShoppingManager.StoreFilter = new List<string>(shopping.StoreList);
                        ShoppingManager.SaveFilters();
                        break;
                    case "pickup":
                        shopping.PickupList = values.ToList();
                        PickupManager.PickupFilter.Clear();
                        foreach (var value in values)
                        {
                            var parts = value.Split('|');
                            PickupManager.PickupFilter.Add((parts[0], bool.Parse(parts[1])));
                        }
                        break;
                }
                PlayerConfig.Save();
            });
            ItemsBridge.LastActionError = null;
            ItemsBridge.LastActionMessage = null;
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            ItemsBridge.LastActionError = ex.Message;
            ItemsBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static string SetShopping(ItemShoppingEntryInfo[] entries)
    {
        var validationError = ItemsBridgeContract.ValidateShopping(entries);
        if (validationError != null)
            return validationError;
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Items config is loaded.";

        var expectedPlayer = Game.Player;
        try
        {
            RunOnUi(() =>
            {
                RequireCharacter(expectedPlayer);
                var current = PlayerConfig.Profile.Shopping;
                foreach (var oldGroup in new[] { current.PotionGroup, current.StableGroup, current.ProtectorGroup, current.WeaponGroup, current.AccessoryGroup })
                {
                    foreach (var oldEntry in oldGroup ?? new List<string>())
                    {
                        var parts = oldEntry?.Split('|');
                        if (parts == null || parts.Length != 2 || !int.TryParse(parts[1], out var amount) || amount <= 0 || ResolveProduct(parts[0]) == null)
                            throw new InvalidOperationException("Existing shopping entries could not be read; review them in Original bot before saving.");
                    }
                }
                var resolved = new List<(ItemShoppingEntryInfo Entry, RefShopGood Good)>();
                foreach (var entry in entries)
                {
                    var good = Game.ReferenceManager?.GetRefShopGood(entry.packageCodeName);
                    var package = Game.ReferenceManager?.GetRefPackageItem(good?.RefPackageItemCodeName);
                    var item = Game.ReferenceManager?.GetRefItem(package?.RefItemCodeName);
                    if (good == null || item == null)
                        throw new InvalidOperationException("Unknown shopping package: " + entry.packageCodeName);
                    resolved.Add((entry, good));
                }

                var groups = new[] { new List<string>(), new List<string>(), new List<string>(), new List<string>(), new List<string>() };
                foreach (var pair in resolved)
                    groups[pair.Entry.category].Add(pair.Entry.packageCodeName + "|" + pair.Entry.amount);

                var shopping = PlayerConfig.Profile.Shopping;
                shopping.PotionGroup = groups[0];
                shopping.StableGroup = groups[1];
                shopping.ProtectorGroup = groups[2];
                shopping.WeaponGroup = groups[3];
                shopping.AccessoryGroup = groups[4];

                ShoppingManager.ShoppingList ??= new Dictionary<RefShopGood, int>();
                ShoppingManager.ShoppingList.Clear();
                foreach (var pair in resolved)
                    ShoppingManager.ShoppingList[pair.Good] = pair.Entry.amount;
                PlayerConfig.Save();
            });
            ItemsBridge.LastActionError = null;
            ItemsBridge.LastActionMessage = "Shopping list saved.";
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            ItemsBridge.LastActionError = ex.Message;
            ItemsBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static string LoadProducts(int category, string search, bool showEquipment)
    {
        if (!ItemsBridgeContract.IsValidStore(category))
            return "Invalid store category.";
        if (search?.Length > 128 || search?.Any(char.IsControl) == true)
            return "Store search text must be at most 128 characters without control characters.";
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Items config is loaded.";
        if (Game.ReferenceManager == null || Game.ReferenceManager.ItemData.Count == 0)
            return "Game item data is not loaded yet.";

        var key = category + "|" + search + "|" + showEquipment;
        var started = false;
        var expectedPlayer = Game.Player;
        RunOnUi(() =>
        {
            RequireCharacter(expectedPlayer);
            if (_productKey == key && !_productsBusy)
                return;
            started = true;
            _productKey = key;
            _productCategory = category;
            _productSearch = search ?? string.Empty;
            _showEquipment = showEquipment;
            _productsBusy = true;
            _productsTruncated = false;
            _products = Array.Empty<ItemProductInfo>();
            var version = ++_productVersion;
            var profile = ProfileManager.SelectedProfile;
            var referenceManager = Game.ReferenceManager;
            Task.Run(() =>
            {
                try
                {
                    var built = BuildProducts(referenceManager, category, search ?? string.Empty, showEquipment);
                    RunOnUi(() =>
                    {
                        if (!HasActiveCharacterConfig() || !ReferenceEquals(expectedPlayer, Game.Player) || version != _productVersion || !string.Equals(profile, ProfileManager.SelectedProfile, StringComparison.OrdinalIgnoreCase) || !ReferenceEquals(referenceManager, Game.ReferenceManager))
                            return;
                        _products = built.Products;
                        _productsTruncated = built.Truncated;
                        _productsBusy = false;
                    });
                }
                catch (Exception ex)
                {
                    RunOnUi(() =>
                    {
                        if (version != _productVersion) return;
                        _productsBusy = false;
                        ItemsBridge.LastActionError = "Could not load store products: " + ex.Message;
                        ItemsBridge.LastActionMessage = null;
                    });
                }
            });
        });
        ItemsBridge.LastActionError = null;
        ItemsBridge.LastActionMessage = started ? "Loading store products…" : "Store products are already loaded.";
        return null;
    }

    private static (ItemProductInfo[] Products, bool Truncated) BuildProducts(ReferenceManager referenceManager, int category, string search, bool showEquipment)
    {
        var groups = new List<RefShopGroup>[5];
        for (var i = 0; i < groups.Length; i++)
            groups[i] = new List<RefShopGroup>();

        foreach (var group in referenceManager.ShopGroups.Values)
        {
            var code = group.CodeName ?? string.Empty;
            if (code.Contains("MALL_", StringComparison.OrdinalIgnoreCase))
                continue;
            if (code.Contains("POTION", StringComparison.OrdinalIgnoreCase)) groups[0].Add(group);
            if (code.Contains("STABLE", StringComparison.OrdinalIgnoreCase)) groups[1].Add(group);
            if (code.Contains("ARMOR", StringComparison.OrdinalIgnoreCase)) groups[2].Add(group);
            if (code.Contains("SMITH", StringComparison.OrdinalIgnoreCase)) groups[3].Add(group);
            if (code.Contains("ACCESSORY", StringComparison.OrdinalIgnoreCase)) groups[4].Add(group);
        }

        var result = new List<ItemProductInfo>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in groups[category])
        {
            foreach (var good in referenceManager.GetRefShopGoods(group))
            {
                var package = referenceManager.GetRefPackageItem(good.RefPackageItemCodeName);
                var item = referenceManager.GetRefItem(package?.RefItemCodeName);
                if (item == null || (!showEquipment && item.TypeID2 == 1))
                    continue;
                if ((package?.RefPackageItemCodeName ?? string.Empty).Contains("_MALL_", StringComparison.OrdinalIgnoreCase))
                    continue;
                var name = item.GetRealName();
                if (!string.IsNullOrEmpty(search) && name.IndexOf(search, StringComparison.InvariantCultureIgnoreCase) < 0)
                    continue;
                if (!seen.Add(item.CodeName))
                    continue;
                var tab = referenceManager.GetTab(good.RefTabCodeName);
                var tabName = tab == null ? string.Empty : referenceManager.GetTranslation(tab.StrID128_Tab);
                result.Add(new ItemProductInfo
                {
                    category = category,
                    packageCodeName = good.RefPackageItemCodeName,
                    itemCodeName = item.CodeName,
                    name = name,
                    tabName = tabName,
                    maxStack = item.MaxStack,
                    iconKey = "perk:" + item.ID
                });
            }
        }

        result = result.OrderBy(item => item.tabName, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.name, StringComparer.OrdinalIgnoreCase).ToList();
        var truncated = result.Count > 2000;
        if (truncated)
            result = result.Take(2000).ToList();
        return (result.ToArray(), truncated);
    }

    private static string Search(ItemsFilter filter)
    {
        var validationError = ItemsBridgeContract.ValidateFilter(filter);
        if (validationError != null)
            return validationError;
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Items config is loaded.";
        if (Game.ReferenceManager == null || Game.ReferenceManager.ItemData.Count == 0)
            return "Game item data is not loaded yet.";

        var expectedPlayer = Game.Player;
        RunOnUi(() =>
        {
            RequireCharacter(expectedPlayer);
            var version = ++_searchVersion;
            _searchBusy = true;
            _searchResults = Array.Empty<ItemSearchResultInfo>();
            _searchTotal = 0;
            _searchTruncated = false;
            var profile = ProfileManager.SelectedProfile;
            var referenceManager = Game.ReferenceManager;
            var snapshot = filter;
            Task.Run(() =>
            {
                try
                {
                    var built = BuildSearchResults(referenceManager, snapshot);
                    RunOnUi(() =>
                    {
                        if (!HasActiveCharacterConfig() || !ReferenceEquals(expectedPlayer, Game.Player) || version != _searchVersion || !string.Equals(profile, ProfileManager.SelectedProfile, StringComparison.OrdinalIgnoreCase) || !ReferenceEquals(referenceManager, Game.ReferenceManager))
                            return;
                        _searchResults = built.Items;
                        _searchTotal = built.Total;
                        _searchTruncated = built.Truncated;
                        _searchBusy = false;
                    });
                }
                catch (Exception ex)
                {
                    RunOnUi(() =>
                    {
                        if (version != _searchVersion) return;
                        _searchBusy = false;
                        ItemsBridge.LastActionError = "Could not search the item catalog: " + ex.Message;
                        ItemsBridge.LastActionMessage = null;
                    });
                }
            });
        });
        ItemsBridge.LastActionError = null;
        ItemsBridge.LastActionMessage = "Searching item catalog…";
        return null;
    }

    private static (ItemSearchResultInfo[] Items, int Total, bool Truncated) BuildSearchResults(ReferenceManager referenceManager, ItemsFilter filter)
    {
        var filters = BuildTypeFilters(filter);
        if (filters.Count == 0)
            filters.Add(new TypeIdFilter { CompareByTypeID1 = true, TypeID1 = 3 });

        var gender = ObjectGender.Neutral;
        if (filter.male && !filter.female) gender = ObjectGender.Male;
        if (filter.female && !filter.male) gender = ObjectGender.Female;

        var items = referenceManager.GetFilteredItems(filters, (byte)filter.degreeFrom, (byte)filter.degreeTo, gender, filter.rare, filter.search)
            .GroupBy(item => item.CodeName)
            .Select(group => group.First())
            .OrderBy(item => item.GetRealName(), StringComparer.OrdinalIgnoreCase)
            .ToList();
        var total = items.Count;
        var truncated = items.Count > 5000;
        if (truncated)
            items = items.Take(5000).ToList();

        var results = items.Select(item => new ItemSearchResultInfo
        {
            itemId = item.ID,
            codeName = item.CodeName,
            name = item.GetRealName(),
            level = item.ReqLevel1,
            degree = item.Degree,
            gender = ((ObjectGender)item.ReqGender).ToString(),
            rarity = item.Rarity.ToString(),
            iconKey = "perk:" + item.ID
        }).ToArray();
        return (results, total, truncated);
    }

    private static List<TypeIdFilter> BuildTypeFilters(ItemsFilter filter)
    {
        var filters = new List<TypeIdFilter>();
        void Weapon(byte type, bool enabled) { if (enabled) filters.Add(new TypeIdFilter(3, 1, 6, type)); }

        Weapon(2, filter.sword);
        Weapon(3, filter.blade);
        Weapon(4, filter.spear);
        Weapon(5, filter.glave);
        Weapon(6, filter.bow);
        Weapon(7, filter.oneHSword);
        Weapon(8, filter.twoHSword);
        Weapon(9, filter.axe);
        Weapon(10, filter.wRod);
        Weapon(11, filter.staff);
        Weapon(12, filter.xBow);
        Weapon(13, filter.dagger);
        Weapon(14, filter.harp);
        Weapon(15, filter.cRod);
        if (filter.shield)
        {
            if (filter.european) filters.Add(new TypeIdFilter(3, 1, 4, 2));
            if (filter.chinese) filters.Add(new TypeIdFilter(3, 1, 4, 1));
            if (!filter.european && !filter.chinese)
            {
                filters.Add(new TypeIdFilter(3, 1, 4, 1));
                filters.Add(new TypeIdFilter(3, 1, 4, 2));
            }
        }

        var cloth = new byte[3, 2];
        if (filter.clothes) { if (filter.european) cloth[0, 0] = 9; if (filter.chinese) cloth[0, 1] = 1; }
        if (filter.light) { if (filter.european) cloth[1, 0] = 10; if (filter.chinese) cloth[1, 1] = 2; }
        if (filter.heavy) { if (filter.european) cloth[2, 0] = 11; if (filter.chinese) cloth[2, 1] = 3; }
        for (var x = 0; x < 3; x++)
        for (var z = 0; z < 2; z++)
        {
            if (cloth[x, z] == 0) continue;
            if (filter.head) filters.Add(new TypeIdFilter(3, 1, cloth[x, z], 1));
            if (filter.shoulder) filters.Add(new TypeIdFilter(3, 1, cloth[x, z], 2));
            if (filter.chest) filters.Add(new TypeIdFilter(3, 1, cloth[x, z], 3));
            if (filter.legs) filters.Add(new TypeIdFilter(3, 1, cloth[x, z], 4));
            if (filter.hand) filters.Add(new TypeIdFilter(3, 1, cloth[x, z], 5));
            if (filter.boot) filters.Add(new TypeIdFilter(3, 1, cloth[x, z], 6));
        }

        if (filter.ring)
        {
            if (filter.european) filters.Add(new TypeIdFilter(3, 1, 12, 3));
            if (filter.chinese) filters.Add(new TypeIdFilter(3, 1, 5, 3));
            if (!filter.european && !filter.chinese)
            {
                filters.Add(new TypeIdFilter(3, 1, 5, 3));
                filters.Add(new TypeIdFilter(3, 1, 12, 3));
            }
        }
        if (filter.necklace)
        {
            if (filter.european) filters.Add(new TypeIdFilter(3, 1, 12, 2));
            if (filter.chinese) filters.Add(new TypeIdFilter(3, 1, 5, 2));
            if (!filter.european && !filter.chinese)
            {
                filters.Add(new TypeIdFilter(3, 1, 5, 2));
                filters.Add(new TypeIdFilter(3, 1, 12, 2));
            }
        }
        if (filter.earring)
        {
            if (filter.european) filters.Add(new TypeIdFilter(3, 1, 12, 1));
            if (filter.chinese) filters.Add(new TypeIdFilter(3, 1, 5, 1));
            if (!filter.european && !filter.chinese)
            {
                filters.Add(new TypeIdFilter(3, 1, 5, 1));
                filters.Add(new TypeIdFilter(3, 1, 12, 1));
            }
        }

        if (filter.alchemy)
        {
            for (byte i = 1; i <= 3; i++) filters.Add(new TypeIdFilter(3, 3, 10, i));
            for (byte i = 1; i <= 10; i++) filters.Add(new TypeIdFilter(3, 3, 11, i));
        }
        if (filter.quest) filters.Add(new TypeIdFilter(item => ((RefObjItem)item).IsQuest));
        if (filter.ammo)
        {
            filters.Add(new TypeIdFilter(3, 3, 4, 1));
            filters.Add(new TypeIdFilter(3, 3, 4, 2));
        }
        if (filter.coin) filters.Add(new TypeIdFilter(3, 3, 5, 1));
        if (filter.other) filters.Add(new TypeIdFilter { CompareByTypeID2 = true, TypeID2 = 3 });
        return filters;
    }

    private static ItemSearchResultInfo[] ApplyFilterFlags(ItemSearchResultInfo[] results)
    {
        if (results.Length == 0 || !HasActiveCharacterConfig())
            return results;
        var sell = new HashSet<string>(PlayerConfig.Profile.Shopping.SellList ?? new List<string>(), StringComparer.Ordinal);
        var store = new HashSet<string>(PlayerConfig.Profile.Shopping.StoreList ?? new List<string>(), StringComparer.Ordinal);
        var pickup = ParsePickupFilter(PlayerConfig.Profile.Shopping.PickupList)
            .GroupBy(item => item.codeName, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Last(), StringComparer.Ordinal);
        foreach (var result in results)
        {
            result.sell = sell.Contains(result.codeName);
            result.store = store.Contains(result.codeName);
            result.pickup = pickup.TryGetValue(result.codeName, out var entry) && !entry.pickOnlyChar;
            result.pickupOnlyChar = pickup.TryGetValue(result.codeName, out entry) && entry.pickOnlyChar;
        }
        return results;
    }

    private static string RunAction(string action, string codeName, bool pickOnlyChar)
    {
        if (!ItemsBridgeContract.IsAction(action))
            return "Unknown Items action: " + action;
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Items config is loaded.";
        if (action != "refresh" && action != "clearSearch" && !ItemsBridgeContract.IsValidCodeName(codeName))
            return "A valid item code name is required.";

        var expectedPlayer = Game.Player;
        try
        {
            RunOnUi(() =>
            {
                RequireCharacter(expectedPlayer);
                var shopping = PlayerConfig.Profile.Shopping;
                if ((action == "togglePickup" || action == "togglePickupOnlyChar" || action == "clearPickup") &&
                    ItemsBridgeContract.ValidateList("pickup", shopping.PickupList?.ToArray() ?? Array.Empty<string>()) != null)
                    throw new InvalidOperationException("Existing pickup data is malformed; review it in Original bot before editing.");
                switch (action)
                {
                    case "refresh": break;
                    case "toggleSell":
                        if (ShoppingManager.SellFilter.Contains(codeName)) ShoppingManager.SellFilter.Remove(codeName);
                        else ShoppingManager.SellFilter.Add(codeName);
                        ShoppingManager.SaveFilters();
                        break;
                    case "toggleStore":
                        if (ShoppingManager.StoreFilter.Contains(codeName)) ShoppingManager.StoreFilter.Remove(codeName);
                        else ShoppingManager.StoreFilter.Add(codeName);
                        ShoppingManager.SaveFilters();
                        break;
                    case "togglePickup":
                        if (PickupManager.PickupFilter.Any(item => item.CodeName == codeName && item.PickOnlyChar == pickOnlyChar))
                            PickupManager.RemoveFilter(codeName);
                        else
                            PickupManager.AddFilter(codeName, pickOnlyChar);
                        break;
                    case "togglePickupOnlyChar":
                        if (PickupManager.PickupFilter.Any(item => item.CodeName == codeName && item.PickOnlyChar))
                            PickupManager.RemoveFilter(codeName);
                        else
                            PickupManager.AddFilter(codeName, true);
                        break;
                    case "clearSell": ShoppingManager.SellFilter.RemoveAll(item => item == codeName); ShoppingManager.SaveFilters(); break;
                    case "clearStore": ShoppingManager.StoreFilter.RemoveAll(item => item == codeName); ShoppingManager.SaveFilters(); break;
                    case "clearPickup": PickupManager.RemoveFilter(codeName); break;
                    case "clearSearch":
                        ++_searchVersion;
                        _searchResults = Array.Empty<ItemSearchResultInfo>();
                        _searchBusy = false;
                        _searchTotal = 0;
                        _searchTruncated = false;
                        break;
                }
                PlayerConfig.Save();
            });
            ItemsBridge.LastActionError = null;
            ItemsBridge.LastActionMessage = action == "refresh" ? "Items refreshed." : "Item filter saved.";
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            ItemsBridge.LastActionError = ex.Message;
            ItemsBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static void RefreshOriginalView()
    {
        var refresh = ItemsBridge.RefreshView;
        if (refresh == null)
            return;
        RunOnUi(() => refresh());
    }

    private static void RunOnUi(Action action)
    {
        if (_uiContext == null || ReferenceEquals(_uiContext, SynchronizationContext.Current))
        {
            action();
            return;
        }

        Exception error = null;
        _uiContext.Send(_ =>
        {
            try { action(); }
            catch (Exception ex) { error = ex; }
        }, null);
        if (error != null)
            throw error;
    }
}
