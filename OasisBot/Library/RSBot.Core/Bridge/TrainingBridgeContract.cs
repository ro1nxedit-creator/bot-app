using RSBot.Core.Objects;

namespace RSBot.Core.Bridge
{
    public class TrainingAvoidanceDefinition
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public MonsterRarity Rarity { get; set; }
    }

    /// <summary>
    /// Shared names used by the Manager, bridge and original Training view.
    /// The Unique entry intentionally preserves the original combined flags.
    /// </summary>
    public static class TrainingBridgeContract
    {
        public const string BehaviorNone = "none";
        public const string BehaviorAvoid = "avoid";
        public const string BehaviorPrefer = "prefer";
        public const string BehaviorBerserk = "berserk";

        public static readonly TrainingAvoidanceDefinition[] Avoidance =
        {
            new() { Key = "general", Label = "General", Rarity = MonsterRarity.General },
            new() { Key = "champion", Label = "Champion", Rarity = MonsterRarity.Champion },
            new() { Key = "giant", Label = "Giant", Rarity = MonsterRarity.Giant },
            new() { Key = "generalParty", Label = "General (party)", Rarity = MonsterRarity.GeneralParty },
            new() { Key = "championParty", Label = "Champion (party)", Rarity = MonsterRarity.ChampionParty },
            new() { Key = "giantParty", Label = "Giant (party)", Rarity = MonsterRarity.GiantParty },
            new() { Key = "unique", Label = "Unique / Unique II", Rarity = MonsterRarity.Unique | MonsterRarity.Unique2 },
            new() { Key = "strong", Label = "Strong", Rarity = MonsterRarity.EliteStrong },
            new() { Key = "elite", Label = "Elite", Rarity = MonsterRarity.Elite },
            new() { Key = "event", Label = "Event", Rarity = MonsterRarity.Event }
        };

        // MonsterRarity is an enum of IDs, not a flags enum. In particular,
        // General is zero; bitmask comparisons would match and remove other rows.
        public static bool MatchesStoredRarity(MonsterRarity stored, MonsterRarity row) => stored == row;

        // The original UI stores the combined Unique / Unique II row as value 11.
        // Handle that one historical encoding explicitly; all other values are IDs.
        public static bool MatchesMonster(MonsterRarity stored, MonsterRarity monster) =>
            stored == monster || (stored == (MonsterRarity.Unique | MonsterRarity.Unique2) &&
                (monster == MonsterRarity.Unique || monster == MonsterRarity.Unique2));

        public static bool TryGetAvoidance(string key, out TrainingAvoidanceDefinition definition)
        {
            foreach (var item in Avoidance)
            {
                if (string.Equals(item.Key, key, System.StringComparison.OrdinalIgnoreCase))
                {
                    definition = item;
                    return true;
                }
            }

            definition = null;
            return false;
        }

        public static bool IsValidBehavior(string behavior)
        {
            return string.Equals(behavior, BehaviorNone, System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(behavior, BehaviorAvoid, System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(behavior, BehaviorPrefer, System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(behavior, BehaviorBerserk, System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
