#nullable enable
using System;
using System.Linq;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Shared Party contract. All settings map to the original per-character
    /// PlayerConfig.Profile.Party object; the Manager never owns a second copy.
    /// </summary>
    public static class PartyBridgeContract
    {
        public static readonly string[] OptionNames =
        {
            "allowInvitations", "acceptAll", "acceptFromListOnly",
            "acceptIfBotStopped", "acceptOnlyAtTrainingPlace", "inviteAll",
            "inviteFromListOnly", "expAutoShare", "itemAutoShare",
            "autoJoinByName", "autoJoinByTitle", "alwaysFollowPartyMaster",
            "leaveIfMasterNotPresent", "listenCommandsFromMaster",
            "listenCommandsOnlyFromList", "autoReform", "autoAccept",
            "hideLowerSkills"
        };

        public static readonly string[] ListNames = { "autoPartyList", "commandAllowedPlayers", "buffGroups" };
        public static readonly string[] TextNames =
        {
            "masterCharacterName", "autoJoinTargetName", "autoJoinTargetTitle",
            "matchingTitle", "selectedBuffGroup"
        };

        public static readonly PartyNumberRule[] NumberRules =
        {
            new("levelFrom", 1, 140),
            new("levelTo", 1, 140),
            new("purpose", 0, 3)
        };

        public static bool IsOption(string name) => OptionNames.Contains(name, StringComparer.Ordinal);
        public static bool IsList(string name) => ListNames.Contains(name, StringComparer.Ordinal);
        public static bool IsText(string name) => TextNames.Contains(name, StringComparer.Ordinal);

        public static bool TryGetNumberRule(string name, out PartyNumberRule? rule)
        {
            rule = NumberRules.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.Ordinal));
            return rule != null;
        }

        public static string? ValidateNumber(string name, decimal value)
        {
            if (!TryGetNumberRule(name, out var rule) || rule is null)
                return "Unknown Party number: " + name;
            if (decimal.Truncate(value) != value)
                return "Enter a whole number.";
            if (value < rule.Minimum || value > rule.Maximum)
                return rule.Name + " must be between " + rule.Minimum + " and " + rule.Maximum + ".";
            return null;
        }

        public static string? ValidateLevels(int from, int to)
        {
            if (from < 1 || from > 140 || to < 1 || to > 140)
                return "Party levels must be between 1 and 140.";
            return from > to ? "Minimum level cannot be greater than maximum level." : null;
        }

        public static string? ValidateText(string name, string? value)
        {
            if (!IsText(name))
                return "Unknown Party text setting: " + name;
            value ??= string.Empty;
            int maximum = name == "matchingTitle" ? 128 : name == "selectedBuffGroup" ? 32 : 64;
            if (value.Length > maximum)
                return name + " cannot exceed " + maximum + " characters.";
            if (value.Any(char.IsControl))
                return name + " cannot contain control characters.";
            if (name == "selectedBuffGroup" && (value.IndexOfAny(new[] { ':', ';' }) >= 0 || string.IsNullOrWhiteSpace(value)))
                return "Buffing group names cannot be empty or contain ':' or ';'.";
            return null;
        }

        public static string? ValidateName(string name, bool buffingMember = false)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 64 || name.Any(char.IsControl))
                return "Enter a character name of 1–64 characters without control characters.";
            if (buffingMember && name.IndexOfAny(new[] { ':', ';' }) >= 0)
                return "Buffing member names cannot contain ':' or ';'.";
            return null;
        }

        public static string? ValidateList(string name, string[]? values)
        {
            if (!IsList(name))
                return "Unknown Party list: " + name;
            if (values == null)
                return "Party list cannot be null.";
            if (values.Length > 256)
                return "Party lists cannot contain more than 256 entries.";
            var seen = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var value in values)
            {
                var error = ValidateName(value, name == "buffGroups");
                if (error != null)
                    return error;
                if (name == "buffGroups" && value.Length > 32)
                    return "Buffing group names cannot exceed 32 characters.";
                if (!seen.Add(value))
                    return "Party lists cannot contain duplicate names.";
            }
            if (name == "buffGroups" && !values.Contains("Default", StringComparer.Ordinal))
                return "The Default buffing group is required.";
            return null;
        }
    }

    public sealed class PartyNumberRule
    {
        public PartyNumberRule(string name, int minimum, int maximum)
        {
            Name = name;
            Minimum = minimum;
            Maximum = maximum;
        }

        public string Name { get; }
        public int Minimum { get; }
        public int Maximum { get; }
    }
}
