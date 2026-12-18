#nullable enable
using System.Globalization;
using RSBot.Core.Bridge;

namespace OasisBot.Manager.Services
{
    public static class ProtectionInputValidator
    {
        public static bool TryParseWholeNumber(string text, out decimal value)
        {
            return decimal.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        public static string? ValidateNumber(string name, decimal value)
        {
            return ProtectionBridgeContract.ValidateNumber(name, value);
        }

        public static string? ValidateStatSplit(decimal pointsToStr, decimal pointsToInt)
        {
            var strError = ValidateNumber("pointsToStr", pointsToStr);
            if (strError != null)
                return strError;
            var intError = ValidateNumber("pointsToInt", pointsToInt);
            if (intError != null)
                return intError;
            return pointsToStr + pointsToInt > 3
                ? "STR + INT points cannot exceed 3."
                : null;
        }
    }
}
