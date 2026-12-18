using System;

namespace RSBot.Core.Bridge
{
    // Registered by the General view once it has a UI handle. The callback runs
    // the original checkbox handler on its own UI thread, including saving.
    public static class GeneralBridge
    {
        public static Func<string, bool, string> SetOption;
        public static Func<string, decimal, string> SetNumber;
    }
}
