using System;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Callback surface implemented by RSBot.Chat. Core intentionally does not
    /// depend on the plugin's WinForms view or history implementation.
    /// </summary>
    public static class ChatBridge
    {
        public static Func<ChatSettings> GetState { get; set; }
        public static Func<string, string, string, string> Send { get; set; }
        public static Func<string, string, string> RunAction { get; set; }
        public static Action RefreshView { get; set; }
        public static string LastActionError { get; set; }
        public static string LastActionMessage { get; set; }
    }
}
