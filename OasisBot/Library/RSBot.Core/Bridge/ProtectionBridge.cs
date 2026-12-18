using System;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Callbacks registered by RSBot.Protection. PlayerConfig.Profile.Protection
    /// remains the single source of truth for the selected character.
    /// </summary>
    public static class ProtectionBridge
    {
        public static Func<ProtectionSettings> GetState;
        public static Func<string, bool, string> SetOption;
        public static Func<string, decimal, string> SetNumber;
        public static Func<string, uint, string> SetSkill;
        public static Func<string, string> RunAction;
        public static Action RefreshView;
        public static string LastActionError;
        public static string LastActionMessage;
    }
}
