namespace OasisBot.Manager.Models
{
    /// <summary>
    /// حالة البوت اللي بترجع من البريدج
    /// لازم تطابق BridgeStatus في OasisBot
    /// </summary>
    public class BotStatus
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

    public class TrainingAreaInfo
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public string RegionName { get; set; }
        public int Region { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public int Radius { get; set; }
        public bool IsActive { get; set; }
        public string CoordinateText => $"X {X.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} • Y {Y.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} • R {Radius}";
    }

    public class TrainingAvoidanceInfo
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public string Behavior { get; set; }
    }

    public class TrainingSettings
    {
        public bool profileLoaded { get; set; }
        public bool playerReady { get; set; }
        public bool trainingSelected { get; set; }
        public bool botRunning { get; set; }
        public bool hasActiveArea { get; set; }
        public int activeAreaIndex { get; set; }
        public TrainingAreaInfo[] areas { get; set; }
        public TrainingAvoidanceInfo[] avoidance { get; set; }
        public float x { get; set; }
        public float y { get; set; }
        public float z { get; set; }
        public int region { get; set; }
        public int radius { get; set; }
        public bool walkAround { get; set; }
        public bool returnToCenter { get; set; }
        public bool castBuffs { get; set; }
        public bool useMount { get; set; }
        public bool useSpeedDrug { get; set; }
        public bool useReverseScroll { get; set; }
        public string walkbackFile { get; set; }
        public bool walkbackFileExists { get; set; }
        public bool berserkWhenFull { get; set; }
        public bool berserkOnMonsterRarity { get; set; }
        public bool berserkOnMonsterAmount { get; set; }
        public int minBerserkMonsterAmount { get; set; }
        public bool berserkAvoidance { get; set; }
        public bool attackWeakerFirst { get; set; }
        public bool dontFollowMobs { get; set; }
        public bool ignoreDimensionPillar { get; set; }
        public string lastActionError { get; set; }
        public string lastActionMessage { get; set; }
    }

    public class BridgeResponse
    {
        public GeneralSettings general { get; set; }
        public TrainingSettings training { get; set; }
        public bool ok { get; set; }
        public string error { get; set; }
        public BotStatus status { get; set; }
        public string[] botbases { get; set; }
        public string[] logs { get; set; }
        public string[] clientTypes { get; set; }
    }

    public class BridgeRequest
    {
        public string cmd { get; set; }
        public string name { get; set; }
        public string message { get; set; }
        public string profile { get; set; }
        public int expectedPid { get; set; }
        public bool? value { get; set; }
        public decimal? number { get; set; }
        public float? x { get; set; }
        public float? y { get; set; }
        public int? region { get; set; }
        public int? radius { get; set; }
        public int? areaIndex { get; set; }
    }

    /// <summary>
    /// معلومات أكاونت واحد في الـ Manager
    /// </summary>
    public class AccountInfo
    {
        public string ProfileName { get; set; }
        public string BotExePath { get; set; }
        public string BotWorkingDir { get; set; }
        public int BridgePort { get; set; }
        public System.Diagnostics.Process Process { get; set; }
        public bool IsRunning => Process != null && !Process.HasExited;
        public BotStatus Status { get; set; }
        public string DisplayName => string.IsNullOrEmpty(Status?.character)
            ? ProfileName
            : $"{ProfileName} - {Status.character}";
    }
}
