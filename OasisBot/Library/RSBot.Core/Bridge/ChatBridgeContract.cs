using System;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Shared channel, action and input rules for the Manager Chat bridge.
    /// This file is linked into the bot and Manager so validation cannot drift.
    /// </summary>
    public static class ChatBridgeContract
    {
        // Keep packet payloads bounded even for multi-byte encodings.
        public const int MaxMessageLength = 4000;
        public const int MaxStoredMessageLength = 512;
        public const int MaxReceiverLength = 64;
        public const int MaxMessagesPerChannel = 500;
        public const int SnapshotMessageCount = 200;

        public static readonly string[] ChannelNames =
        {
            "all", "private", "party", "guild", "union", "academy", "global", "stall", "unique"
        };

        public static readonly string[] SendableChannelNames =
        {
            "all", "private", "party", "guild", "union", "academy", "global"
        };

        public static readonly string[] ActionNames = { "refresh", "clear", "clearAll" };

        public static bool IsChannel(string channel)
        {
            return Array.Exists(ChannelNames, value => string.Equals(value, channel, StringComparison.OrdinalIgnoreCase));
        }

        public static bool CanSend(string channel)
        {
            return Array.Exists(SendableChannelNames, value => string.Equals(value, channel, StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsAction(string action)
        {
            return Array.Exists(ActionNames, value => string.Equals(value, action, StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsValidMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message) || message.Length > MaxMessageLength)
                return false;

            foreach (var character in message)
                if (char.IsControl(character))
                    return false;

            return true;
        }

        public static bool IsValidReceiver(string receiver, bool required)
        {
            if (string.IsNullOrWhiteSpace(receiver))
                return !required;
            if (receiver.Length > MaxReceiverLength)
                return false;

            foreach (var character in receiver)
                if (char.IsControl(character) || char.IsWhiteSpace(character))
                    return false;

            return true;
        }

        public static string LimitHistoryText(string value, int limit)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.Length <= limit) return value;
            return value.Substring(0, Math.Max(0, limit - 1)) + "…";
        }

        public static int GetChatTypeValue(string channel)
        {
            return channel?.ToLowerInvariant() switch
            {
                "all" => 1,
                "private" => 2,
                "party" => 4,
                "guild" => 5,
                "global" => 6,
                "union" => 11,
                "academy" => 16,
                _ => 0
            };
        }
    }
}
