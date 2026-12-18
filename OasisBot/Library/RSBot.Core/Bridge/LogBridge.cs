namespace RSBot.Core.Bridge
{
    public static class LogBridge
    {
        public static System.Func<LogSettings> GetState { get; set; }
        public static System.Func<string, bool, string, string> SetOption { get; set; }
        public static System.Func<string, string, string> RunAction { get; set; }
        public static System.Action RefreshView { get; set; }
        public static string LastActionError { get; set; }
        public static string LastActionMessage { get; set; }
    }
}
