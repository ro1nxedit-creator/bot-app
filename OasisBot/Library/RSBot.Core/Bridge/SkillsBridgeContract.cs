namespace RSBot.Core.Bridge
{
    public class SkillRarityDefinition
    {
        public int Index { get; set; }
        public string Key { get; set; }
        public string Label { get; set; }
    }

    /// <summary>
    /// The exact ten attack lists exposed by the original Skills page.
    /// Index 7 is displayed as "Strong" and maps to EliteStrong in SkillsManager.
    /// </summary>
    public static class SkillsBridgeContract
    {
        public static readonly SkillRarityDefinition[] AttackRarities =
        {
            new() { Index = 0, Key = "general", Label = "General (Default)" },
            new() { Index = 1, Key = "champion", Label = "Champion" },
            new() { Index = 2, Key = "giant", Label = "Giant" },
            new() { Index = 3, Key = "generalParty", Label = "General (Party)" },
            new() { Index = 4, Key = "championParty", Label = "Champion (Party)" },
            new() { Index = 5, Key = "giantParty", Label = "Giant (Party)" },
            new() { Index = 6, Key = "elite", Label = "Elite" },
            new() { Index = 7, Key = "strong", Label = "Strong" },
            new() { Index = 8, Key = "unique", Label = "Unique" },
            new() { Index = 9, Key = "event", Label = "Event" }
        };

        public static bool TryGetAttackRarity(int index, out SkillRarityDefinition definition)
        {
            foreach (var item in AttackRarities)
            {
                if (item.Index == index)
                {
                    definition = item;
                    return true;
                }
            }

            definition = null;
            return false;
        }
    }
}
