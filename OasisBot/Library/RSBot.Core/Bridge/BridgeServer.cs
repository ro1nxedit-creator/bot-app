using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using RSBot.Core.Components;
using RSBot.Core.Event;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// سيرفر البريدج - بيشتغل جوه كل نسخة OasisBot على Port مستقل
    /// بيستقبل أوامر JSON من الـ Manager وينفذها على نفس الـ Static الموجود
    /// مثال: {"cmd":"startBot"} / {"cmd":"getStatus"}
    /// </summary>
    public class BridgeServer : IDisposable
    {
        private TcpListener _listener;
        private CancellationTokenSource _cts;
        private readonly List<string> _recentLogs = new();
        private readonly object _logLock = new();
        private bool _disposed;

        public int Port { get; private set; }
        public bool IsRunning { get; private set; }

        public void Start()
        {
            if (IsRunning)
                return;

            _cts = new CancellationTokenSource();
            _listener = new TcpListener(IPAddress.Loopback, 0); // 0 = أي بورت فاضي
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            IsRunning = true;
            BridgeConfig.SetRunning(true);
            BridgeConfig.WritePortFile(Port);

            Log.Notify($"[Bridge] Listening on 127.0.0.1:{Port} (Profile: {ProfileManager.SelectedProfile})");

            // نسجل اللوجز عشان الـ Manager يقدر يقراها
            EventManager.SubscribeEvent("OnAddLog", new Action<string, LogLevel>((msg, level) =>
            {
                lock (_logLock)
                {
                    _recentLogs.Add($"[{DateTime.Now:HH:mm:ss}] [{level}] {msg}");
                    if (_recentLogs.Count > 200)
                        _recentLogs.RemoveAt(0);
                }
            }));

            _ = AcceptLoopAsync(_cts.Token);
        }

        private async Task AcceptLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var client = await _listener.AcceptTcpClientAsync();
                    _ = HandleClientAsync(client, token);
                }
                catch (OperationCanceledException) { break; }
                catch (SocketException) { break; }
                catch (Exception ex)
                {
                    Log.Warn($"[Bridge] Accept error: {ex.Message}");
                    await Task.Delay(500, token);
                }
            }
        }

        private async Task HandleClientAsync(TcpClient client, CancellationToken token)
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            using (var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true })
            {
                try
                {
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrWhiteSpace(line))
                        return;

                    var req = JsonConvert.DeserializeObject<BridgeRequest>(line);
                    var resp = Execute(req);
                    var json = JsonConvert.SerializeObject(resp);
                    await writer.WriteLineAsync(json);
                }
                catch (Exception ex)
                {
                    var err = new BridgeResponse { ok = false, error = ex.Message };
                    try { await writer.WriteLineAsync(JsonConvert.SerializeObject(err)); } catch { }
                }
            }
        }

        private BridgeResponse Execute(BridgeRequest req)
        {
            if (req == null || string.IsNullOrEmpty(req.cmd))
                return new BridgeResponse { ok = false, error = "Empty command" };

            try
            {
                switch (req.cmd)
                {
                    case BridgeCommands.Ping:
                        return new BridgeResponse { ok = true, status = BuildStatus() };

                    case BridgeCommands.GetStatus:
                        return new BridgeResponse { ok = true, status = BuildStatus() };

                    case BridgeCommands.StartBot:
                        if (Kernel.Bot == null)
                            return new BridgeResponse { ok = false, error = "Bot not initialized" };
                        Kernel.Bot.Start();
                        return new BridgeResponse { ok = true, status = BuildStatus() };

                    case BridgeCommands.StopBot:
                        if (Kernel.Bot == null)
                            return new BridgeResponse { ok = false, error = "Bot not initialized" };
                        Kernel.Bot.Stop();
                        return new BridgeResponse { ok = true, status = BuildStatus() };

                    case BridgeCommands.GetBotbases:
                        var names = Kernel.BotbaseManager?.Bots?.Values.Select(b => b.Name).ToArray() ?? Array.Empty<string>();
                        return new BridgeResponse { ok = true, botbases = names, status = BuildStatus() };

                    case BridgeCommands.SetBotbase:
                        // Changing botbase also changes WinForms UI state; do it through the bot UI for now.
                        return new BridgeResponse { ok = false, error = "Change botbase using the bot interface" };

                    case BridgeCommands.GetGeneral:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        return GeneralResponse();

                    case BridgeCommands.SetGeneralNumber:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.number.HasValue || GeneralBridge.SetNumber == null)
                            return new BridgeResponse { ok = false, error = "Value or General view unavailable" };
                        var numberError = GeneralBridge.SetNumber(req.name, req.number.Value);
                        if (numberError != null) return new BridgeResponse { ok = false, error = numberError };
                        return GeneralResponse();

                    case BridgeCommands.SetGeneral:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.value.HasValue)
                            return new BridgeResponse { ok = false, error = "Missing value" };
                        var setter = GeneralBridge.SetOption;
                        if (setter == null)
                            return new BridgeResponse { ok = false, error = "General view is not ready" };
                        var generalError = setter(req.name, req.value.Value);
                        if (generalError != null)
                            return new BridgeResponse { ok = false, error = generalError };
                        return GeneralResponse();

                    case BridgeCommands.SetGeneralPath:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.message) || GeneralBridge.SetPath == null)
                            return new BridgeResponse { ok = false, error = "Path or General view unavailable" };
                        var pathError = GeneralBridge.SetPath(req.message);
                        if (pathError != null) return new BridgeResponse { ok = false, error = pathError };
                        return GeneralResponse();

                    case BridgeCommands.SetClientType:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.number.HasValue || decimal.Truncate(req.number.Value) != req.number.Value || req.number.Value < 0 || req.number.Value > int.MaxValue || GeneralBridge.SetClientType == null)
                            return new BridgeResponse { ok = false, error = "Client type or General view unavailable" };
                        var clientTypeError = GeneralBridge.SetClientType((int)req.number.Value);
                        if (clientTypeError != null) return new BridgeResponse { ok = false, error = clientTypeError };
                        return GeneralResponse();

                    case BridgeCommands.GeneralAction:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || GeneralBridge.RunAction == null)
                            return new BridgeResponse { ok = false, error = "Action or General view unavailable" };
                        var actionError = GeneralBridge.RunAction(req.name);
                        if (actionError != null) return new BridgeResponse { ok = false, error = actionError };
                        return GeneralResponse();

                    case BridgeCommands.TogglePending:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (GeneralBridge.TogglePending == null)
                            return new BridgeResponse { ok = false, error = "General view is not ready" };
                        var pendingError = GeneralBridge.TogglePending();
                        if (pendingError != null) return new BridgeResponse { ok = false, error = pendingError };
                        return GeneralResponse();

                    case BridgeCommands.GetTraining:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (TrainingBridge.GetState == null)
                            return new BridgeResponse { ok = false, error = "Training botbase unavailable" };
                        return TrainingResponse();

                    case BridgeCommands.SetTraining:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.value.HasValue || TrainingBridge.SetOption == null)
                            return new BridgeResponse { ok = false, error = "Value or Training botbase unavailable" };
                        var trainingOptionError = TrainingBridge.SetOption(req.name, req.value.Value);
                        if (trainingOptionError != null) return new BridgeResponse { ok = false, error = trainingOptionError };
                        return TrainingResponse();

                    case BridgeCommands.SetTrainingNumber:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.number.HasValue || TrainingBridge.SetNumber == null)
                            return new BridgeResponse { ok = false, error = "Value or Training botbase unavailable" };
                        var trainingNumberError = TrainingBridge.SetNumber(req.name, req.number.Value);
                        if (trainingNumberError != null) return new BridgeResponse { ok = false, error = trainingNumberError };
                        return TrainingResponse();

                    case BridgeCommands.SetTrainingPath:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.message) || TrainingBridge.SetPath == null)
                            return new BridgeResponse { ok = false, error = "Path or Training botbase unavailable" };
                        var trainingPathError = TrainingBridge.SetPath(req.message);
                        if (trainingPathError != null) return new BridgeResponse { ok = false, error = trainingPathError };
                        return TrainingResponse();

                    case BridgeCommands.SetTrainingArea:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.x.HasValue || !req.y.HasValue || !req.region.HasValue || !req.radius.HasValue || TrainingBridge.SetArea == null)
                            return new BridgeResponse { ok = false, error = "Incomplete area or Training botbase unavailable" };
                        var trainingAreaError = TrainingBridge.SetArea(req.x.Value, req.y.Value, req.region.Value, req.radius.Value);
                        if (trainingAreaError != null) return new BridgeResponse { ok = false, error = trainingAreaError };
                        return TrainingResponse();

                    case BridgeCommands.SetTrainingMode:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || TrainingBridge.SetMode == null)
                            return new BridgeResponse { ok = false, error = "Mode or Training botbase unavailable" };
                        var trainingModeError = TrainingBridge.SetMode(req.name);
                        if (trainingModeError != null) return new BridgeResponse { ok = false, error = trainingModeError };
                        return TrainingResponse();

                    case BridgeCommands.SetTrainingAvoidance:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || string.IsNullOrWhiteSpace(req.message) || TrainingBridge.SetAvoidance == null)
                            return new BridgeResponse { ok = false, error = "Avoidance value or Training botbase unavailable" };
                        var avoidanceError = TrainingBridge.SetAvoidance(req.name, req.message);
                        if (avoidanceError != null) return new BridgeResponse { ok = false, error = avoidanceError };
                        return TrainingResponse();

                    case BridgeCommands.TrainingAction:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || TrainingBridge.RunAction == null)
                            return new BridgeResponse { ok = false, error = "Action or Training botbase unavailable" };
                        var trainingActionError = TrainingBridge.RunAction(req.name, req.areaIndex, req.message, req.radius);
                        if (trainingActionError != null) return new BridgeResponse { ok = false, error = trainingActionError };
                        return TrainingResponse();

                    case BridgeCommands.GetSkills:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (SkillsBridge.GetState == null)
                            return new BridgeResponse { ok = false, error = "Skills plugin unavailable" };
                        return SkillsResponse();

                    case BridgeCommands.SetSkills:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.value.HasValue || SkillsBridge.SetOption == null)
                            return new BridgeResponse { ok = false, error = "Value or Skills plugin unavailable" };
                        var skillsOptionError = SkillsBridge.SetOption(req.name, req.value.Value);
                        if (skillsOptionError != null) return new BridgeResponse { ok = false, error = skillsOptionError };
                        return SkillsResponse();

                    case BridgeCommands.SetSkillsNumber:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.number.HasValue || SkillsBridge.SetNumber == null)
                            return new BridgeResponse { ok = false, error = "Value or Skills plugin unavailable" };
                        var skillsNumberError = SkillsBridge.SetNumber(req.name, req.number.Value);
                        if (skillsNumberError != null) return new BridgeResponse { ok = false, error = skillsNumberError };
                        return SkillsResponse();

                    case BridgeCommands.SetSkillsSkill:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.number.HasValue || req.number.Value < 0 || req.number.Value > uint.MaxValue || decimal.Truncate(req.number.Value) != req.number.Value || SkillsBridge.SetSkill == null)
                            return new BridgeResponse { ok = false, error = "Skill or Skills plugin unavailable" };
                        var skillsSkillError = SkillsBridge.SetSkill(req.name, (uint)req.number.Value);
                        if (skillsSkillError != null) return new BridgeResponse { ok = false, error = skillsSkillError };
                        return SkillsResponse();

                    case BridgeCommands.SetSkillsList:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || !req.rarityIndex.HasValue || req.skillIds == null || req.skillIds.Any(id => id < 0) || SkillsBridge.SetList == null)
                            return new BridgeResponse { ok = false, error = "Skill list or Skills plugin unavailable" };
                        var skillsListError = SkillsBridge.SetList(req.name, req.rarityIndex.Value, req.skillIds.Select(id => (uint)id).ToArray());
                        if (skillsListError != null) return new BridgeResponse { ok = false, error = skillsListError };
                        return SkillsResponse();

                    case BridgeCommands.SkillsAction:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || !req.number.HasValue || req.number.Value < 0 || req.number.Value > uint.MaxValue || decimal.Truncate(req.number.Value) != req.number.Value || SkillsBridge.RunAction == null)
                            return new BridgeResponse { ok = false, error = "Action or Skills plugin unavailable" };
                        var skillsActionError = SkillsBridge.RunAction(req.name, (uint)req.number.Value, req.memberId ?? 0);
                        if (skillsActionError != null) return new BridgeResponse { ok = false, error = skillsActionError };
                        return SkillsResponse();

                    case BridgeCommands.GetSkillIcons:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (req.iconKeys == null || SkillsBridge.GetIcons == null)
                            return new BridgeResponse { ok = false, error = "Icons or Skills plugin unavailable" };
                        return new BridgeResponse
                        {
                            ok = true,
                            status = BuildStatus(),
                            skillIcons = SkillsBridge.GetIcons(req.iconKeys)
                        };

                    case BridgeCommands.GetProtection:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (ProtectionBridge.GetState == null)
                            return new BridgeResponse { ok = false, error = "Protection plugin unavailable" };
                        return ProtectionResponse();

                    case BridgeCommands.SetProtection:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.value.HasValue || ProtectionBridge.SetOption == null)
                            return new BridgeResponse { ok = false, error = "Value or Protection plugin unavailable" };
                        var protectionOptionError = ProtectionBridge.SetOption(req.name, req.value.Value);
                        if (protectionOptionError != null) return new BridgeResponse { ok = false, error = protectionOptionError };
                        return ProtectionResponse();

                    case BridgeCommands.SetProtectionNumber:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.number.HasValue || ProtectionBridge.SetNumber == null)
                            return new BridgeResponse { ok = false, error = "Value or Protection plugin unavailable" };
                        var protectionNumberError = ProtectionBridge.SetNumber(req.name, req.number.Value);
                        if (protectionNumberError != null) return new BridgeResponse { ok = false, error = protectionNumberError };
                        return ProtectionResponse();

                    case BridgeCommands.SetProtectionSkill:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.number.HasValue || req.number.Value < 0 || req.number.Value > uint.MaxValue || decimal.Truncate(req.number.Value) != req.number.Value || ProtectionBridge.SetSkill == null)
                            return new BridgeResponse { ok = false, error = "Skill or Protection plugin unavailable" };
                        var protectionSkillError = ProtectionBridge.SetSkill(req.name, (uint)req.number.Value);
                        if (protectionSkillError != null) return new BridgeResponse { ok = false, error = protectionSkillError };
                        return ProtectionResponse();

                    case BridgeCommands.ProtectionAction:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || ProtectionBridge.RunAction == null)
                            return new BridgeResponse { ok = false, error = "Action or Protection plugin unavailable" };
                        var protectionActionError = ProtectionBridge.RunAction(req.name);
                        if (protectionActionError != null) return new BridgeResponse { ok = false, error = protectionActionError };
                        return ProtectionResponse();

                    case BridgeCommands.GetParty:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (PartyBridge.GetState == null)
                            return new BridgeResponse { ok = false, error = "Party plugin unavailable" };
                        return PartyResponse();

                    case BridgeCommands.SetParty:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.value.HasValue || PartyBridge.SetOption == null)
                            return new BridgeResponse { ok = false, error = "Value or Party plugin unavailable" };
                        var partyOptionError = PartyBridge.SetOption(req.name, req.value.Value);
                        if (partyOptionError != null) return new BridgeResponse { ok = false, error = partyOptionError };
                        return PartyResponse();

                    case BridgeCommands.SetPartyNumber:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.number.HasValue || PartyBridge.SetNumber == null)
                            return new BridgeResponse { ok = false, error = "Value or Party plugin unavailable" };
                        var partyNumberError = PartyBridge.SetNumber(req.name, req.number.Value);
                        if (partyNumberError != null) return new BridgeResponse { ok = false, error = partyNumberError };
                        return PartyResponse();

                    case BridgeCommands.SetPartyText:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (req.message == null || PartyBridge.SetText == null)
                            return new BridgeResponse { ok = false, error = "Text or Party plugin unavailable" };
                        var partyTextError = PartyBridge.SetText(req.name, req.message);
                        if (partyTextError != null) return new BridgeResponse { ok = false, error = partyTextError };
                        return PartyResponse();

                    case BridgeCommands.SetPartyList:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || req.names == null || PartyBridge.SetList == null)
                            return new BridgeResponse { ok = false, error = "List or Party plugin unavailable" };
                        var partyListError = PartyBridge.SetList(req.name, req.names);
                        if (partyListError != null) return new BridgeResponse { ok = false, error = partyListError };
                        return PartyResponse();

                    case BridgeCommands.SetPartyBuff:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || req.message == null || PartyBridge.SetBuffMember == null)
                            return new BridgeResponse { ok = false, error = "Buff member or Party plugin unavailable" };
                        if (req.skillIds?.Any(id => id < 0) == true)
                            return new BridgeResponse { ok = false, error = "Invalid buff skill ID" };
                        var partyBuffIds = req.skillIds == null ? null : req.skillIds.Select(id => (uint)id).ToArray();
                        var partyBuffError = PartyBridge.SetBuffMember(req.name, req.message, partyBuffIds);
                        if (partyBuffError != null) return new BridgeResponse { ok = false, error = partyBuffError };
                        return PartyResponse();

                    case BridgeCommands.PartyAction:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || PartyBridge.RunAction == null)
                            return new BridgeResponse { ok = false, error = "Action or Party plugin unavailable" };
                        var partyActionError = PartyBridge.RunAction(req.name, req.memberId ?? 0);
                        if (partyActionError != null) return new BridgeResponse { ok = false, error = partyActionError };
                        return PartyResponse();

                    case BridgeCommands.GetInventory:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (InventoryBridge.GetState == null)
                            return new BridgeResponse { ok = false, error = "Inventory plugin unavailable" };
                        if (req.number.HasValue && (req.number.Value < 0 || req.number.Value > 9 || decimal.Truncate(req.number.Value) != req.number.Value))
                            return new BridgeResponse { ok = false, error = "Invalid inventory container" };
                        return InventoryResponse(req.number.HasValue ? (int)req.number.Value : 0);

                    case BridgeCommands.SetInventory:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.value.HasValue || InventoryBridge.SetOption == null)
                            return new BridgeResponse { ok = false, error = "Value or Inventory plugin unavailable" };
                        if (req.number.HasValue && (req.number.Value < 0 || req.number.Value > 9 || decimal.Truncate(req.number.Value) != req.number.Value))
                            return new BridgeResponse { ok = false, error = "Invalid inventory container" };
                        var inventoryOptionError = InventoryBridge.SetOption(req.name, req.value.Value);
                        if (inventoryOptionError != null) return new BridgeResponse { ok = false, error = inventoryOptionError };
                        return InventoryResponse(req.number.HasValue ? (int)req.number.Value : 0);

                    case BridgeCommands.SetInventoryList:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || req.names == null || InventoryBridge.SetList == null)
                            return new BridgeResponse { ok = false, error = "List or Inventory plugin unavailable" };
                        if (req.number.HasValue && (req.number.Value < 0 || req.number.Value > 9 || decimal.Truncate(req.number.Value) != req.number.Value))
                            return new BridgeResponse { ok = false, error = "Invalid inventory container" };
                        var inventoryListError = InventoryBridge.SetList(req.name, req.names);
                        if (inventoryListError != null) return new BridgeResponse { ok = false, error = inventoryListError };
                        return InventoryResponse(req.number.HasValue ? (int)req.number.Value : 0);

                    case BridgeCommands.InventoryAction:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || InventoryBridge.RunAction == null)
                            return new BridgeResponse { ok = false, error = "Action or Inventory plugin unavailable" };
                        if (req.number.HasValue && (req.number.Value < 0 || req.number.Value > 9 || decimal.Truncate(req.number.Value) != req.number.Value))
                            return new BridgeResponse { ok = false, error = "Invalid inventory container" };
                        if (req.name != "sort" && req.name != "refresh" && !req.slot.HasValue)
                            return new BridgeResponse { ok = false, error = "An inventory slot is required" };
                        if (req.slot.HasValue && (req.slot.Value < 0 || req.slot.Value > 255))
                            return new BridgeResponse { ok = false, error = "Invalid inventory slot" };
                        var inventoryActionError = InventoryBridge.RunAction(req.name, req.number.HasValue ? (int)req.number.Value : 0, req.slot ?? -1, req.mapId ?? -1, req.message);
                        if (inventoryActionError != null) return new BridgeResponse { ok = false, error = inventoryActionError };
                        return InventoryResponse(req.number.HasValue ? (int)req.number.Value : 0);

                    case BridgeCommands.GetItems:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (ItemsBridge.GetState == null)
                            return new BridgeResponse { ok = false, error = "Items plugin unavailable" };
                        return ItemsResponse();

                    case BridgeCommands.SetItems:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.value.HasValue || ItemsBridge.SetOption == null)
                            return new BridgeResponse { ok = false, error = "Value or Items plugin unavailable" };
                        var itemsOptionError = ItemsBridge.SetOption(req.name, req.value.Value);
                        if (itemsOptionError != null) return new BridgeResponse { ok = false, error = itemsOptionError };
                        return ItemsResponse();

                    case BridgeCommands.SetItemsList:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || req.names == null || ItemsBridge.SetList == null)
                            return new BridgeResponse { ok = false, error = "List or Items plugin unavailable" };
                        var itemsListError = ItemsBridge.SetList(req.name, req.names);
                        if (itemsListError != null) return new BridgeResponse { ok = false, error = itemsListError };
                        return ItemsResponse();

                    case BridgeCommands.SetItemsShopping:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (req.itemsShopping == null || ItemsBridge.SetShopping == null)
                            return new BridgeResponse { ok = false, error = "Shopping list or Items plugin unavailable" };
                        var itemsShoppingError = ItemsBridge.SetShopping(req.itemsShopping);
                        if (itemsShoppingError != null) return new BridgeResponse { ok = false, error = itemsShoppingError };
                        return ItemsResponse();

                    case BridgeCommands.GetItemsProducts:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (ItemsBridge.LoadProducts == null)
                            return new BridgeResponse { ok = false, error = "Items plugin unavailable" };
                        if (req.number.HasValue && (req.number.Value < 0 || req.number.Value > 4 || decimal.Truncate(req.number.Value) != req.number.Value))
                            return new BridgeResponse { ok = false, error = "Invalid store category" };
                        var itemsProductsError = ItemsBridge.LoadProducts(req.number.HasValue ? (int)req.number.Value : 0, req.message ?? string.Empty, req.value ?? false);
                        if (itemsProductsError != null) return new BridgeResponse { ok = false, error = itemsProductsError };
                        return ItemsResponse();

                    case BridgeCommands.SearchItems:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (req.itemsFilter == null || ItemsBridge.Search == null)
                            return new BridgeResponse { ok = false, error = "Item filter or Items plugin unavailable" };
                        var itemsSearchError = ItemsBridge.Search(req.itemsFilter);
                        if (itemsSearchError != null) return new BridgeResponse { ok = false, error = itemsSearchError };
                        return ItemsResponse();

                    case BridgeCommands.ItemsAction:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || ItemsBridge.RunAction == null)
                            return new BridgeResponse { ok = false, error = "Action or Items plugin unavailable" };
                        var itemsActionError = ItemsBridge.RunAction(req.name, req.message ?? string.Empty, req.value ?? false);
                        if (itemsActionError != null) return new BridgeResponse { ok = false, error = itemsActionError };
                        return ItemsResponse();

                    case BridgeCommands.GetMap:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (MapBridge.GetState == null)
                            return new BridgeResponse { ok = false, error = "Map plugin unavailable" };
                        return MapResponse();

                    case BridgeCommands.SetMap:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.value.HasValue || MapBridge.SetOption == null)
                            return new BridgeResponse { ok = false, error = "Value or Map plugin unavailable" };
                        var mapOptionError = MapBridge.SetOption(req.name, req.value.Value);
                        if (mapOptionError != null) return new BridgeResponse { ok = false, error = mapOptionError };
                        return MapResponse();

                    case BridgeCommands.SetMapView:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.number.HasValue || MapBridge.SetViewType == null)
                            return new BridgeResponse { ok = false, error = "View type or Map plugin unavailable" };
                        if (req.number.Value < 0 || req.number.Value > 6 || decimal.Truncate(req.number.Value) != req.number.Value)
                            return new BridgeResponse { ok = false, error = "Invalid map view type" };
                        var mapViewError = MapBridge.SetViewType((int)req.number.Value);
                        if (mapViewError != null) return new BridgeResponse { ok = false, error = mapViewError };
                        return MapResponse();

                    case BridgeCommands.GetMapImage:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (MapBridge.GetImage == null)
                            return new BridgeResponse { ok = false, error = "Map plugin unavailable" };
                        return MapImageResponse(MapBridge.GetImage());

                    case BridgeCommands.MapAction:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || MapBridge.RunAction == null)
                            return new BridgeResponse { ok = false, error = "Action or Map plugin unavailable" };
                        if (req.name == "moveTo" && (!req.x.HasValue || !req.y.HasValue || string.IsNullOrEmpty(req.message)))
                            return new BridgeResponse { ok = false, error = "A map point and frame token are required" };
                        var mapActionError = MapBridge.RunAction(req.name, req.x ?? 0, req.y ?? 0, req.message);
                        if (mapActionError != null) return new BridgeResponse { ok = false, error = mapActionError };
                        return MapResponse();

                    case BridgeCommands.GetStatistics:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (StatisticsBridge.GetState == null)
                            return new BridgeResponse { ok = false, error = "Statistics plugin unavailable" };
                        return StatisticsResponse();

                    case BridgeCommands.SetStatistics:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.value.HasValue || StatisticsBridge.SetOption == null)
                            return new BridgeResponse { ok = false, error = "Value or Statistics plugin unavailable" };
                        var statisticsOptionError = StatisticsBridge.SetOption(req.name, req.value.Value);
                        if (statisticsOptionError != null) return new BridgeResponse { ok = false, error = statisticsOptionError };
                        return StatisticsResponse();

                    case BridgeCommands.StatisticsAction:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || StatisticsBridge.RunAction == null)
                            return new BridgeResponse { ok = false, error = "Action or Statistics plugin unavailable" };
                        var statisticsActionError = StatisticsBridge.RunAction(req.name, req.message ?? string.Empty);
                        if (statisticsActionError != null) return new BridgeResponse { ok = false, error = statisticsActionError };
                        return StatisticsResponse();

                    case BridgeCommands.GetChat:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (ChatBridge.GetState == null)
                            return new BridgeResponse { ok = false, error = "Chat plugin unavailable" };
                        return ChatResponse();

                    case BridgeCommands.SendChat:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (ChatBridge.Send == null)
                            return new BridgeResponse { ok = false, error = "Chat plugin unavailable" };
                        var chatSendError = ChatBridge.Send(req.name, req.message ?? string.Empty, req.receiver);
                        if (chatSendError != null) return new BridgeResponse { ok = false, error = chatSendError };
                        return ChatResponse();

                    case BridgeCommands.ChatAction:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || ChatBridge.RunAction == null)
                            return new BridgeResponse { ok = false, error = "Action or Chat plugin unavailable" };
                        var chatActionError = ChatBridge.RunAction(req.name, req.message ?? string.Empty);
                        if (chatActionError != null) return new BridgeResponse { ok = false, error = chatActionError };
                        return ChatResponse();

                    case BridgeCommands.GetLog:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (LogBridge.GetState == null)
                            return new BridgeResponse { ok = false, error = "Log plugin unavailable" };
                        return LogResponse();

                    case BridgeCommands.SetLog:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || !req.value.HasValue || LogBridge.SetOption == null)
                            return new BridgeResponse { ok = false, error = "Log option or plugin unavailable" };
                        var logOptionError = LogBridge.SetOption(req.name, req.value.Value, req.profile);
                        if (logOptionError != null) return new BridgeResponse { ok = false, error = logOptionError };
                        return LogResponse();

                    case BridgeCommands.LogAction:
                        if (!IsExpectedIdentity(req))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (string.IsNullOrWhiteSpace(req.name) || LogBridge.RunAction == null)
                            return new BridgeResponse { ok = false, error = "Action or Log plugin unavailable" };
                        var logActionError = LogBridge.RunAction(req.name, req.profile);
                        if (logActionError != null) return new BridgeResponse { ok = false, error = logActionError };
                        return LogResponse();

                    case BridgeCommands.GetLogs:
                        lock (_logLock)
                        {
                            return new BridgeResponse { ok = true, logs = _recentLogs.ToArray(), status = BuildStatus() };
                        }

                    case BridgeCommands.GetCharacter:
                        return new BridgeResponse { ok = true, status = BuildStatus() };

                    case BridgeCommands.Shutdown:
                        _ = Task.Run(async () =>
                        {
                            await Task.Delay(500);
                            try { Kernel.Bot?.Stop(); } catch { }
                            try { Kernel.Proxy?.Shutdown(); } catch { }
                            Environment.Exit(0);
                        });
                        return new BridgeResponse { ok = true };

                    default:
                        return new BridgeResponse { ok = false, error = $"Unknown command: {req.cmd}" };
                }
            }
            catch (Exception ex)
            {
                return new BridgeResponse { ok = false, error = ex.Message };
            }
        }

        private static bool IsExpectedIdentity(BridgeRequest req)
        {
            return req.expectedPid == System.Diagnostics.Process.GetCurrentProcess().Id &&
                string.Equals(req.profile, ProfileManager.SelectedProfile, StringComparison.OrdinalIgnoreCase);
        }

        private static BridgeResponse LogResponse()
        {
            return new BridgeResponse
            {
                ok = true,
                status = BuildStatus(),
                log = LogBridge.GetState?.Invoke()
            };
        }

        private static BridgeResponse GeneralResponse()
        {
            return new BridgeResponse
            {
                ok = true,
                status = BuildStatus(),
                general = BuildGeneral(),
                clientTypes = Enum.GetNames(typeof(GameClientType))
            };
        }

        private static BridgeResponse SkillsResponse()
        {
            return new BridgeResponse
            {
                ok = true,
                status = BuildStatus(),
                skills = SkillsBridge.GetState?.Invoke()
            };
        }

        private static BridgeResponse ProtectionResponse()
        {
            return new BridgeResponse
            {
                ok = true,
                status = BuildStatus(),
                protection = ProtectionBridge.GetState?.Invoke()
            };
        }

        private static BridgeResponse PartyResponse()
        {
            return new BridgeResponse
            {
                ok = true,
                status = BuildStatus(),
                party = PartyBridge.GetState?.Invoke()
            };
        }

        private static BridgeResponse MapImageResponse(MapFrame frame)
        {
            return new BridgeResponse
            {
                ok = true,
                status = BuildStatus(),
                mapImage = frame?.Image,
                mapFrameToken = frame?.Token
            };
        }

        private static BridgeResponse MapResponse(string mapImage = null)
        {
            return new BridgeResponse
            {
                ok = true,
                status = BuildStatus(),
                map = MapBridge.GetState?.Invoke(),
                mapImage = mapImage
            };
        }

        private static BridgeResponse ChatResponse()
        {
            return new BridgeResponse
            {
                ok = true,
                status = BuildStatus(),
                chat = ChatBridge.GetState?.Invoke()
            };
        }

        private static BridgeResponse StatisticsResponse()
        {
            return new BridgeResponse
            {
                ok = true,
                status = BuildStatus(),
                statistics = StatisticsBridge.GetState?.Invoke()
            };
        }

        private static BridgeResponse ItemsResponse()
        {
            return new BridgeResponse
            {
                ok = true,
                status = BuildStatus(),
                items = ItemsBridge.GetState?.Invoke()
            };
        }

        private static BridgeResponse InventoryResponse(int containerIndex)
        {
            var response = new BridgeResponse
            {
                ok = true,
                status = BuildStatus(),
                inventory = InventoryBridge.GetState?.Invoke(containerIndex)
            };
            try { InventoryBridge.RefreshView?.Invoke(containerIndex); }
            catch { }
            return response;
        }

        private static BridgeResponse TrainingResponse()
        {
            return new BridgeResponse
            {
                ok = true,
                status = BuildStatus(),
                training = TrainingBridge.GetState?.Invoke()
            };
        }

        private static GeneralSettings BuildGeneral()
        {
            var bot = GlobalConfig.Profile.Bot;
            var state = GeneralBridge.GetState?.Invoke() ?? new GeneralBridgeState();
            var path = Path.Combine(GlobalConfig.Profile.SilkroadDirectory ?? string.Empty, GlobalConfig.Profile.SilkroadExecutable ?? string.Empty);
            return new GeneralSettings
            {
                startBot = bot.StartBot,
                useReturnScroll = bot.UseReturnScroll,
                hideClient = bot.HideOnStartClient,
                autoLogin = bot.EnableAutomatedLogin,
                stayConnected = bot.StayConnected,
                trayMinimized = bot.TrayWhenMinimize,
                loginDelayEnabled = bot.EnableLoginDelay,
                waitAfterDcEnabled = bot.EnableWaitAfterDC,
                autoSelect = bot.CharacterAutoSelect,
                autoSelectFirst = bot.CharacterAutoSelectFirst,
                autoSelectHigher = bot.CharacterAutoSelectHigher,
                hidePending = bot.AutoHidePendingWindow,
                queueLogs = bot.PendingEnableQueueLogs,
                queueNotification = bot.EnableQueueNotification,
                staticCaptchaEnabled = bot.EnableStaticCaptcha,
                loginDelay = bot.LoginDelay,
                waitAfterDc = bot.WaitAfterDC,
                queueLeft = bot.QueueLeft,
                silkroadPath = path,
                clientType = (int)bot.ClientType,
                clientRunning = state.ClientRunning,
                clientless = state.Clientless,
                clientVisible = state.ClientVisible,
                pending = state.Pending,
                pathValid = !string.IsNullOrWhiteSpace(path) && File.Exists(path),
                version = FormatVersion(),
                lastActionError = GeneralBridge.LastActionError
            };
        }

        private static string FormatVersion()
        {
            var version = Game.ReferenceManager?.VersionInfo?.Version ?? 0;
            return version > 0 ? "v" + ((1000f + version) / 1000f).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) : "Unknown";
        }

        private static BridgeStatus BuildStatus()
        {
            var player = Game.Player;
            return new BridgeStatus
            {
                profile = ProfileManager.SelectedProfile,
                pid = System.Diagnostics.Process.GetCurrentProcess().Id,
                character = player?.Name ?? "",
                online = player != null && Game.Ready,
                botRunning = Kernel.Bot?.Running ?? false,
                botbase = Kernel.Bot?.Botbase?.Name ?? "",
                hp = player?.Health ?? 0,
                hpMax = player?.MaximumHealth ?? 0,
                mp = player?.Mana ?? 0,
                mpMax = player?.MaximumMana ?? 0,
                level = player?.Level ?? 0,
                gold = player?.Gold ?? 0,
                server = Game.JoinedServer ?? "",
                ready = Game.Ready,
                version = FormatVersion(),
                protocolVersion = BridgeProtocol.CurrentVersion,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
        }

        public void Stop()
        {
            if (!IsRunning)
                return;
            IsRunning = false;
            BridgeConfig.SetRunning(false);
            try { _cts?.Cancel(); } catch { }
            try { _listener?.Stop(); } catch { }
            BridgeConfig.RemovePortFile();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
            _cts?.Dispose();
        }
    }
}
