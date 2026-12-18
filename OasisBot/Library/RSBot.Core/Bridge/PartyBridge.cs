using System;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Callbacks registered by RSBot.Party. PlayerConfig.Profile.Party remains
    /// the source of truth for the selected character and profile.
    /// </summary>
    public static class PartyBridge
    {
        public static Func<PartySettings> GetState;
        public static Func<string, bool, string> SetOption;
        public static Func<string, decimal, string> SetNumber;
        public static Func<string, string, string> SetText;
        public static Func<string, string[], string> SetList;
        public static Func<string, string, uint[], string> SetBuffMember;
        public static Func<string, uint, string> RunAction;
        public static Action RefreshView;
        public static string LastActionError;
        public static string LastActionMessage;
    }
}
