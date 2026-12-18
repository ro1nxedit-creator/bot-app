using System;
using System.Collections.Generic;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Callbacks registered by RSBot.Skills. The original per-character
    /// PlayerConfig.Profile.Skills object remains the source of truth.
    /// </summary>
    public static class SkillsBridge
    {
        public static Func<SkillsSettings> GetState;
        public static Func<string, bool, string> SetOption;
        public static Func<string, decimal, string> SetNumber;
        public static Func<string, uint, string> SetSkill;
        public static Func<string, int, uint[], string> SetList;
        public static Func<string, uint, uint, string> RunAction;
        public static Func<string[], Dictionary<string, string>> GetIcons;
        public static Action RefreshView;
        public static string LastActionError;
        public static string LastActionMessage;
    }
}
