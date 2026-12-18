using System;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Shared Log page contract. Filters are runtime-only; only EnableLog belongs to
    /// the global bot configuration in the original implementation.
    /// </summary>
    public static class LogBridgeContract
    {
        public static readonly string[] OptionNames = { "enabled", "normal", "debug", "warning", "error" };
        public static readonly string[] Actions = { "refresh", "clear" };
        public static readonly string[] LevelNames = { "normal", "debug", "warning", "error" };
        public const int MaxRetainedEntries = 1000;
        public const int SnapshotEntryCount = 300;
        public const int MaxMessageLength = 2048;

        public static bool IsOption(string name) => Array.Exists(OptionNames, value => string.Equals(value, name, StringComparison.OrdinalIgnoreCase));
        public static bool IsAction(string action) => Array.Exists(Actions, value => string.Equals(value, action, StringComparison.OrdinalIgnoreCase));
        public static bool ShouldClearHistory(string action) => string.Equals(action, "clear", StringComparison.OrdinalIgnoreCase);
        public static bool IsLevel(string level) => Array.Exists(LevelNames, value => string.Equals(value, level, StringComparison.OrdinalIgnoreCase));

        public static string NormalizeLevel(string level)
        {
            if (string.Equals(level, "Fatal", StringComparison.OrdinalIgnoreCase)) return "error";
            if (string.Equals(level, "Notify", StringComparison.OrdinalIgnoreCase) || string.Equals(level, "normal", StringComparison.OrdinalIgnoreCase)) return "normal";
            if (string.Equals(level, "Warning", StringComparison.OrdinalIgnoreCase) || string.Equals(level, "warning", StringComparison.OrdinalIgnoreCase)) return "warning";
            if (string.Equals(level, "Error", StringComparison.OrdinalIgnoreCase) || string.Equals(level, "error", StringComparison.OrdinalIgnoreCase)) return "error";
            if (string.Equals(level, "Debug", StringComparison.OrdinalIgnoreCase) || string.Equals(level, "debug", StringComparison.OrdinalIgnoreCase)) return "debug";
            return "normal";
        }

        public static bool IsValidMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message) || message.Length > MaxMessageLength) return false;
            foreach (var character in message)
                if (char.IsControl(character) && character != '\t' && character != '\r' && character != '\n') return false;
            return true;
        }
    }
}
