using System;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Callback surface implemented by RSBot.Statistics. Core intentionally does
    /// not depend on the plugin's internal calculator types.
    /// </summary>
    public static class StatisticsBridge
    {
        public static Func<StatisticsSettings> GetState { get; set; }
        public static Func<string, bool, string> SetOption { get; set; }
        public static Func<string, string, string> RunAction { get; set; }
        public static Action RefreshView { get; set; }
        public static string LastActionError { get; set; }
        public static string LastActionMessage { get; set; }
    }
}
