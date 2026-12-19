using System;
using System.Globalization;
using System.IO;

namespace OasisBot.Manager.Services
{
    public static class TrainingInputValidator
    {
        public static bool IsNewAvoidanceSelection(string current, string selected)
        {
            return !string.IsNullOrEmpty(current) && !string.IsNullOrEmpty(selected)
                && !string.Equals(current, selected, StringComparison.OrdinalIgnoreCase);
        }

        public static bool TryParseCoordinate(string text, out float value)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                && float.IsFinite(value);
        }

        public static bool TryParseWholeNumber(string text, out int value)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        public static string ValidateNumber(string name, int value)
        {
            return name switch
            {
                "radius" when value < 5 || value > 100 => "Radius must be between 5 and 100.",
                "minBerserkMonsterAmount" when value < 2 || value > 10 => "Berserk monster amount must be between 2 and 10.",
                "radius" or "minBerserkMonsterAmount" => null,
                _ => "Unknown Training number."
            };
        }

        public static string ValidateArea(float x, float y, int region, int radius)
        {
            if (!float.IsFinite(x) || !float.IsFinite(y))
                return "X and Y must be finite numbers.";
            if (region < 0 || region > ushort.MaxValue)
                return "Region must be between 0 and 65535.";
            return ValidateNumber("radius", radius);
        }

        public static string ValidatePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return "Choose a walkback script.";
            if (!string.Equals(Path.GetExtension(path.Trim()), ".rbs", StringComparison.OrdinalIgnoreCase))
                return "Choose a walkback script with the .rbs extension.";
            if (!File.Exists(path.Trim()))
                return "Walkback script not found. Choose an existing .rbs file.";
            return null;
        }

        public static string ValidateAreaName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "Enter a name for the new training area.";
            if (name.Trim().Length > 100)
                return "Training area name must be 100 characters or fewer.";
            return null;
        }
    }
}
