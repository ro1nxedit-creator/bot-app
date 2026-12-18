using System;
using System.Globalization;
using System.Linq;
using RSBot.Core.Bridge;

namespace OasisBot.Manager.Services
{
    public static class PartyInputValidator
    {
        public static bool TryParseWholeNumber(string text, out int value)
        {
            return int.TryParse(text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        public static string ValidateNumber(string name, int value)
        {
            var error = PartyBridgeContract.ValidateNumber(name, value);
            return error;
        }

        public static string ValidateLevels(int from, int to)
        {
            return PartyBridgeContract.ValidateLevels(from, to);
        }

        public static string[] ParseNames(string text)
        {
            return (text ?? string.Empty)
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(name => name.Trim())
                .Where(name => name.Length > 0)
                .ToArray();
        }

        public static string ValidateList(string name, string[] values)
        {
            return PartyBridgeContract.ValidateList(name, values);
        }

        public static string ValidateText(string name, string value)
        {
            return PartyBridgeContract.ValidateText(name, value);
        }

        public static string ValidateMemberName(string name, bool buffingMember = false)
        {
            return PartyBridgeContract.ValidateName(name, buffingMember);
        }
    }
}
