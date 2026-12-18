using System;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Callbacks registered by RSBot.Items. Shopping and Pickup settings remain
    /// owned by the connected character's original PlayerConfig profile.
    /// </summary>
    public static class ItemsBridge
    {
        public static Func<ItemsSettings> GetState;
        public static Func<string, bool, string> SetOption;
        public static Func<string, string[], string> SetList;
        public static Func<ItemShoppingEntryInfo[], string> SetShopping;
        public static Func<int, string, bool, string> LoadProducts;
        public static Func<ItemsFilter, string> Search;
        public static Func<string, string, bool, string> RunAction;
        public static Action RefreshView;
        public static string LastActionError;
        public static string LastActionMessage;
    }
}
