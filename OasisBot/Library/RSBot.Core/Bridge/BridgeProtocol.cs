// Bridge Protocol - JSON over TCP
// Manager <-> OasisBot Bridge
// كل رسالة JSON سطر واحد منتهي بـ \n

namespace RSBot.Core.Bridge
{
    public static class BridgeProtocol
    {
        public const int CurrentVersion = 2;
    }

    /// <summary>
    /// أوامر الـ Manager للبوت
    /// </summary>
    public static class BridgeCommands
    {
        public const string Ping = "ping";
        public const string GetStatus = "getStatus";
        public const string StartBot = "startBot";
        public const string StopBot = "stopBot";
        public const string SetBotbase = "setBotbase";
        public const string GetBotbases = "getBotbases";
        public const string GetLogs = "getLogs";
        public const string SendChat = "sendChat";
        public const string GetCharacter = "getCharacter";
        public const string GetGeneral = "getGeneral";
        public const string SetGeneral = "setGeneral";
        public const string SetGeneralNumber = "setGeneralNumber";
        public const string SetGeneralPath = "setGeneralPath";
        public const string SetClientType = "setClientType";
        public const string GeneralAction = "generalAction";
        public const string TogglePending = "togglePending";
        public const string Shutdown = "shutdown";
    }

    /// <summary>
    /// رسالة واردة من الـ Manager
    /// مثال: {"cmd":"startBot"}
    /// مثال: {"cmd":"setBotbase","name":"Training"}
    /// </summary>
    public class BridgeRequest
    {
        public string cmd { get; set; }
        public string name { get; set; }
        public string message { get; set; }
        public string profile { get; set; }
        public int expectedPid { get; set; }
        public bool? value { get; set; }
        public decimal? number { get; set; }
    }

    /// <summary>
    /// حالة البوت اللي بترجع للـ Manager
    /// </summary>
    public class BridgeStatus
    {
        public string profile { get; set; }
        public int pid { get; set; }
        public string character { get; set; }
        public bool online { get; set; }
        public bool botRunning { get; set; }
        public string botbase { get; set; }
        public int hp { get; set; }
        public int hpMax { get; set; }
        public int mp { get; set; }
        public int mpMax { get; set; }
        public int level { get; set; }
        public ulong gold { get; set; }
        public string server { get; set; }
        public bool ready { get; set; }
        public string version { get; set; }
        public int protocolVersion { get; set; }
        public long timestamp { get; set; }
    }

    /// <summary>
    /// رد عام
    /// </summary>
    public class GeneralSettings
    {
        public bool startBot { get; set; }
        public bool useReturnScroll { get; set; }
        public bool hideClient { get; set; }
        public bool autoLogin { get; set; }
        public bool stayConnected { get; set; }
        public bool trayMinimized { get; set; }
        public bool loginDelayEnabled { get; set; }
        public bool waitAfterDcEnabled { get; set; }
        public bool autoSelect { get; set; }
        public bool autoSelectFirst { get; set; }
        public bool autoSelectHigher { get; set; }
        public bool hidePending { get; set; }
        public bool queueLogs { get; set; }
        public bool queueNotification { get; set; }
        public bool staticCaptchaEnabled { get; set; }
        public decimal loginDelay { get; set; }
        public decimal waitAfterDc { get; set; }
        public decimal queueLeft { get; set; }
        public string silkroadPath { get; set; }
        public int clientType { get; set; }
        public bool clientRunning { get; set; }
        public bool clientless { get; set; }
        public bool clientVisible { get; set; }
        public bool pending { get; set; }
        public bool pathValid { get; set; }
        public string version { get; set; }
        public string lastActionError { get; set; }
    }

    public class GeneralBridgeState
    {
        public bool ClientRunning { get; set; }
        public bool Clientless { get; set; }
        public bool ClientVisible { get; set; }
        public bool Pending { get; set; }
    }

    public class BridgeResponse
    {
        public GeneralSettings general { get; set; }
        public bool ok { get; set; }
        public string error { get; set; }
        public BridgeStatus status { get; set; }
        public string[] botbases { get; set; }
        public string[] logs { get; set; }
        public string[] clientTypes { get; set; }
    }
}
