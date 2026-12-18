#nullable enable
using System;
using System.Linq;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Shared Inventory contract. Settings map to the original per-character
    /// PlayerConfig.Profile.Inventory object; container selection is view state.
    /// </summary>
    public static class InventoryBridgeContract
    {
        public static readonly string[] OptionNames = { "autoSort" };
        public static readonly string[] ListNames = { "itemsAtTrainplace", "autoUseAccordingToPurpose" };
        public static readonly string[] ActionNames =
        {
            "refresh", "sort", "use", "drop", "moveToPet", "moveToPlayer",
            "useRecall", "useDeath", "useMap", "toggleTrainingItem", "togglePurposeItem"
        };

        public static bool IsOption(string name) => OptionNames.Contains(name, StringComparer.Ordinal);
        public static bool IsList(string name) => ListNames.Contains(name, StringComparer.Ordinal);
        public static bool IsAction(string name) => ActionNames.Contains(name, StringComparer.Ordinal);

        // This is a stale-selection check, not a globally unique item identity.
        public static string ItemFingerprint(uint itemId, ushort amount, byte optLevel, uint durability) =>
            FormattableString.Invariant($"{itemId}:{amount}:{optLevel}:{durability}");

        public static bool IsValidContainer(int containerIndex) => containerIndex >= 0 && containerIndex <= 9;

        public static string? ValidateList(string name, string[]? values)
        {
            if (!IsList(name))
                return "Unknown Inventory list: " + name;
            if (values == null)
                return "Inventory list cannot be null.";
            if (values.Length > 512)
                return "Inventory lists cannot contain more than 512 item code names.";
            var seen = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (var value in values)
            {
                if (string.IsNullOrWhiteSpace(value) || value.Length > 64 || value.Any(char.IsControl) || value.Any(char.IsWhiteSpace))
                    return "Item code names must be 1–64 characters without whitespace or control characters.";
                if (!seen.Add(value))
                    return "Inventory lists cannot contain duplicate item code names.";
            }
            return null;
        }
    }
}
