using System;
using System.Linq;
using RSBot.Core.Bridge;

namespace OasisBot.Manager.Services
{
    /// <summary>
    /// Manager-side parsing for Inventory lists. Validation remains shared with
    /// the bot bridge so malformed code names are rejected on both sides.
    /// </summary>
    public static class InventoryInputValidator
    {
        public static string[] ParseCodeNameList(string text)
        {
            if (text == null)
                return Array.Empty<string>();

            var values = text
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(value => value.Trim())
                .Where(value => value.Length > 0)
                .ToArray();
            var error = InventoryBridgeContract.ValidateList("itemsAtTrainplace", values);
            if (error != null)
                throw new ArgumentException(error);
            return values;
        }

        public static bool IsValidCodeName(string value)
        {
            return !string.IsNullOrWhiteSpace(value)
                && value.Length <= 64
                && !value.Any(char.IsControl)
                && !value.Any(char.IsWhiteSpace);
        }

        public static bool IsValidContainer(int containerIndex)
        {
            return InventoryBridgeContract.IsValidContainer(containerIndex);
        }
    }
}
