#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
#if ITEMS_MANAGER
using ItemShoppingEntryInfo = OasisBot.Manager.Models.ItemShoppingEntryInfo;
using ItemsFilter = OasisBot.Manager.Models.ItemsFilter;
#else
using ItemShoppingEntryInfo = RSBot.Core.Bridge.ItemShoppingEntryInfo;
using ItemsFilter = RSBot.Core.Bridge.ItemsFilter;
#endif


namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Shared Items contract. Persistent settings map to the original
    /// PlayerConfig.Profile.Shopping and PlayerConfig.Profile.Pickup objects.
    /// </summary>
    public static class ItemsBridgeContract
    {
        public static readonly string[] OptionNames =
        {
            "shoppingEnabled", "repairGear", "sellPetItems", "storePetItems",
            "pickupGold", "pickupRareItems", "pickupBlueItems", "pickupQuestItems",
            "pickupAnyEquips", "pickupEverything", "pickupWhileBotting", "pickupWhileAttacking",
            "pickupInBerzerk", "justPickMyItems", "useAbilityPet"
        };

        public static readonly string[] ListNames = { "sell", "store", "pickup" };
        public static readonly string[] ActionNames =
        {
            "refresh", "toggleSell", "toggleStore", "togglePickup",
            "togglePickupOnlyChar", "clearSell", "clearStore", "clearPickup", "clearSearch"
        };

        public static bool IsOption(string name) => OptionNames.Contains(name, StringComparer.Ordinal);
        public static bool IsList(string name) => ListNames.Contains(name, StringComparer.Ordinal);
        public static bool IsAction(string name) => ActionNames.Contains(name, StringComparer.Ordinal);
        public static bool IsValidStore(int category) => category >= 0 && category <= 4;

        public static bool IsValidCodeName(string? value)
        {
            return !string.IsNullOrWhiteSpace(value)
                && value.Length <= 64
                && !value.Any(char.IsControl)
                && !value.Any(char.IsWhiteSpace)
                && !value.Contains('|');
        }

        public static string? ValidateList(string name, string[]? values)
        {
            if (!IsList(name))
                return "Unknown Items list: " + name;
            if (values == null)
                return "Items list cannot be null.";
            if (values.Length > 4096)
                return "Items lists cannot contain more than 4096 entries.";

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var value in values)
            {
                if (name == "pickup")
                {
                    var error = ValidatePickupEntry(value);
                    if (error != null)
                        return error;
                    var codeName = value.Split('|')[0];
                    if (!seen.Add(codeName))
                        return "Pickup lists cannot contain duplicate item code names.";
                }
                else
                {
                    if (!IsValidCodeName(value))
                        return "Item code names must be 1–64 characters without whitespace, control characters, or '|'.";
                    if (!seen.Add(value))
                        return "Items lists cannot contain duplicate item code names.";
                }
            }
            return null;
        }

        public static string? ValidatePickupEntry(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "Pickup entries cannot be empty.";
            var parts = value.Split('|');
            if (parts.Length != 2 || !IsValidCodeName(parts[0]) || !bool.TryParse(parts[1], out _))
                return "Pickup entries must use the format ItemCodeName|True or ItemCodeName|False.";
            return null;
        }

        public static string? ValidateShopping(ItemShoppingEntryInfo[]? entries)
        {
            if (entries == null)
                return "Shopping list cannot be null.";
            if (entries.Length > 512)
                return "The shopping list cannot contain more than 512 entries.";
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (entry == null || !IsValidStore(entry.category))
                    return "Shopping entries contain an invalid store category.";
                if (!IsValidCodeName(entry.packageCodeName))
                    return "Shopping entries contain an invalid package code name.";
                if (entry.amount < 1 || entry.amount > 1_000_000)
                    return "Shopping amounts must be whole numbers between 1 and 1,000,000.";
                if (!seen.Add(entry.packageCodeName))
                    return "The shopping list cannot contain duplicate package entries.";
            }
            return null;
        }

        public static string? ValidateFilter(ItemsFilter? filter)
        {
            if (filter == null)
                return "Item filter is required.";
            if (filter.degreeFrom < 0 || filter.degreeFrom > 100 || filter.degreeTo < 0 || filter.degreeTo > 100)
                return "Degree values must be between 0 and 100.";
            if (filter.degreeFrom > filter.degreeTo)
                return "Minimum degree cannot be greater than maximum degree.";
            if (filter.search?.Length > 128 || filter.search?.Any(char.IsControl) == true)
                return "Item search text must be at most 128 characters without control characters.";
            return null;
        }
    }
}
