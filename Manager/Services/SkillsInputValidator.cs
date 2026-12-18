using System;
using System.Globalization;
using System.Linq;

namespace OasisBot.Manager.Services
{
    public static class SkillsInputValidator
    {
        public static bool TryParseWholeNumber(string text, out int value)
        {
            return int.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        public static string ValidateNumber(string name, int value)
        {
            return name switch
            {
                "resDelaySeconds" when value < 1 || value > 300 => "Resurrection delay must be between 1 and 300 seconds.",
                "resRadius" when value < 1 || value > 100 => "Resurrection radius must be between 1 and 100.",
                "masteryGap" when value < 0 || value > 9 => "Mastery gap must be between 0 and 9.",
                "resDelaySeconds" or "resRadius" or "masteryGap" => null,
                _ => "Unknown Skills number."
            };
        }

        public static string ValidateSkillList(uint[] skillIds)
        {
            if (skillIds == null || skillIds.Length > 100)
                return "A skill list can contain at most 100 skills.";
            if (skillIds.Any(id => id == 0))
                return "Skill list contains an invalid skill.";
            if (skillIds.Distinct().Count() != skillIds.Length)
                return "Skill list contains duplicate skills.";
            return null;
        }
    }
}
