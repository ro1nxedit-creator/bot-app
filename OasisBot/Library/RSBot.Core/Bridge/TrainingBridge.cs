using System;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// Callbacks registered by RSBot.Training when the botbase is loaded.
    /// Mutations run on the bridge thread and synchronize with the training lock;
    /// the original config remains the source of truth.
    /// </summary>
    public static class TrainingBridge
    {
        public static Func<TrainingSettings> GetState;
        public static Func<string, bool, string> SetOption;
        public static Func<string, decimal, string> SetNumber;
        public static Func<string, string> SetPath;
        public static Func<float, float, int, int, string> SetArea;
        public static Func<string, string> SetMode;
        public static Func<string, string, string> SetAvoidance;
        public static Func<string, int?, string, int?, string> RunAction;
        public static Action RefreshView;
        public static string LastActionError;
        public static string LastActionMessage;
    }
}
