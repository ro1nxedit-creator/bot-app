using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RSBot.Core;
using RSBot.Core.Bridge;
using RSBot.Core.Objects;
using Action = System.Action;
using RSBot.Core.Objects.Party;
using RSBot.Core.PlayerConfigProfile;
using RSBot.Party.Bundle.PartyMatching.Objects;
using PartyBridgeSettings = RSBot.Core.Bridge.PartySettings;
using SkillInfo = RSBot.Core.Objects.Skill.SkillInfo;

namespace RSBot.Party;

internal static class PartyBridgeIntegration
{
    private static SynchronizationContext _uiContext;
    private static PartyMatchingEntryInfo[] _matchingEntries = Array.Empty<PartyMatchingEntryInfo>();
    private static int _matchingRequestVersion;
    private static int _matchingBusy;

    public static void Register()
    {
        _uiContext = SynchronizationContext.Current;
        PartyBridge.GetState = BuildState;
        PartyBridge.SetOption = SetOption;
        PartyBridge.SetNumber = SetNumber;
        PartyBridge.SetText = SetText;
        PartyBridge.SetList = SetList;
        PartyBridge.SetBuffMember = SetBuffMember;
        PartyBridge.RunAction = RunAction;
        PartyBridge.LastActionError = null;
        PartyBridge.LastActionMessage = null;
        Core.Event.EventManager.SubscribeEvent("OnAgentServerDisconnected", new Action(HandleDisconnected));
        Core.Event.EventManager.SubscribeEvent("OnLoadCharacter", new Action(HandleDisconnected));
    }

    private static void HandleDisconnected()
    {
        RunOnUi(() =>
        {
            Interlocked.Increment(ref _matchingRequestVersion);
            _matchingEntries = Array.Empty<PartyMatchingEntryInfo>();
            Interlocked.Exchange(ref _matchingBusy, 0);
        });
    }

    private static PartyBridgeSettings BuildState()
    {
        PartyBridgeSettings state = null;
        RunOnUi(() => state = BuildStateCore());
        return state;
    }

    private static PartyBridgeSettings BuildStateCore()
    {
        var defaults = new PartyConfig();
        var state = new PartyBridgeSettings
        {
            profileLoaded = HasActiveCharacterConfig(),
            playerReady = Game.Player != null && Game.Ready,
            botRunning = Kernel.Bot?.Running ?? false,
            members = Array.Empty<PartyMemberInfo>(),
            matchingEntries = _matchingEntries,
            matchingBusy = Volatile.Read(ref _matchingBusy) != 0,
            buffGroups = Array.Empty<string>(),
            autoPartyList = Array.Empty<string>(),
            commandAllowedPlayers = Array.Empty<string>(),
            buffMembers = Array.Empty<PartyBuffMemberInfo>(),
            buffSkills = Array.Empty<PartyBuffSkillInfo>(),
            allowInvitations = defaults.AllowInvitations,
            acceptAll = defaults.AcceptAll,
            acceptFromListOnly = defaults.AcceptFromListOnly,
            acceptIfBotStopped = defaults.AcceptIfBotStopped,
            acceptOnlyAtTrainingPlace = defaults.AcceptOnlyAtTrainingPlace,
            inviteAll = defaults.InviteAll,
            inviteFromListOnly = defaults.InviteFromListOnly,
            expAutoShare = defaults.ExpAutoShare,
            itemAutoShare = defaults.ItemAutoShare,
            autoJoinByName = defaults.AutoJoinByName,
            autoJoinTargetName = defaults.AutoJoinTargetName,
            autoJoinByTitle = defaults.AutoJoinByTitle,
            autoJoinTargetTitle = defaults.AutoJoinTargetTitle,
            alwaysFollowPartyMaster = defaults.AlwaysFollowPartyMaster,
            leaveIfMasterNotPresent = defaults.LeaveIfMasterNotPresent,
            masterCharacterName = defaults.MasterCharacterName,
            listenCommandsFromMaster = defaults.ListenCommandsFromMaster,
            listenCommandsOnlyFromList = defaults.ListenCommandsOnlyFromList,
            purpose = (int)defaults.Matching.Purpose,
            matchingTitle = defaults.Matching.Title,
            autoReform = defaults.Matching.AutoReform,
            autoAccept = defaults.Matching.AutoAccept,
            levelFrom = defaults.Matching.LevelFrom,
            levelTo = defaults.Matching.LevelTo,
            selectedBuffGroup = defaults.Buffing.SelectedGroup,
            hideLowerSkills = defaults.Buffing.HideLowerSkills,
            lastActionError = PartyBridge.LastActionError,
            lastActionMessage = PartyBridge.LastActionMessage
        };

        var party = Game.Party;
        var members = party?.Members;
        PartyMember[] roster = null;
        if (members != null)
            lock (members)
                roster = members.ToArray();

        state.isInParty = roster is { Length: > 0 };
        state.isLeader = state.playerReady && state.isInParty && string.Equals(party.Leader?.Name, Game.Player.Name, StringComparison.Ordinal);
        state.canInvite = party != null && state.playerReady && party.CanInvite;
        state.hasMatchingEntry = Bundle.Container.PartyMatching?.HasMatchingEntry == true;
        state.matchingEntryId = Bundle.Container.PartyMatching?.Id ?? 0;
        state.leaderName = state.isInParty ? party.Leader?.Name ?? string.Empty : string.Empty;
        if (state.isInParty && party.Settings != null)
        {
            state.currentAllowInvitations = party.Settings.AllowInvitation;
            state.currentExpAutoShare = party.Settings.ExperienceAutoShare;
            state.currentItemAutoShare = party.Settings.ItemAutoShare;
        }

        if (roster != null)
        {
            state.members = roster.Select(member =>
            {
                var mastery1 = Game.ReferenceManager.GetRefSkillMastery(member.MasteryId1);
                var mastery2 = Game.ReferenceManager.GetRefSkillMastery(member.MasteryId2);
                var masteryNames = mastery1?.Name ?? "None";
                if (mastery2 != null)
                    masteryNames += ", " + mastery2.Name;
                return new PartyMemberInfo
                {
                    memberId = member.MemberId,
                    name = member.Name,
                    spawned = member.Player != null,
                    level = member.Level,
                    guild = member.Guild ?? string.Empty,
                    masteries = masteryNames,
                    location = member.Position.Equals(default(Position))
                        ? string.Empty
                        : Game.ReferenceManager.GetTranslation(member.Position.Region.ToString()),
                    isLeader = member.MemberId == party.Leader?.MemberId
                };
            }).ToArray();
        }

        if (!HasActiveCharacterConfig())
            return state;

        var config = PlayerConfig.Profile.Party;
        state.allowInvitations = config.AllowInvitations;
        state.acceptAll = config.AcceptAll;
        state.acceptFromListOnly = config.AcceptFromListOnly;
        state.acceptIfBotStopped = config.AcceptIfBotStopped;
        state.acceptOnlyAtTrainingPlace = config.AcceptOnlyAtTrainingPlace;
        state.inviteAll = config.InviteAll;
        state.inviteFromListOnly = config.InviteFromListOnly;
        state.autoPartyList = config.AutoPartyList.ToArray();
        state.expAutoShare = config.ExpAutoShare;
        state.itemAutoShare = config.ItemAutoShare;
        state.autoJoinByName = config.AutoJoinByName;
        state.autoJoinTargetName = config.AutoJoinTargetName;
        state.autoJoinByTitle = config.AutoJoinByTitle;
        state.autoJoinTargetTitle = config.AutoJoinTargetTitle;
        state.alwaysFollowPartyMaster = config.AlwaysFollowPartyMaster;
        state.leaveIfMasterNotPresent = config.LeaveIfMasterNotPresent;
        state.masterCharacterName = config.MasterCharacterName;
        state.listenCommandsFromMaster = config.ListenCommandsFromMaster;
        state.listenCommandsOnlyFromList = config.ListenCommandsOnlyFromList;
        state.commandAllowedPlayers = config.CommandAllowedPlayers.ToArray();
        state.purpose = (int)config.Matching.Purpose;
        state.matchingTitle = config.Matching.Title;
        state.autoReform = config.Matching.AutoReform;
        state.autoAccept = config.Matching.AutoAccept;
        state.levelFrom = config.Matching.LevelFrom;
        state.levelTo = config.Matching.LevelTo;
        state.buffGroups = config.Buffing.Groups.ToArray();
        state.selectedBuffGroup = config.Buffing.SelectedGroup;
        state.hideLowerSkills = config.Buffing.HideLowerSkills;
        state.buffMembers = ReadBuffMembers(config.Buffing.Members).Select(member => new PartyBuffMemberInfo
        {
            name = member.Name,
            group = member.Group,
            buffs = member.Buffs.ToArray()
        }).ToArray();

        if (Game.Player != null)
            state.buffSkills = BuildBuffSkills(state);

        return state;
    }

    private static PartyBuffSkillInfo[] BuildBuffSkills(PartyBridgeSettings state)
    {
        var additionalGroups = new[]
        {
            "SKILL_EU_BARD_SPEEDUPA_MSPEED_A", "SKILL_EU_BARD_SPEEDUPA_MSPEED_B",
            "SKILL_EU_CLERIC_SAINTA_ABNORMAL_B", "SKILL_EU_CLERIC_SAINTA_ABNORMAL_B_1"
        };
        var skills = (Game.Player.Skills?.KnownSkills ?? new List<SkillInfo>())
            .Where(skill => skill?.Record != null && skill.Enabled && !skill.IsPassive
                && !skill.Record.TargetEtc_SelectDeadBody
                && (skill.Record.TargetGroup_Party || additionalGroups.Contains(skill.Record.Basic_Group)))
            .Where(skill => !state.hideLowerSkills || !IsLowLevel(skill));

        return skills.Select(skill =>
        {
            var paramIndex = skill.Record.Params.FindIndex(value => value == 1819175795);
            var limit = paramIndex >= 0 && paramIndex + 3 < skill.Record.Params.Count ? skill.Record.Params[paramIndex + 3] : 0;
            var assigned = state.buffMembers
                .Where(member => string.Equals(member.group, state.selectedBuffGroup, StringComparison.OrdinalIgnoreCase))
                .Sum(member => member.buffs.Count(id => id == skill.Id));
            var mastery = Game.ReferenceManager.GetRefSkillMastery((uint)skill.Record.ReqCommon_Mastery1);
            return new PartyBuffSkillInfo
            {
                id = skill.Id,
                name = skill.Record.GetRealName(),
                level = skill.Record.Basic_Level,
                group = mastery?.Name ?? skill.Record.ReqCommon_Mastery1.ToString(),
                masteryId = skill.Record.ReqCommon_Mastery1,
                limit = limit,
                remaining = limit == 0 ? int.MaxValue : Math.Max(0, limit - assigned)
            };
        }).OrderBy(skill => skill.group).ThenBy(skill => skill.name).ToArray();
    }

    private static bool IsLowLevel(SkillInfo skill)
    {
        try { return skill.IsLowLevel(); }
        catch { return false; }
    }

    private static string SetOption(string name, bool value)
    {
        if (!PartyBridgeContract.IsOption(name))
            return "Unknown Party option: " + name;
        return Mutate(config =>
        {
            switch (name)
            {
                case "allowInvitations": config.AllowInvitations = value; break;
                case "acceptAll": config.AcceptAll = value; break;
                case "acceptFromListOnly": config.AcceptFromListOnly = value; break;
                case "acceptIfBotStopped": config.AcceptIfBotStopped = value; break;
                case "acceptOnlyAtTrainingPlace": config.AcceptOnlyAtTrainingPlace = value; break;
                case "inviteAll": config.InviteAll = value; break;
                case "inviteFromListOnly": config.InviteFromListOnly = value; break;
                case "expAutoShare": config.ExpAutoShare = value; break;
                case "itemAutoShare": config.ItemAutoShare = value; break;
                case "autoJoinByName": config.AutoJoinByName = value; break;
                case "autoJoinByTitle": config.AutoJoinByTitle = value; break;
                case "alwaysFollowPartyMaster": config.AlwaysFollowPartyMaster = value; break;
                case "leaveIfMasterNotPresent": config.LeaveIfMasterNotPresent = value; break;
                case "listenCommandsFromMaster": config.ListenCommandsFromMaster = value; break;
                case "listenCommandsOnlyFromList": config.ListenCommandsOnlyFromList = value; break;
                case "autoReform": config.Matching.AutoReform = value; break;
                case "autoAccept": config.Matching.AutoAccept = value; break;
                case "hideLowerSkills": config.Buffing.HideLowerSkills = value; break;
            }
        });
    }

    private static string SetNumber(string name, decimal value)
    {
        var error = PartyBridgeContract.ValidateNumber(name, value);
        if (error != null)
            return error;
        return Mutate(config =>
        {
            switch (name)
            {
                case "levelFrom":
                    error = PartyBridgeContract.ValidateLevels((int)value, config.Matching.LevelTo);
                    if (error != null) throw new ArgumentException(error);
                    config.Matching.LevelFrom = (byte)value;
                    break;
                case "levelTo":
                    error = PartyBridgeContract.ValidateLevels(config.Matching.LevelFrom, (int)value);
                    if (error != null) throw new ArgumentException(error);
                    config.Matching.LevelTo = (byte)value;
                    break;
                case "purpose":
                    if (!Enum.IsDefined(typeof(PartyPurpose), (byte)value))
                        throw new ArgumentException("Unknown party purpose.");
                    config.Matching.Purpose = (PartyPurpose)(byte)value;
                    break;
            }
        });
    }

    private static string SetText(string name, string value)
    {
        var error = PartyBridgeContract.ValidateText(name, value);
        if (error != null)
            return error;
        return Mutate(config =>
        {
            value = value.Trim();
            switch (name)
            {
                case "masterCharacterName": config.MasterCharacterName = value; break;
                case "autoJoinTargetName": config.AutoJoinTargetName = value; break;
                case "autoJoinTargetTitle": config.AutoJoinTargetTitle = value; break;
                case "matchingTitle": config.Matching.Title = value; break;
                case "selectedBuffGroup":
                    if (!config.Buffing.Groups.Contains(value, StringComparer.OrdinalIgnoreCase))
                        throw new ArgumentException("Select an existing buffing group.");
                    config.Buffing.SelectedGroup = config.Buffing.Groups.First(group => string.Equals(group, value, StringComparison.OrdinalIgnoreCase));
                    break;
            }
        });
    }

    private static string SetList(string name, string[] values)
    {
        var error = PartyBridgeContract.ValidateList(name, values);
        if (error != null)
            return error;
        return Mutate(config =>
        {
            switch (name)
            {
                case "autoPartyList":
                    config.AutoPartyList.Clear();
                    config.AutoPartyList.AddRange(values.Select(value => value.Trim()));
                    break;
                case "commandAllowedPlayers":
                    config.CommandAllowedPlayers.Clear();
                    config.CommandAllowedPlayers.AddRange(values.Select(value => value.Trim()));
                    break;
                case "buffGroups":
                    var existingMembers = ReadBuffMembers(config.Buffing.Members, strict: true);
                    config.Buffing.Groups.Clear();
                    config.Buffing.Groups.AddRange(values.Select(value => value.Trim()));
                    var selected = config.Buffing.Groups.FirstOrDefault(group => string.Equals(group, config.Buffing.SelectedGroup, StringComparison.OrdinalIgnoreCase));
                    config.Buffing.SelectedGroup = selected ?? "Default";
                    var retainedMembers = existingMembers
                        .Where(member => config.Buffing.Groups.Contains(member.Group, StringComparer.OrdinalIgnoreCase)).ToList();
                    foreach (var member in retainedMembers)
                        member.Group = config.Buffing.Groups.First(group => string.Equals(group, member.Group, StringComparison.OrdinalIgnoreCase));
                    SaveBuffMembers(config.Buffing, retainedMembers);
                    break;
            }
        }, notifyBuffChanged: name == "buffGroups");
    }

    private static string SetBuffMember(string memberName, string group, uint[] skillIds)
    {
        var error = PartyBridgeContract.ValidateName(memberName, true);
        if (error != null)
            return error;
        if (skillIds != null && (skillIds.Length > 512 || skillIds.Any(id => id == 0) || skillIds.Distinct().Count() != skillIds.Length))
            return "Buff selections must contain unique, non-zero skill IDs (maximum 512).";
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Party config is loaded.";
        if (skillIds != null && (Game.Player == null || !Game.Ready))
            return "Connect a character before assigning party buffs.";

        return Mutate(config =>
        {
            if (!config.Buffing.Groups.Contains(group, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException("Select an existing buffing group.");
            var members = ReadBuffMembers(config.Buffing.Members, strict: true);
            members.RemoveAll(member => string.Equals(member.Name, memberName.Trim(), StringComparison.OrdinalIgnoreCase)
                && string.Equals(member.Group, group, StringComparison.OrdinalIgnoreCase));
            if (skillIds != null)
            {
                var available = new HashSet<uint>((Game.Player.Skills?.KnownSkills ?? new List<SkillInfo>())
                    .Where(skill => skill?.Record != null && skill.Enabled && !skill.IsPassive
                        && !skill.Record.TargetEtc_SelectDeadBody
                        && (skill.Record.TargetGroup_Party || IsAdditionalBuff(skill.Record.Basic_Group)))
                    .Select(skill => skill.Id));
                if (skillIds.Any(id => !available.Contains(id)))
                    throw new ArgumentException("One or more selected party buffs are not available to this character.");
                var actualGroup = config.Buffing.Groups.First(item => string.Equals(item, group, StringComparison.OrdinalIgnoreCase));
                members.Add(new BuffingPartyMember { Name = memberName.Trim(), Group = actualGroup, Buffs = skillIds.ToList() });
            }
            SaveBuffMembers(config.Buffing, members);
        }, notifyBuffChanged: true);
    }

    private static bool IsAdditionalBuff(string group) => group is
        "SKILL_EU_BARD_SPEEDUPA_MSPEED_A" or "SKILL_EU_BARD_SPEEDUPA_MSPEED_B" or
        "SKILL_EU_CLERIC_SAINTA_ABNORMAL_B" or "SKILL_EU_CLERIC_SAINTA_ABNORMAL_B_1";

    private static string RunAction(string action, uint targetId)
    {
        if (action == "refresh")
        {
            RefreshOriginalView();
            PartyBridge.LastActionError = null;
            PartyBridge.LastActionMessage = "Party refreshed.";
            return null;
        }
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Party config is loaded.";
        if (Game.Player == null || !Game.Ready)
            return "Connect a character before using Party actions.";

        if (action == "leave")
        {
            if (!Game.Party.IsInParty)
                return "This character is not in a party.";
            Game.Party.Leave();
        }
        else if (action == "banish")
        {
            if (!Game.Party.IsLeader)
                return "Only the party leader can banish members.";
            var member = Game.Party.GetMemberById(targetId);
            if (member == null)
                return "That party member is no longer available.";
            member.Banish();
        }
        else if (action == "createMatching" || action == "changeMatching" || action == "deleteMatching")
        {
            var matching = Bundle.Container.PartyMatching;
            if (action == "createMatching")
            {
                if (Game.Party.IsInParty || matching.HasMatchingEntry)
                    return "Leave the party and remove the current matching entry before creating a new one.";
                if (matching.Create())
                    PartyBridge.LastActionMessage = "Party matching entry created.";
                else
                    return "The server did not confirm the new party matching entry.";
            }
            else if (action == "changeMatching")
            {
                if (!matching.HasMatchingEntry)
                    return "There is no party matching entry to change.";
                if (matching.Change())
                    PartyBridge.LastActionMessage = "Party matching entry changed.";
                else
                    return "The server did not confirm the matching change.";
            }
            else
            {
                if (!matching.HasMatchingEntry)
                    return "There is no party matching entry to delete.";
                PartyManager.DeletePartyMatchingEntry();
                PartyBridge.LastActionMessage = "Party matching entry deletion requested.";
            }
        }
        else if (action == "joinMatching")
        {
            if (targetId == 0)
                return "Select a party matching entry to join.";
            if (Game.Party.IsInParty || Bundle.Container.PartyMatching.HasMatchingEntry)
                return "Leave the current party and matching entry before joining another party.";
            var expectedPlayer = Game.Player;
            Task.Run(() =>
            {
                try
                {
                    if (!HasActiveCharacterConfig() || !ReferenceEquals(Game.Player, expectedPlayer))
                        return;
                    if (Bundle.Container.PartyMatching.Join(targetId))
                    {
                        PartyBridge.LastActionError = null;
                        PartyBridge.LastActionMessage = "Joined party matching entry " + targetId + ".";
                    }
                    else
                    {
                        PartyBridge.LastActionError = "The party invitation was not accepted.";
                    }
                }
                catch (Exception ex) { PartyBridge.LastActionError = ex.Message; }
            });
        }
        else if (action == "refreshMatching")
        {
            if (Interlocked.CompareExchange(ref _matchingBusy, 1, 0) != 0)
                return "A party matching refresh is already running.";
            var version = Interlocked.Increment(ref _matchingRequestVersion);
            var expectedPlayer = Game.Player;
            _ = Task.Run(() =>
            {
                try
                {
                    var entries = new List<PartyMatchingEntryInfo>();
                    for (byte page = 0; page < 255; page++)
                    {
                        if (version != Volatile.Read(ref _matchingRequestVersion) || !HasActiveCharacterConfig() || !ReferenceEquals(Game.Player, expectedPlayer))
                            return;
                        var result = Bundle.Container.PartyMatching.RequestPartyList(page, allowFallback: true, retryRejectedPage: true);
                        if (result == null)
                            break;
                        entries.AddRange(result.Parties.Select(entry => new PartyMatchingEntryInfo
                        {
                            id = entry.Id,
                            race = entry.Race.ToString(),
                            leader = entry.Leader,
                            title = entry.Title,
                            purpose = entry.Purpose.ToString(),
                            memberCount = entry.MemberCount,
                            maxMember = entry.Settings.MaxMember,
                            levelFrom = entry.MinLevel,
                            levelTo = entry.MaxLevel
                        }));
                        if (result.Page + 1 >= result.PageCount)
                            break;
                    }
                    RunOnUi(() =>
                    {
                        if (version != _matchingRequestVersion || !HasActiveCharacterConfig() || !ReferenceEquals(Game.Player, expectedPlayer))
                            return;
                        _matchingEntries = entries.DistinctBy(entry => entry.id).ToArray();
                        PartyBridge.LastActionError = null;
                        PartyBridge.LastActionMessage = "Party matching list refreshed.";
                    });
                }
                catch (Exception ex)
                {
                    RunOnUi(() =>
                    {
                        if (version == _matchingRequestVersion)
                            PartyBridge.LastActionError = "Could not refresh party matching: " + ex.Message;
                    });
                }
                finally
                {
                    RunOnUi(() =>
                    {
                        if (version == _matchingRequestVersion)
                            Interlocked.Exchange(ref _matchingBusy, 0);
                    });
                }
            });
        }
        else
        {
            return "Unknown Party action: " + action;
        }

        PartyBridge.LastActionError = null;
        RefreshOriginalView();
        return null;
    }

    private static List<BuffingPartyMember> ReadBuffMembers(string serialized, bool strict = false)
    {
        var members = new List<BuffingPartyMember>();
        if (string.IsNullOrWhiteSpace(serialized))
            return members;
        foreach (var item in serialized.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            try { members.Add(new BuffingPartyMember(item)); }
            catch (InvalidOperationException)
            {
                if (strict) throw new InvalidOperationException("Existing party buff data is malformed; fix it in Original bot before editing.");
            }
        }
        return members;
    }

    private static void SaveBuffMembers(PartyBuffingConfig config, List<BuffingPartyMember> members)
    {
        config.Members = string.Concat(members.Select(member => member.Serialize()));
    }

    private static bool HasActiveCharacterConfig() =>
        PlayerConfig.IsLoaded && Game.Ready && Game.Player != null &&
        string.Equals(PlayerConfig.LoadedCharacter, Game.Player.Name, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(PlayerConfig.LoadedServer, Game.JoinedServer, StringComparison.OrdinalIgnoreCase);

    private static string Mutate(Action<PartyConfig> action, bool notifyBuffChanged = false)
    {
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Party config is loaded.";
        try
        {
            RunOnUi(() =>
            {
                if (!HasActiveCharacterConfig())
                    throw new InvalidOperationException("Character changed or disconnected; reconnect and try again.");
                action(PlayerConfig.Profile.Party);
                PlayerConfig.Save();
                if (notifyBuffChanged)
                    Core.Event.EventManager.FireEvent("OnPartyBuffSettingsChanged");
                Bundle.Container.Refresh();
            });
            PartyBridge.LastActionError = null;
            PartyBridge.LastActionMessage = null;
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            PartyBridge.LastActionError = ex.Message;
            PartyBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static void RefreshOriginalView()
    {
        var refresh = PartyBridge.RefreshView;
        if (refresh != null)
            RunOnUi(refresh);
    }

    private static void RunOnUi(Action action)
    {
        if (_uiContext == null || ReferenceEquals(_uiContext, SynchronizationContext.Current))
        {
            action();
            return;
        }
        Exception error = null;
        _uiContext.Send(_ =>
        {
            try { action(); }
            catch (Exception ex) { error = ex; }
        }, null);
        if (error != null)
            throw error;
    }
}
