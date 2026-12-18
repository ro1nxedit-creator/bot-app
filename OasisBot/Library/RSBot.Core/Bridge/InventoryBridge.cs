using System;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Callbacks registered by RSBot.Inventory. PlayerConfig.Profile.Inventory
    /// remains the source of truth for the selected character and profile.
    /// </summary>
    public static class InventoryBridge
    {
        public static Func<int, InventorySettings> GetState;
        public static Func<string, bool, string> SetOption;
        public static Func<string, string[], string> SetList;
        public static Func<string, int, int, int, string, string> RunAction;
        public static Action<int> RefreshView;
        public static string LastActionError;
        public static string LastActionMessage;
    }
}
