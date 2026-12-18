using System.Globalization;

namespace OasisBot.Manager.Services
{
    public static class GeneralInputValidator
    {
        public static bool TryParseWholeNumber(string text, out decimal value)
        {
            return decimal.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) &&
                   decimal.Truncate(value) == value;
        }

        public static string ValidateNumber(string name, decimal value)
        {
            return name switch
            {
                "loginDelay" when value < 1 || value > 60 => "Login delay must be between 1 and 60 seconds.",
                "waitAfterDc" when value < 1 || value > 10 => "Reconnect delay must be between 1 and 10 minutes.",
                "queueLeft" when value < 0 || value > 9999 => "Queue threshold must be between 0 and 9999.",
                "loginDelay" or "waitAfterDc" or "queueLeft" => null,
                _ => "Unknown numeric setting."
            };
        }
    }
}
