// Bridge Protocol - JSON over TCP
// Manager <-> OasisBot Bridge
// كل رسالة JSON سطر واحد منتهي بـ \n

using System.Collections.Generic;

namespace RSBot.Core.Bridge
{
    public static class BridgeProtocol
    {
        public const int CurrentVersion = 12;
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
        public const string GetLog = "getLog";
        public const string SetLog = "setLog";
        public const string LogAction = "logAction";
        public const string SendChat = "sendChat";
        public const string GetChat = "getChat";
        public const string ChatAction = "chatAction";
        public const string GetCharacter = "getCharacter";
        public const string GetGeneral = "getGeneral";
        public const string SetGeneral = "setGeneral";
        public const string SetGeneralNumber = "setGeneralNumber";
        public const string SetGeneralPath = "setGeneralPath";
        public const string SetClientType = "setClientType";
        public const string GeneralAction = "generalAction";
        public const string TogglePending = "togglePending";
        public const string GetTraining = "getTraining";
        public const string SetTraining = "setTraining";
        public const string SetTrainingNumber = "setTrainingNumber";
        public const string SetTrainingPath = "setTrainingPath";
        public const string SetTrainingArea = "setTrainingArea";
        public const string SetTrainingMode = "setTrainingMode";
        public const string SetTrainingAvoidance = "setTrainingAvoidance";
        public const string TrainingAction = "trainingAction";
        public const string GetSkills = "getSkills";
        public const string SetSkills = "setSkills";
        public const string SetSkillsNumber = "setSkillsNumber";
        public const string SetSkillsSkill = "setSkillsSkill";
        public const string SetSkillsList = "setSkillsList";
        public const string SkillsAction = "skillsAction";
        public const string GetSkillIcons = "getSkillIcons";
        public const string GetProtection = "getProtection";
        public const string SetProtection = "setProtection";
        public const string SetProtectionNumber = "setProtectionNumber";
        public const string SetProtectionSkill = "setProtectionSkill";
        public const string ProtectionAction = "protectionAction";
        public const string GetParty = "getParty";
        public const string SetParty = "setParty";
        public const string SetPartyNumber = "setPartyNumber";
        public const string SetPartyText = "setPartyText";
        public const string SetPartyList = "setPartyList";
        public const string SetPartyBuff = "setPartyBuff";
        public const string PartyAction = "partyAction";
        public const string GetInventory = "getInventory";
        public const string SetInventory = "setInventory";
        public const string SetInventoryList = "setInventoryList";
        public const string InventoryAction = "inventoryAction";
        public const string GetItems = "getItems";
        public const string SetItems = "setItems";
        public const string SetItemsList = "setItemsList";
        public const string SetItemsShopping = "setItemsShopping";
        public const string GetItemsProducts = "getItemsProducts";
        public const string SearchItems = "searchItems";
        public const string ItemsAction = "itemsAction";
        public const string GetMap = "getMap";
        public const string SetMap = "setMap";
        public const string SetMapView = "setMapView";
        public const string GetMapImage = "getMapImage";
        public const string MapAction = "mapAction";
        public const string GetStatistics = "getStatistics";
        public const string SetStatistics = "setStatistics";
        public const string StatisticsAction = "statisticsAction";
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
        public string receiver { get; set; }
        public string profile { get; set; }
        public int expectedPid { get; set; }
        public bool? value { get; set; }
        public decimal? number { get; set; }
        public float? x { get; set; }
        public float? y { get; set; }
        public int? region { get; set; }
        public int? radius { get; set; }
        public int? areaIndex { get; set; }
        public int? rarityIndex { get; set; }
        public int[] skillIds { get; set; }
        public string[] iconKeys { get; set; }
        public string[] names { get; set; }
        public uint? memberId { get; set; }
        public int? slot { get; set; }
        public int? mapId { get; set; }
        public ItemsFilter itemsFilter { get; set; }
        public ItemShoppingEntryInfo[] itemsShopping { get; set; }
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

    public class SkillInfo
    {
        public uint id { get; set; }
        public string name { get; set; }
        public byte level { get; set; }
        public string group { get; set; }
        public int masteryId { get; set; }
        public bool isLowLevel { get; set; }
        public bool isAttack { get; set; }
        public bool isPassive { get; set; }
        public bool isImbue { get; set; }
        public bool enabled { get; set; }
        public bool canBeCasted { get; set; }
        public int overlap { get; set; }
        public string iconKey { get; set; }
    }

    public class SkillChoice
    {
        public uint id { get; set; }
        public string name { get; set; }
        public byte level { get; set; }
    }

    public class SkillListInfo
    {
        public int rarityIndex { get; set; }
        public string label { get; set; }
        public uint[] skillIds { get; set; }
    }

    public class MasteryChoice
    {
        public uint id { get; set; }
        public string nameCode { get; set; }
        public string name { get; set; }
        public byte level { get; set; }
    }

    public class PartyMemberInfo
    {
        public uint memberId { get; set; }
        public string name { get; set; }
        public bool spawned { get; set; }
        public byte level { get; set; }
        public string guild { get; set; }
        public string masteries { get; set; }
        public string location { get; set; }
        public bool isLeader { get; set; }
    }

    public class PartyMatchingEntryInfo
    {
        public uint id { get; set; }
        public string race { get; set; }
        public string leader { get; set; }
        public string title { get; set; }
        public string purpose { get; set; }
        public int memberCount { get; set; }
        public int maxMember { get; set; }
        public int levelFrom { get; set; }
        public int levelTo { get; set; }
    }

    public class PartyBuffSkillInfo
    {
        public uint id { get; set; }
        public string name { get; set; }
        public byte level { get; set; }
        public string group { get; set; }
        public int masteryId { get; set; }
        public int limit { get; set; }
        public int remaining { get; set; }
    }

    public class PartyBuffMemberInfo
    {
        public string name { get; set; }
        public string group { get; set; }
        public uint[] buffs { get; set; }
    }

    public class ActiveBuffInfo
    {
        public uint id { get; set; }
        public string name { get; set; }
        public byte level { get; set; }
        public string iconKey { get; set; }
    }

    public class SkillsSettings
    {
        public bool profileLoaded { get; set; }
        public bool playerReady { get; set; }
        public bool botRunning { get; set; }
        public SkillInfo[] knownSkills { get; set; }
        public SkillListInfo[] attackLists { get; set; }
        public uint[] buffs { get; set; }
        public SkillChoice[] imbueSkills { get; set; }
        public SkillChoice[] resurrectionSkills { get; set; }
        public SkillChoice[] teleportSkills { get; set; }
        public uint imbueSkillId { get; set; }
        public uint resurrectionSkillId { get; set; }
        public uint teleportSkillId { get; set; }
        public MasteryChoice[] masteries { get; set; }
        public string selectedMastery { get; set; }
        public PartyMemberInfo[] partyMembers { get; set; }
        public ActiveBuffInfo[] activeBuffs { get; set; }
        public bool useSkillsInOrder { get; set; }
        public bool useDefaultAttack { get; set; }
        public bool doNotAttack { get; set; }
        public bool castBuffsBetweenAttacks { get; set; }
        public bool castBuffsDuringWalkBack { get; set; }
        public bool castBuffsInTowns { get; set; }
        public bool useTeleportSkill { get; set; }
        public bool warlockMode { get; set; }
        public bool acceptResurrection { get; set; }
        public bool resurrectPartyMembers { get; set; }
        public int resDelaySeconds { get; set; }
        public int resRadius { get; set; }
        public bool autoLearnMastery { get; set; }
        public bool learnMasteryWhenBotStopped { get; set; }
        public int masteryGap { get; set; }
        public bool showAttacks { get; set; }
        public bool showBuffs { get; set; }
        public bool hideLowerLevelSkills { get; set; }
        public string lastActionError { get; set; }
        public string lastActionMessage { get; set; }
    }

    public class ProtectionSettings
    {
        public bool profileLoaded { get; set; }
        public bool playerReady { get; set; }
        public bool botRunning { get; set; }
        public int playerHp { get; set; }
        public int playerHpMax { get; set; }
        public int playerMp { get; set; }
        public int playerMpMax { get; set; }
        public int statPoints { get; set; }
        public bool growthPetPresent { get; set; }
        public bool fellowPetPresent { get; set; }
        public bool statIncreaseRunning { get; set; }
        public SkillChoice[] protectionSkills { get; set; }
        public uint hpSkillId { get; set; }
        public uint mpSkillId { get; set; }
        public uint badStatusSkillId { get; set; }
        public bool useHpPotions { get; set; }
        public int minHpPotionPercent { get; set; }
        public int minHpPotionsLeft { get; set; }
        public bool useMpPotions { get; set; }
        public int minMpPotionPercent { get; set; }
        public int minMpPotionsLeft { get; set; }
        public bool useVigorHp { get; set; }
        public int minPlayerHpVigorPercent { get; set; }
        public bool useVigorMp { get; set; }
        public int minPlayerMpVigorPercent { get; set; }
        public bool useUniversalPills { get; set; }
        public bool useAbnormalStatePotion { get; set; }
        public bool useSkillHp { get; set; }
        public int minSkillHpPercent { get; set; }
        public bool useSkillMp { get; set; }
        public int minSkillMpPercent { get; set; }
        public bool useBadStatusSkill { get; set; }
        public bool autoIncreaseStr { get; set; }
        public int pointsToStr { get; set; }
        public bool autoIncreaseInt { get; set; }
        public int pointsToInt { get; set; }
        public bool usePetHp { get; set; }
        public int minPetHpPercent { get; set; }
        public bool usePetHgp { get; set; }
        public int minPetHgpPercent { get; set; }
        public bool autoSummonAttackPet { get; set; }
        public bool autoReviveAttackPet { get; set; }
        public bool returnOnFullPetInventory { get; set; }
        public bool checkDead { get; set; }
        public int deadTimeoutSeconds { get; set; }
        public bool checkDurability { get; set; }
        public bool checkInventoryFull { get; set; }
        public bool checkNoArrows { get; set; }
        public bool checkNoHpPotions { get; set; }
        public bool checkNoMpPotions { get; set; }
        public bool checkLevelUp { get; set; }
        public bool stopBotOnReturnToTown { get; set; }
        public bool increaseWhenBotStopped { get; set; }
        public bool checkShardFatigue { get; set; }
        public int shardFatigueMinToDc { get; set; }
        public string lastActionError { get; set; }
        public string lastActionMessage { get; set; }
    }

    public class PartySettings
    {
        public bool profileLoaded { get; set; }
        public bool playerReady { get; set; }
        public bool botRunning { get; set; }
        public bool isInParty { get; set; }
        public bool isLeader { get; set; }
        public bool canInvite { get; set; }
        public bool hasMatchingEntry { get; set; }
        public uint matchingEntryId { get; set; }
        public string leaderName { get; set; }
        public bool currentAllowInvitations { get; set; }
        public bool currentExpAutoShare { get; set; }
        public bool currentItemAutoShare { get; set; }
        public PartyMemberInfo[] members { get; set; }
        public PartyMatchingEntryInfo[] matchingEntries { get; set; }
        public bool matchingBusy { get; set; }
        public bool allowInvitations { get; set; }
        public bool acceptAll { get; set; }
        public bool acceptFromListOnly { get; set; }
        public bool acceptIfBotStopped { get; set; }
        public bool acceptOnlyAtTrainingPlace { get; set; }
        public bool inviteAll { get; set; }
        public bool inviteFromListOnly { get; set; }
        public string[] autoPartyList { get; set; }
        public bool expAutoShare { get; set; }
        public bool itemAutoShare { get; set; }
        public bool autoJoinByName { get; set; }
        public string autoJoinTargetName { get; set; }
        public bool autoJoinByTitle { get; set; }
        public string autoJoinTargetTitle { get; set; }
        public bool alwaysFollowPartyMaster { get; set; }
        public bool leaveIfMasterNotPresent { get; set; }
        public string masterCharacterName { get; set; }
        public bool listenCommandsFromMaster { get; set; }
        public bool listenCommandsOnlyFromList { get; set; }
        public string[] commandAllowedPlayers { get; set; }
        public int purpose { get; set; }
        public string matchingTitle { get; set; }
        public bool autoReform { get; set; }
        public bool autoAccept { get; set; }
        public int levelFrom { get; set; }
        public int levelTo { get; set; }
        public string[] buffGroups { get; set; }
        public string selectedBuffGroup { get; set; }
        public bool hideLowerSkills { get; set; }
        public PartyBuffMemberInfo[] buffMembers { get; set; }
        public PartyBuffSkillInfo[] buffSkills { get; set; }
        public string lastActionError { get; set; }
        public string lastActionMessage { get; set; }
    }

    public class ItemsFilter
    {
        public bool sword { get; set; }
        public bool blade { get; set; }
        public bool spear { get; set; }
        public bool glave { get; set; }
        public bool bow { get; set; }
        public bool oneHSword { get; set; }
        public bool twoHSword { get; set; }
        public bool axe { get; set; }
        public bool wRod { get; set; }
        public bool staff { get; set; }
        public bool xBow { get; set; }
        public bool dagger { get; set; }
        public bool harp { get; set; }
        public bool cRod { get; set; }
        public bool shield { get; set; }
        public bool clothes { get; set; }
        public bool light { get; set; }
        public bool heavy { get; set; }
        public bool head { get; set; }
        public bool shoulder { get; set; }
        public bool chest { get; set; }
        public bool legs { get; set; }
        public bool hand { get; set; }
        public bool boot { get; set; }
        public bool ring { get; set; }
        public bool necklace { get; set; }
        public bool earring { get; set; }
        public bool european { get; set; }
        public bool chinese { get; set; }
        public bool male { get; set; }
        public bool female { get; set; }
        public bool rare { get; set; }
        public bool alchemy { get; set; }
        public bool quest { get; set; }
        public bool ammo { get; set; }
        public bool coin { get; set; }
        public bool other { get; set; }
        public int degreeFrom { get; set; }
        public int degreeTo { get; set; }
        public string search { get; set; }
    }

    public class ItemShoppingEntryInfo
    {
        public int category { get; set; }
        public string packageCodeName { get; set; }
        public string itemCodeName { get; set; }
        public string name { get; set; }
        public int amount { get; set; }
        public string iconKey { get; set; }
    }

    public class ItemPickupEntryInfo
    {
        public string codeName { get; set; }
        public bool pickOnlyChar { get; set; }
    }

    public class ItemProductInfo
    {
        public int category { get; set; }
        public string packageCodeName { get; set; }
        public string itemCodeName { get; set; }
        public string name { get; set; }
        public string tabName { get; set; }
        public int maxStack { get; set; }
        public string iconKey { get; set; }
    }

    public class ItemSearchResultInfo
    {
        public uint itemId { get; set; }
        public string codeName { get; set; }
        public string name { get; set; }
        public int level { get; set; }
        public int degree { get; set; }
        public string gender { get; set; }
        public string rarity { get; set; }
        public string iconKey { get; set; }
        public bool pickup { get; set; }
        public bool pickupOnlyChar { get; set; }
        public bool sell { get; set; }
        public bool store { get; set; }
    }

    public class ItemsSettings
    {
        public bool profileLoaded { get; set; }
        public bool playerReady { get; set; }
        public bool referenceReady { get; set; }
        public bool botRunning { get; set; }
        public bool shoppingEnabled { get; set; }
        public bool repairGear { get; set; }
        public bool sellPetItems { get; set; }
        public bool storePetItems { get; set; }
        public bool pickupGold { get; set; }
        public bool pickupRareItems { get; set; }
        public bool pickupBlueItems { get; set; }
        public bool pickupQuestItems { get; set; }
        public bool pickupAnyEquips { get; set; }
        public bool pickupEverything { get; set; }
        public bool pickupWhileBotting { get; set; }
        public bool pickupWhileAttacking { get; set; }
        public bool pickupInBerzerk { get; set; }
        public bool justPickMyItems { get; set; }
        public bool useAbilityPet { get; set; }
        public ItemShoppingEntryInfo[] shoppingList { get; set; }
        public string[] sellFilter { get; set; }
        public string[] storeFilter { get; set; }
        public ItemPickupEntryInfo[] pickupFilter { get; set; }
        public ItemProductInfo[] products { get; set; }
        public bool productsBusy { get; set; }
        public bool productsTruncated { get; set; }
        public int productCategory { get; set; }
        public string productSearch { get; set; }
        public bool showEquipment { get; set; }
        public ItemSearchResultInfo[] searchResults { get; set; }
        public bool searchBusy { get; set; }
        public bool searchTruncated { get; set; }
        public int searchTotal { get; set; }
        public string lastActionError { get; set; }
        public string lastActionMessage { get; set; }
    }

    public class MapEntityInfo
    {
        public uint uniqueId { get; set; }
        public string name { get; set; }
        public string type { get; set; }
        public int level { get; set; }
        public double x { get; set; }
        public double y { get; set; }
        public double z { get; set; }
        public double distance { get; set; }
        public string rarity { get; set; }
        public bool unique { get; set; }
        public bool selected { get; set; }
    }

    public class MapSettings
    {
        public bool profileLoaded { get; set; }
        public bool playerReady { get; set; }
        public bool botRunning { get; set; }
        public bool collisionDetection { get; set; }
        public bool autoSelectUnique { get; set; }
        public int viewType { get; set; }
        public string regionName { get; set; }
        public string position { get; set; }
        public int sectorX { get; set; }
        public int sectorY { get; set; }
        public bool isDungeon { get; set; }
        public bool debugMode { get; set; }
        public bool navMeshReady { get; set; }
        public int mapWidth { get; set; }
        public int mapHeight { get; set; }
        public int entityCount { get; set; }
        public int uniqueCount { get; set; }
        public bool entitiesTruncated { get; set; }
        public MapEntityInfo[] entities { get; set; }
        public string lastActionError { get; set; }
        public string lastActionMessage { get; set; }
    }

    public class LogEntryInfo
    {
        public long sequence { get; set; }
        public long timestamp { get; set; }
        public string level { get; set; }
        public string message { get; set; }
        public string text { get; set; }
    }

    public class LogSettings
    {
        public bool profileLoaded { get; set; }
        public bool playerReady { get; set; }
        public bool botRunning { get; set; }
        public bool debugMode { get; set; }
        public bool enabled { get; set; }
        public bool normal { get; set; }
        public bool debug { get; set; }
        public bool warning { get; set; }
        public bool error { get; set; }
        public string character { get; set; }
        public string logDirectory { get; set; }
        public int totalCount { get; set; }
        public bool truncated { get; set; }
        public LogEntryInfo[] entries { get; set; }
        public string lastActionError { get; set; }
        public string lastActionMessage { get; set; }
    }

    public class ChatMessageInfo
    {
        public long sequence { get; set; }
        public long timestamp { get; set; }
        public string channel { get; set; }
        public string sender { get; set; }
        public string message { get; set; }
        public string text { get; set; }
    }

    public class ChatChannelInfo
    {
        public string key { get; set; }
        public string name { get; set; }
        public bool canSend { get; set; }
        public int totalCount { get; set; }
        public bool truncated { get; set; }
        public ChatMessageInfo[] messages { get; set; }
    }

    public class ChatSettings
    {
        public bool profileLoaded { get; set; }
        public bool playerReady { get; set; }
        public string character { get; set; }
        public string lastWhisper { get; set; }
        public long timestamp { get; set; }
        public ChatChannelInfo[] channels { get; set; }
        public string lastActionError { get; set; }
        public string lastActionMessage { get; set; }
    }

    public class StatisticInfo
    {
        public string name { get; set; }
        public string label { get; set; }
        public string group { get; set; }
        public string updateType { get; set; }
        public string valueFormat { get; set; }
        public string value { get; set; }
        public bool active { get; set; }
    }

    public class StatisticsSettings
    {
        public bool profileLoaded { get; set; }
        public bool playerReady { get; set; }
        public bool botRunning { get; set; }
        public string character { get; set; }
        public string sessionId { get; set; }
        public long sessionStartedAt { get; set; }
        public long timestamp { get; set; }
        public bool SPPerHour { get; set; }
        public bool ItemsPerHour { get; set; }
        public bool KillsPerHour { get; set; }
        public bool GoldPerHour { get; set; }
        public bool EXPPerHour { get; set; }
        public bool SPGained { get; set; }
        public bool ItemsPicked { get; set; }
        public bool LevelUps { get; set; }
        public bool Kills { get; set; }
        public bool GoldGained { get; set; }
        public bool EXPGained { get; set; }
        public bool Deaths { get; set; }
        public bool BottingTime { get; set; }
        public StatisticInfo[] statistics { get; set; }
        public string lastActionError { get; set; }
        public string lastActionMessage { get; set; }
    }

    public class InventoryContainerInfo
    {
        public int index { get; set; }
        public string name { get; set; }
        public bool available { get; set; }
        public int itemCount { get; set; }
        public int freeSlots { get; set; }
        public int capacity { get; set; }
    }

    public class InventoryItemInfo
    {
        public byte slot { get; set; }
        public uint itemId { get; set; }
        public string codeName { get; set; }
        public string name { get; set; }
        public ushort amount { get; set; }
        public string rarity { get; set; }
        public byte optLevel { get; set; }
        public uint durability { get; set; }
        public int maxStack { get; set; }
        public bool canUse { get; set; }
        public bool canDrop { get; set; }
        public bool isEquip { get; set; }
        public bool isStackable { get; set; }
        public byte type1 { get; set; }
        public byte type2 { get; set; }
        public byte type3 { get; set; }
        public byte type4 { get; set; }
        public string iconKey { get; set; }
        public bool useAtTrainingPlace { get; set; }
        public bool autoUseAccordingToPurpose { get; set; }
        public bool isReverseScroll { get; set; }
        public bool itemSkillInUse { get; set; }
    }

    public class InventoryTeleportInfo
    {
        public int id { get; set; }
        public string name { get; set; }
    }

    public class InventorySettings
    {
        public bool profileLoaded { get; set; }
        public bool playerReady { get; set; }
        public bool botRunning { get; set; }
        public int containerIndex { get; set; }
        public bool sorting { get; set; }
        public ulong gold { get; set; }
        public bool autoSort { get; set; }
        public InventoryContainerInfo[] containers { get; set; }
        public InventoryItemInfo[] items { get; set; }
        public string[] itemsAtTrainplace { get; set; }
        public string[] autoUseAccordingToPurpose { get; set; }
        public InventoryTeleportInfo[] optionalTeleports { get; set; }
        public string lastActionError { get; set; }
        public string lastActionMessage { get; set; }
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
        public TrainingSettings training { get; set; }
        public SkillsSettings skills { get; set; }
        public ProtectionSettings protection { get; set; }
        public PartySettings party { get; set; }
        public InventorySettings inventory { get; set; }
        public ItemsSettings items { get; set; }
        public MapSettings map { get; set; }
        public string mapImage { get; set; }
        public string mapFrameToken { get; set; }
        public StatisticsSettings statistics { get; set; }
        public ChatSettings chat { get; set; }
        public Dictionary<string, string> skillIcons { get; set; }
        public bool ok { get; set; }
        public string error { get; set; }
        public BridgeStatus status { get; set; }
        public string[] botbases { get; set; }
        public string[] logs { get; set; }
        public LogSettings log { get; set; }
        public string[] clientTypes { get; set; }
    }
}
