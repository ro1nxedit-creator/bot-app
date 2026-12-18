using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RSBot.Core.Bridge;

namespace OasisBot.Manager.Services
{
    /// <summary>
    /// Manager-side parsing for Items filters and lists. The same rules are
    /// enforced by ItemsBridgeContract inside the bot process.
    /// </summary>
    public static class ItemsInputValidator
    {
        public static string[] ParseCodeNameList(string text)
        {
            var values = (text ?? string.Empty)
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(value => value.Trim())
                .Where(value => value.Length > 0)
                .ToArray();
            var error = ItemsBridgeContract.ValidateList("sell", values);
            if (error != null)
                throw new ArgumentException(error);
            return values;
        }

        public static string[] ParsePickupList(string text)
        {
            var values = (text ?? string.Empty)
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(value => value.Trim())
                .Where(value => value.Length > 0)
                .ToArray();
            var error = ItemsBridgeContract.ValidateList("pickup", values);
            if (error != null)
                throw new ArgumentException(error);
            return values;
        }

        public static string FormatPickupList(IEnumerable<(string codeName, bool pickOnlyChar)> entries)
        {
            return string.Join(Environment.NewLine, (entries ?? Array.Empty<(string, bool)>())
                .Select(entry => entry.codeName + "|" + (entry.pickOnlyChar ? "True" : "False")));
        }

        public static int ParseAmount(string text)
        {
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var amount) || amount < 1 || amount > 1_000_000)
                throw new ArgumentException("Shopping amounts must be whole numbers between 1 and 1,000,000.");
            return amount;
        }

    }
}
