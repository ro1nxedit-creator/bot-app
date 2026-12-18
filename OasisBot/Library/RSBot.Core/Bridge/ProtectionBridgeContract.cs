#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Shared Protection contract. The names intentionally match the original
    /// ProtectionConfig properties in lower camel case so the custom Manager and
    /// the bot cannot drift into a separate settings model.
    /// </summary>
    public static class ProtectionBridgeContract
    {
        public static readonly string[] OptionNames =
        {
            "useHpPotions", "useMpPotions", "useVigorHp", "useVigorMp",
            "useUniversalPills", "useAbnormalStatePotion", "useSkillHp", "useSkillMp",
            "useBadStatusSkill", "autoIncreaseStr", "autoIncreaseInt", "usePetHp",
            "usePetHgp", "autoSummonAttackPet", "autoReviveAttackPet",
            "returnOnFullPetInventory", "checkDead", "checkDurability",
            "checkInventoryFull", "checkNoArrows", "checkNoHpPotions",
            "checkNoMpPotions", "checkLevelUp", "stopBotOnReturnToTown",
            "increaseWhenBotStopped", "checkShardFatigue"
        };

        public static readonly string[] SkillNames = { "hp", "mp", "badStatus" };

        public static readonly ProtectionNumberRule[] NumberRules =
        {
            new("minHpPotionPercent", 1, 100),
            new("minMpPotionPercent", 1, 100),
            new("minPlayerHpVigorPercent", 1, 100),
            new("minPlayerMpVigorPercent", 1, 100),
            new("minSkillHpPercent", 1, 100),
            new("minSkillMpPercent", 1, 100),
            new("minPetHpPercent", 1, 100),
            new("minPetHgpPercent", 1, 100),
            new("deadTimeoutSeconds", 1, 600),
            new("minHpPotionsLeft", 0, 9999),
            new("minMpPotionsLeft", 0, 9999),
            new("pointsToStr", 0, 3),
            new("pointsToInt", 0, 3),
            new("shardFatigueMinToDc", 0, 300)
        };

        public static bool IsOption(string name)
        {
            return OptionNames.Contains(name, StringComparer.Ordinal);
        }

        public static bool IsSkill(string name)
        {
            return SkillNames.Contains(name, StringComparer.Ordinal);
        }

        public static bool TryGetNumberRule(string name, out ProtectionNumberRule? rule)
        {
            rule = NumberRules.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.Ordinal));
            return rule != null;
        }

        public static string? ValidateNumber(string name, decimal value)
        {
            if (!TryGetNumberRule(name, out var rule) || rule is null)
                return "Unknown Protection number: " + name;
            if (decimal.Truncate(value) != value)
                return "Enter a whole number.";
            if (value < rule.Minimum || value > rule.Maximum)
                return rule.Name + " must be between " + rule.Minimum + " and " + rule.Maximum + ".";
            return null;
        }
    }

    public sealed class ProtectionNumberRule
    {
        public ProtectionNumberRule(string name, int minimum, int maximum)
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
