using System;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Callbacks registered by RSBot.Map. The original WinForms view remains
    /// responsible for rendering, movement and NavMesh behavior.
    /// </summary>
    public sealed class MapFrame
    {
        public string Image { get; set; }
        public string Token { get; set; }
    }

    public static class MapBridge
    {
        public static Func<MapSettings> GetState;
        public static Func<string, bool, string> SetOption;
        public static Func<int, string> SetViewType;
        public static Func<string, float, float, string, string> RunAction;
        public static Func<MapFrame> GetImage;
        public static Action RefreshView;
        public static string LastActionError;
        public static string LastActionMessage;
    }
}
