using System;

namespace RSBot.Core.Bridge
{
    // Registered by the General view once it has a UI handle. Callbacks run on the
    // original WinForms UI thread so existing controls, validation and persistence
    // remain the source of truth.
    public static class GeneralBridge
    {
        public static Func<string, bool, string> SetOption;
        public static Func<string, decimal, string> SetNumber;
        public static Func<GeneralBridgeState> GetState;
        public static Func<string, string> SetPath;
        public static Func<int, string> SetClientType;
        public static Func<string, string> RunAction;
        public static Func<string> TogglePending;
        public static string LastActionError;
    }
}
