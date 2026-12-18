using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Net.Sockets;
using System.Text;
using Newtonsoft.Json;
using OasisBot.Manager.Models;

namespace OasisBot.Manager.Services
{
    /// <summary>
    /// عميل البريدج - بيكلم كل نسخة OasisBot على البورت بتاعها
    /// كل رسالة JSON سطر واحد
    /// </summary>
    public class BridgeClient
    {
        public const int RequiredProtocolVersion = 12;
        private readonly int _port;
        private readonly string _host = "127.0.0.1";

        public BridgeClient(int port)
        {
            _port = port;
        }

        public async Task<BridgeResponse> SendAsync(string cmd, string name = null, string message = null, int timeoutMs = 3000, string profile = null, int expectedPid = 0, bool? value = null, decimal? number = null, float? x = null, float? y = null, int? region = null, int? radius = null, int? areaIndex = null, int? rarityIndex = null, int[] skillIds = null, string[] iconKeys = null, uint? memberId = null, string[] names = null, int? slot = null, int? mapId = null, ItemsFilter itemsFilter = null, ItemShoppingEntryInfo[] itemsShopping = null, string receiver = null)
        {
            if (_port <= 0)
                return new BridgeResponse { ok = false, error = "Bridge port not set" };

            try
            {
                using var client = new TcpClient();
                var connectTask = client.ConnectAsync(_host, _port);
                if (await Task.WhenAny(connectTask, Task.Delay(timeoutMs)) != connectTask)
                    return new BridgeResponse { ok = false, error = "Connection timeout" };
                await connectTask;

                using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8);
                using var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

                var req = new BridgeRequest { cmd = cmd, name = name, message = message, profile = profile, expectedPid = expectedPid, value = value, number = number, x = x, y = y, region = region, radius = radius, areaIndex = areaIndex, rarityIndex = rarityIndex, skillIds = skillIds, iconKeys = iconKeys, memberId = memberId, names = names, slot = slot, mapId = mapId, itemsFilter = itemsFilter, itemsShopping = itemsShopping, receiver = receiver };
                var json = JsonConvert.SerializeObject(req);
                await writer.WriteLineAsync(json);

                var lineTask = reader.ReadLineAsync();
                if (await Task.WhenAny(lineTask, Task.Delay(timeoutMs)) != lineTask)
                    return new BridgeResponse { ok = false, error = "Read timeout" };

                var line = await lineTask;
                if (string.IsNullOrWhiteSpace(line))
                    return new BridgeResponse { ok = false, error = "Empty response" };

                return JsonConvert.DeserializeObject<BridgeResponse>(line);
            }
            catch (Exception ex)
            {
                return new BridgeResponse { ok = false, error = ex.Message };
            }
        }

        public Task<BridgeResponse> SetGeneralNumberAsync(string profile, int pid, string name, decimal number) => SendAsync("setGeneralNumber", name: name, profile: profile, expectedPid: pid, number: number);
        public Task<BridgeResponse> GetGeneralAsync(string profile, int pid) => SendAsync("getGeneral", profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetGeneralAsync(string profile, int pid, string name, bool value) => SendAsync("setGeneral", name: name, profile: profile, expectedPid: pid, value: value);
        public Task<BridgeResponse> SetGeneralPathAsync(string profile, int pid, string path) => SendAsync("setGeneralPath", message: path, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetClientTypeAsync(string profile, int pid, int clientType) => SendAsync("setClientType", profile: profile, expectedPid: pid, number: clientType);
        public Task<BridgeResponse> GeneralActionAsync(string profile, int pid, string action) => SendAsync("generalAction", name: action, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> TogglePendingAsync(string profile, int pid) => SendAsync("togglePending", profile: profile, expectedPid: pid);
        public Task<BridgeResponse> GetTrainingAsync(string profile, int pid) => SendAsync("getTraining", profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetTrainingAsync(string profile, int pid, string name, bool value) => SendAsync("setTraining", name: name, profile: profile, expectedPid: pid, value: value);
        public Task<BridgeResponse> SetTrainingNumberAsync(string profile, int pid, string name, decimal number) => SendAsync("setTrainingNumber", name: name, profile: profile, expectedPid: pid, number: number);
        public Task<BridgeResponse> SetTrainingPathAsync(string profile, int pid, string path) => SendAsync("setTrainingPath", message: path, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetTrainingAreaAsync(string profile, int pid, float x, float y, int region, int radius) => SendAsync("setTrainingArea", profile: profile, expectedPid: pid, x: x, y: y, region: region, radius: radius);
        public Task<BridgeResponse> SetTrainingModeAsync(string profile, int pid, string mode) => SendAsync("setTrainingMode", name: mode, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetTrainingAvoidanceAsync(string profile, int pid, string key, string behavior) => SendAsync("setTrainingAvoidance", name: key, message: behavior, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> TrainingActionAsync(string profile, int pid, string action, int? areaIndex = null, string message = null, decimal? number = null, int? radius = null) => SendAsync("trainingAction", name: action, message: message, profile: profile, expectedPid: pid, number: number, areaIndex: areaIndex, radius: radius);
        public Task<BridgeResponse> GetSkillsAsync(string profile, int pid) => SendAsync("getSkills", profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetSkillsAsync(string profile, int pid, string name, bool value) => SendAsync("setSkills", name: name, profile: profile, expectedPid: pid, value: value);
        public Task<BridgeResponse> SetSkillsNumberAsync(string profile, int pid, string name, decimal number) => SendAsync("setSkillsNumber", name: name, profile: profile, expectedPid: pid, number: number);
        public Task<BridgeResponse> SetSkillsSkillAsync(string profile, int pid, string name, uint skillId) => SendAsync("setSkillsSkill", name: name, profile: profile, expectedPid: pid, number: skillId);
        public Task<BridgeResponse> SetSkillsListAsync(string profile, int pid, string name, int rarityIndex, uint[] skillIds) => SendAsync("setSkillsList", name: name, profile: profile, expectedPid: pid, rarityIndex: rarityIndex, skillIds: skillIds.Select(id => checked((int)id)).ToArray());
        public Task<BridgeResponse> SkillsActionAsync(string profile, int pid, string action, uint skillId, uint? memberId = null, string[] names = null, int? slot = null, int? mapId = null, ItemsFilter itemsFilter = null, ItemShoppingEntryInfo[] itemsShopping = null, string receiver = null) => SendAsync("skillsAction", name: action, profile: profile, expectedPid: pid, number: skillId, memberId: memberId);
        public Task<BridgeResponse> GetSkillIconsAsync(string profile, int pid, string[] iconKeys) => SendAsync("getSkillIcons", profile: profile, expectedPid: pid, iconKeys: iconKeys);
        public Task<BridgeResponse> GetProtectionAsync(string profile, int pid) => SendAsync("getProtection", profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetProtectionAsync(string profile, int pid, string name, bool value) => SendAsync("setProtection", name: name, profile: profile, expectedPid: pid, value: value);
        public Task<BridgeResponse> SetProtectionNumberAsync(string profile, int pid, string name, decimal number) => SendAsync("setProtectionNumber", name: name, profile: profile, expectedPid: pid, number: number);
        public Task<BridgeResponse> SetProtectionSkillAsync(string profile, int pid, string name, uint skillId) => SendAsync("setProtectionSkill", name: name, profile: profile, expectedPid: pid, number: skillId);
        public Task<BridgeResponse> ProtectionActionAsync(string profile, int pid, string action) => SendAsync("protectionAction", name: action, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> GetPartyAsync(string profile, int pid) => SendAsync("getParty", profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetPartyAsync(string profile, int pid, string name, bool value) => SendAsync("setParty", name: name, profile: profile, expectedPid: pid, value: value);
        public Task<BridgeResponse> SetPartyNumberAsync(string profile, int pid, string name, decimal number) => SendAsync("setPartyNumber", name: name, profile: profile, expectedPid: pid, number: number);
        public Task<BridgeResponse> SetPartyTextAsync(string profile, int pid, string name, string value) => SendAsync("setPartyText", name: name, message: value, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetPartyListAsync(string profile, int pid, string name, string[] values) => SendAsync("setPartyList", name: name, names: values, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetPartyBuffAsync(string profile, int pid, string memberName, string group, uint[] skillIds) => SendAsync("setPartyBuff", name: memberName, message: group, skillIds: skillIds?.Select(id => checked((int)id)).ToArray(), profile: profile, expectedPid: pid);
        public Task<BridgeResponse> PartyActionAsync(string profile, int pid, string action, uint targetId = 0) => SendAsync("partyAction", name: action, memberId: targetId, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> GetInventoryAsync(string profile, int pid, int containerIndex = 0) => SendAsync("getInventory", profile: profile, expectedPid: pid, number: containerIndex);
        public Task<BridgeResponse> SetInventoryAsync(string profile, int pid, string name, bool value, int containerIndex = 0) => SendAsync("setInventory", name: name, profile: profile, expectedPid: pid, value: value, number: containerIndex);
        public Task<BridgeResponse> SetInventoryListAsync(string profile, int pid, string name, string[] values, int containerIndex = 0) => SendAsync("setInventoryList", name: name, names: values, profile: profile, expectedPid: pid, number: containerIndex);
        public Task<BridgeResponse> InventoryActionAsync(string profile, int pid, string action, int containerIndex = 0, int slot = -1, int mapId = -1, string fingerprint = null) => SendAsync("inventoryAction", name: action, message: fingerprint, profile: profile, expectedPid: pid, number: containerIndex, slot: slot >= 0 ? slot : null, mapId: mapId >= 0 ? mapId : null);
        public Task<BridgeResponse> GetItemsAsync(string profile, int pid) => SendAsync("getItems", profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetItemsAsync(string profile, int pid, string name, bool value) => SendAsync("setItems", name: name, profile: profile, expectedPid: pid, value: value);
        public Task<BridgeResponse> SetItemsListAsync(string profile, int pid, string name, string[] values) => SendAsync("setItemsList", name: name, names: values, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetItemsShoppingAsync(string profile, int pid, ItemShoppingEntryInfo[] values) => SendAsync("setItemsShopping", itemsShopping: values, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> GetItemsProductsAsync(string profile, int pid, int category, string search, bool showEquipment) => SendAsync("getItemsProducts", profile: profile, expectedPid: pid, number: category, message: search, value: showEquipment);
        public Task<BridgeResponse> SearchItemsAsync(string profile, int pid, ItemsFilter filter) => SendAsync("searchItems", itemsFilter: filter, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> ItemsActionAsync(string profile, int pid, string action, string codeName = "", bool pickOnlyChar = false) => SendAsync("itemsAction", name: action, message: codeName, profile: profile, expectedPid: pid, value: pickOnlyChar);
        public Task<BridgeResponse> GetMapAsync(string profile, int pid) => SendAsync("getMap", profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetMapAsync(string profile, int pid, string name, bool value) => SendAsync("setMap", name: name, profile: profile, expectedPid: pid, value: value);
        public Task<BridgeResponse> SetMapViewAsync(string profile, int pid, int viewType) => SendAsync("setMapView", profile: profile, expectedPid: pid, number: viewType);
        public Task<BridgeResponse> GetMapImageAsync(string profile, int pid) => SendAsync("getMapImage", profile: profile, expectedPid: pid);
        public Task<BridgeResponse> MapActionAsync(string profile, int pid, string action, float x = 0, float y = 0, string frameToken = null) => SendAsync("mapAction", name: action, message: frameToken, profile: profile, expectedPid: pid, x: x, y: y);
        public Task<BridgeResponse> GetStatisticsAsync(string profile, int pid) => SendAsync("getStatistics", profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetStatisticsAsync(string profile, int pid, string name, bool value) => SendAsync("setStatistics", name: name, profile: profile, expectedPid: pid, value: value);
        public Task<BridgeResponse> StatisticsActionAsync(string profile, int pid, string action, string statisticName = null) => SendAsync("statisticsAction", name: action, message: statisticName, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> GetChatAsync(string profile, int pid) => SendAsync("getChat", profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SendChatAsync(string profile, int pid, string channel, string message, string receiver = null) => SendAsync("sendChat", name: channel, message: message, receiver: receiver, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> ChatActionAsync(string profile, int pid, string action, string channel = null) => SendAsync("chatAction", name: action, message: channel, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> PingAsync() => SendAsync("ping");
        public Task<BridgeResponse> GetStatusAsync() => SendAsync("getStatus");
        public Task<BridgeResponse> StartBotAsync() => SendAsync("startBot");
        public Task<BridgeResponse> StopBotAsync() => SendAsync("stopBot");
        public Task<BridgeResponse> GetBotbasesAsync() => SendAsync("getBotbases");
        public Task<BridgeResponse> SetBotbaseAsync(string name) => SendAsync("setBotbase", name: name);
        public Task<BridgeResponse> GetLogAsync(string profile, int pid) => SendAsync("getLog", profile: profile, expectedPid: pid);
        public Task<BridgeResponse> SetLogAsync(string profile, int pid, string name, bool value) => SendAsync("setLog", name: name, value: value, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> LogActionAsync(string profile, int pid, string action) => SendAsync("logAction", name: action, profile: profile, expectedPid: pid);
        public Task<BridgeResponse> GetLogsAsync() => SendAsync("getLogs");
        public Task<BridgeResponse> ShutdownAsync() => SendAsync("shutdown");
    }
}
