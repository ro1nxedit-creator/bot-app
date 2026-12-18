using System;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Shared allowlists for the Manager Statistics bridge. This file is linked
    /// into both RSBot.Core and OasisBot.Manager so validation cannot drift.
    /// </summary>
    public static class StatisticsBridgeContract
    {
        public static readonly string[] OptionNames =
        {
            "SPPerHour", "ItemsPerHour", "KillsPerHour", "GoldPerHour", "EXPPerHour",
            "SPGained", "ItemsPicked", "LevelUps", "Kills", "GoldGained", "EXPGained",
            "Deaths", "BottingTime"
        };

        public static readonly string[] ActionNames = { "refresh", "resetAll", "resetStatistic" };

        public static bool IsOption(string name)
        {
            return Array.Exists(OptionNames, option => string.Equals(option, name, StringComparison.Ordinal));
        }

        public static bool IsAction(string name)
        {
            return Array.Exists(ActionNames, action => string.Equals(action, name, StringComparison.Ordinal));
        }

        // Shared UI views must not advance rolling calculators twice per second.
        public static bool SameSampleWindow(long current, long previous, long frequency) =>
            frequency > 0 && current >= 0 && previous >= 0 && current >= previous && current / frequency == previous / frequency;

        public static bool IsValidStatisticName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 64)
                return false;

            foreach (var character in name)
                if (!(char.IsLetterOrDigit(character) || character == '_'))
                    return false;

            return true;
        }
    }
}
