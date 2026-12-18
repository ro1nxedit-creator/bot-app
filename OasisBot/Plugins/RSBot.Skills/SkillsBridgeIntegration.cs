using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;
using System.Threading;
using RSBot.Core;
using RSBot.Core.Bridge;
using RSBot.Core.Components;
using RSBot.Core.Event;
using RSBot.Core.Objects;
using RSBot.Core.Objects.Party;
using RSBot.Core.Objects.Skill;
using RSBot.Core.PlayerConfigProfile;
using SkillInfo = RSBot.Core.Objects.Skill.SkillInfo;
using BridgeSkillInfo = RSBot.Core.Bridge.SkillInfo;

namespace RSBot.Skills;

internal static class SkillsBridgeIntegration
{
    private static SynchronizationContext _uiContext;
    private static readonly object IconLock = new();
    private static readonly Dictionary<string, string> IconCache = new(StringComparer.OrdinalIgnoreCase);

    public static void Register()
    {
        _uiContext = SynchronizationContext.Current;
        SkillsBridge.GetState = BuildState;
        SkillsBridge.SetOption = SetOption;
        SkillsBridge.SetNumber = SetNumber;
        SkillsBridge.SetSkill = SetSkill;
        SkillsBridge.SetList = SetList;
        SkillsBridge.RunAction = RunAction;
        SkillsBridge.GetIcons = GetIcons;
        SkillsBridge.LastActionError = null;
        SkillsBridge.LastActionMessage = null;
    }

    private static SkillsSettings BuildState()
    {
        SkillsSettings state = null;
        RunOnUi(() => state = BuildStateCore());
        return state;
    }

    private static SkillsSettings BuildStateCore()
    {
        var state = new SkillsSettings
        {
            profileLoaded = HasActiveCharacterConfig(),
            playerReady = Game.Player != null && Game.Ready,
            botRunning = Kernel.Bot?.Running ?? false,
            knownSkills = Array.Empty<BridgeSkillInfo>(),
            attackLists = SkillsBridgeContract.AttackRarities.Select(item => new SkillListInfo
            {
                rarityIndex = item.Index,
                label = item.Label,
                skillIds = Array.Empty<uint>()
            }).ToArray(),
            buffs = Array.Empty<uint>(),
            imbueSkills = Array.Empty<SkillChoice>(),
            resurrectionSkills = Array.Empty<SkillChoice>(),
            teleportSkills = Array.Empty<SkillChoice>(),
            masteries = Array.Empty<MasteryChoice>(),
            partyMembers = Array.Empty<PartyMemberInfo>(),
            activeBuffs = Array.Empty<ActiveBuffInfo>(),
            selectedMastery = string.Empty,
            resDelaySeconds = SkillConfig.DefaultResDelaySeconds,
            resRadius = SkillConfig.DefaultResRadius,
            lastActionError = SkillsBridge.LastActionError,
            lastActionMessage = SkillsBridge.LastActionMessage
        };

        if (!HasActiveCharacterConfig())
            return state;

        var config = PlayerConfig.Profile.Skills;
        state.useSkillsInOrder = config.UseSkillsInOrder;
        state.useDefaultAttack = config.UseDefaultAttack;
        state.doNotAttack = config.DoNotAttack;
        state.castBuffsBetweenAttacks = config.CastBuffsBetweenAttacks;
        state.castBuffsDuringWalkBack = config.CastBuffsDuringWalkBack;
        state.castBuffsInTowns = config.CastBuffsInTowns;
        state.useTeleportSkill = config.UseTeleportSkill;
        state.warlockMode = config.WarlockMode;
        state.acceptResurrection = config.AcceptResurrection;
        state.resurrectPartyMembers = config.ResurrectPartyMembers;
        state.resDelaySeconds = config.ResDelaySeconds ?? SkillConfig.DefaultResDelaySeconds;
        state.resRadius = config.ResRadius ?? SkillConfig.DefaultResRadius;
        state.autoLearnMastery = config.AutoLearnMastery;
        state.learnMasteryWhenBotStopped = config.LearnMasteryWhenBotStopped;
        state.masteryGap = config.MasteryGap;
        state.showAttacks = config.ShowAttacks;
        state.showBuffs = config.ShowBuffs;
        state.hideLowerLevelSkills = config.HideLowerLevelSkills;
        state.imbueSkillId = config.ImbueSkillId;
        state.resurrectionSkillId = config.ResurrectionSkillId;
        state.teleportSkillId = config.TeleportSkillId;
        state.selectedMastery = config.SelectedMastery ?? string.Empty;
        state.buffs = config.BuffSkills?.ToArray() ?? Array.Empty<uint>();

        foreach (var definition in SkillsBridgeContract.AttackRarities)
        {
            if (config.AttackSkillsByRarity != null && config.AttackSkillsByRarity.TryGetValue(definition.Index, out var ids))
                state.attackLists[definition.Index].skillIds = ids?.ToArray() ?? Array.Empty<uint>();
        }

        if (Game.Player == null)
            return state;

        var known = BuildKnownSkills();
        state.knownSkills = known;
        state.imbueSkills = Game.Player.Skills.KnownSkills
            .Where(skill => skill.Record != null && skill.IsImbue && skill.Enabled)
            .Select(ToChoice)
            .ToArray();
        state.resurrectionSkills = Game.Player.Skills.KnownSkills
            .Where(skill => skill.Record != null && IsResurrectionSkill(skill) && !IsLowLevel(skill))
            .Select(ToChoice)
            .ToArray();
        state.teleportSkills = Game.Player.Skills.KnownSkills
            .Where(skill => skill.Record != null && IsTeleportSkill(skill))
            .Select(ToChoice)
            .ToArray();
        state.masteries = Game.Player.Skills.Masteries.Select(mastery => new MasteryChoice
        {
            id = mastery.Id,
            nameCode = mastery.Record.NameCode,
            name = mastery.Record.Name,
            level = mastery.Level
        }).ToArray();
        state.partyMembers = (Game.Party?.Members ?? new List<PartyMember>())
            .Where(member => member != null)
            .Select(member => new PartyMemberInfo
            {
                memberId = member.MemberId,
                name = member.Name,
                spawned = member.Player != null
            }).ToArray();

        var active = new List<ActiveBuffInfo>();
        foreach (var buff in Game.Player.State.ActiveBuffs)
        {
            if (buff.Record == null)
                continue;
            active.Add(new ActiveBuffInfo
            {
                id = buff.Id,
                name = buff.Record.GetRealName(),
                level = buff.Record.Basic_Level,
                iconKey = "skill:" + buff.Id
            });
        }
        foreach (var perk in Game.Player.State.ActiveItemPerks.Values)
        {
            if (perk?.Item == null)
                continue;
            active.Add(new ActiveBuffInfo
            {
                id = perk.ItemId,
                name = perk.Item.GetRealName(),
                level = 0,
                iconKey = "perk:" + perk.ItemId
            });
        }
        state.activeBuffs = active.ToArray();
        return state;
    }

    private static BridgeSkillInfo[] BuildKnownSkills()
    {
        var result = new Dictionary<uint, BridgeSkillInfo>();
        Game.Player.TryGetAbilitySkills(out var abilities);
        foreach (var skill in abilities)
            AddKnownSkill(result, skill, "Ability", false);

        foreach (var skill in Game.Player.Skills.KnownSkills)
        {
            if (skill.Record == null || !skill.Enabled || skill.IsPassive || skill.IsImbue || skill.Record.ReqCommon_Mastery1 == 1000)
                continue;
            var mastery = Game.Player.Skills.GetMasteryInfoById((uint)skill.Record.ReqCommon_Mastery1);
            var group = mastery != null
                ? Game.ReferenceManager.GetTranslation(mastery.Record.NameCode)
                : "Skills";
            AddKnownSkill(result, skill, group);
        }

        return result.Values.ToArray();
    }

    private static void AddKnownSkill(Dictionary<uint, BridgeSkillInfo> result, SkillInfo skill, string group, bool checkLowLevel = true)
    {
        if (skill?.Record == null || skill.IsPassive)
            return;
        result[skill.Id] = new BridgeSkillInfo
        {
            id = skill.Id,
            name = skill.Record.GetRealName(),
            level = skill.Record.Basic_Level,
            group = group,
            masteryId = skill.Record.ReqCommon_Mastery1,
            isLowLevel = checkLowLevel && IsLowLevel(skill),
            isAttack = skill.IsAttack,
            isPassive = skill.IsPassive,
            isImbue = skill.IsImbue,
            enabled = skill.Enabled,
            canBeCasted = SafeCanBeCasted(skill),
            overlap = skill.Record.Action_Overlap,
            iconKey = "skill:" + skill.Id
        };
    }

    private static SkillChoice ToChoice(SkillInfo skill) => new()
    {
        id = skill.Id,
        name = skill.Record.GetRealName(),
        level = skill.Record.Basic_Level
    };

    private static bool IsResurrectionSkill(SkillInfo skill)
    {
        return (skill.Record.TargetEtc_SelectDeadBody && !skill.Record.TargetGroup_Enemy_M) || skill.Record.GroupID == 659;
    }

    private static bool IsTeleportSkill(SkillInfo skill)
    {
        return SafeCanBeCasted(skill)
            && skill.Record.Action_ActionDuration == 0
            && skill.Record.Params.Count > 2
            && skill.Record.Params[2] == 500;
    }

    private static bool IsLowLevel(SkillInfo skill)
    {
        try { return skill.IsLowLevel(); }
        catch { return false; }
    }

    private static bool SafeCanBeCasted(SkillInfo skill)
    {
        try { return skill.CanBeCasted; }
        catch { return false; }
    }

    private static string SetOption(string name, bool value)
    {
        return MutateSkills(config =>
        {
            switch (name)
            {
                case "useSkillsInOrder": config.UseSkillsInOrder = value; break;
                case "useDefaultAttack": config.UseDefaultAttack = value; break;
                case "doNotAttack": config.DoNotAttack = value; break;
                case "castBuffsBetweenAttacks": config.CastBuffsBetweenAttacks = value; break;
                case "castBuffsDuringWalkBack": config.CastBuffsDuringWalkBack = value; break;
                case "castBuffsInTowns": config.CastBuffsInTowns = value; break;
                case "useTeleportSkill": config.UseTeleportSkill = value; break;
                case "warlockMode": config.WarlockMode = value; break;
                case "acceptResurrection": config.AcceptResurrection = value; break;
                case "resurrectPartyMembers": config.ResurrectPartyMembers = value; break;
                case "autoLearnMastery": config.AutoLearnMastery = value; break;
                case "learnMasteryWhenBotStopped": config.LearnMasteryWhenBotStopped = value; break;
                case "showAttacks": config.ShowAttacks = value; break;
                case "showBuffs": config.ShowBuffs = value; break;
                case "hideLowerLevelSkills": config.HideLowerLevelSkills = value; break;
                default: throw new ArgumentException("Unknown Skills option: " + name);
            }
        });
    }

    private static string SetNumber(string name, decimal value)
    {
        if (decimal.Truncate(value) != value)
            return "Enter a whole number.";

        return MutateSkills(config =>
        {
            switch (name)
            {
                case "resDelaySeconds":
                    if (value < 1 || value > 300) throw new ArgumentOutOfRangeException(nameof(value), "Resurrection delay must be between 1 and 300 seconds.");
                    config.ResDelaySeconds = (ushort)value;
                    break;
                case "resRadius":
                    if (value < 1 || value > 100) throw new ArgumentOutOfRangeException(nameof(value), "Resurrection radius must be between 1 and 100.");
                    config.ResRadius = (ushort)value;
                    break;
                case "masteryGap":
                    if (value < 0 || value > 9) throw new ArgumentOutOfRangeException(nameof(value), "Mastery gap must be between 0 and 9.");
                    config.MasteryGap = (int)value;
                    break;
                default: throw new ArgumentException("Unknown Skills number: " + name);
            }
        });
    }

    private static string SetSkill(string name, uint id)
    {
        if (Game.Player == null)
            return "Connect a character before selecting a skill.";

        return MutateSkills(config =>
        {
            switch (name)
            {
                case "imbue":
                {
                    var skill = id == 0 ? null : Game.Player.Skills.KnownSkills.FirstOrDefault(item => item.Id == id && item.IsImbue && item.Enabled);
                    if (id != 0 && skill == null) throw new ArgumentException("Selected imbue skill is not available.");
                    SkillsManager.SetImbueSkill(skill);
                    break;
                }
                case "resurrection":
                {
                    var skill = id == 0 ? null : Game.Player.Skills.KnownSkills.FirstOrDefault(item => item.Id == id && IsResurrectionSkill(item) && !IsLowLevel(item));
                    if (id != 0 && skill == null) throw new ArgumentException("Selected resurrection skill is not available.");
                    SkillsManager.SetResurrectionSkill(skill);
                    break;
                }
                case "teleport":
                {
                    var skill = id == 0 ? null : Game.Player.Skills.KnownSkills.FirstOrDefault(item => item.Id == id && IsTeleportSkill(item));
                    if (id != 0 && skill == null) throw new ArgumentException("Selected teleport skill is not available.");
                    SkillsManager.SetTeleportSkill(id);
                    break;
                }
                case "mastery":
                {
                    var mastery = id == 0 ? null : Game.Player.Skills.Masteries.FirstOrDefault(item => item.Id == id);
                    if (id != 0 && mastery == null) throw new ArgumentException("Selected mastery is not available.");
                    SkillsManager.SetMasteryToLearn(mastery?.Record.NameCode ?? string.Empty);
                    break;
                }
                default: throw new ArgumentException("Unknown Skills selection: " + name);
            }
        });
    }

    private static string SetList(string name, int rarityIndex, uint[] skillIds)
    {
        if (Game.Player == null)
            return "Connect a character before changing skill lists.";
        if (skillIds == null || skillIds.Length > 100 || skillIds.Any(id => id == 0) || skillIds.Distinct().Count() != skillIds.Length)
            return "Skill list contains invalid or duplicate entries.";

        var ids = skillIds.ToArray();
        return MutateSkills(config =>
        {
            if (string.Equals(name, "attack", StringComparison.OrdinalIgnoreCase))
            {
                if (!SkillsBridgeContract.TryGetAttackRarity(rarityIndex, out _))
                    throw new ArgumentException("Unknown attack rarity.");
                var overlaps = new HashSet<int>();
                foreach (var id in ids)
                {
                    var skill = FindAvailableSkill(id);
                    if (skill == null || !IsAttackCandidate(skill) || skill.IsPassive || skill.IsImbue)
                        throw new ArgumentException("One of the selected attack skills is not available.");
                    if (skill.Record.Action_Overlap != 0 && !overlaps.Add(skill.Record.Action_Overlap))
                        throw new ArgumentException("Attack skills with the same overlap cannot be used together.");
                }
                config.AttackSkillsByRarity ??= new Dictionary<int, List<uint>>();
                config.AttackSkillsByRarity[rarityIndex] = ids.ToList();
                SkillsManager.ApplyAttackSkills();
            }
            else if (string.Equals(name, "buff", StringComparison.OrdinalIgnoreCase))
            {
                var overlaps = new HashSet<int>();
                foreach (var id in ids)
                {
                    var skill = FindAvailableSkill(id);
                    if (skill == null || !IsBuffCandidate(skill) || skill.IsPassive)
                        throw new ArgumentException("One of the selected buff skills is not available.");
                    if (skill.Record.Action_Overlap != 0 && !overlaps.Add(skill.Record.Action_Overlap))
                        throw new ArgumentException("Buff skills with the same overlap cannot be used together.");
                }
                config.BuffSkills = ids.ToList();
                SkillsManager.ApplyBuffSkills();
            }
            else
            {
                throw new ArgumentException("Unknown Skills list: " + name);
            }
        });
    }

    private static SkillInfo FindAvailableSkill(uint id)
    {
        var skill = Game.Player.Skills.GetSkillInfoById(id);
        if (skill != null)
            return skill;
        Game.Player.TryGetAbilitySkills(out var abilities);
        return abilities.FirstOrDefault(item => item.Id == id);
    }

    private static bool IsAttackCandidate(SkillInfo skill)
    {
        return skill.Record != null && (skill.Record.TargetGroup_Enemy_M || skill.IsAttack);
    }

    private static bool IsBuffCandidate(SkillInfo skill)
    {
        return skill.Record != null && !skill.IsAttack && !skill.Record.TargetGroup_Enemy_M;
    }

    private static string RunAction(string action, uint skillId, uint memberId)
    {
        string error = null;
        RunOnUi(() => error = RunActionCore(action, skillId, memberId));
        return error;
    }

    private static string RunActionCore(string action, uint skillId, uint memberId)
    {
        if (action == "refresh")
        {
            RefreshOriginalView();
            SkillsBridge.LastActionError = null;
            SkillsBridge.LastActionMessage = "Skills refreshed.";
            return null;
        }

        if (!HasActiveCharacterConfig())
            return "Connect a character with a matching loaded config before using a skill.";

        var skill = FindAvailableSkill(skillId);
        if (skill == null)
            return "Skill is no longer available. Refresh and try again.";
        if (action == "castSelf")
        {
            if (!IsBuffCandidate(skill) || skill.IsPassive)
                return "Only active buff skills can be used on yourself.";
            skill.Cast(buff: true);
        }
        else if (action == "castParty")
        {
            if (!IsBuffCandidate(skill) || skill.IsPassive)
                return "Only active buff skills can be used on party members.";
            var member = Game.Party?.Members?.FirstOrDefault(item => item.MemberId == memberId);
            if (member?.Player == null)
                return "Party member is not spawned or is no longer in the party.";
            skill.Cast(member.Player.UniqueId, true);
        }
        else
        {
            return "Unknown Skills action: " + action;
        }

        SkillsBridge.LastActionError = null;
        SkillsBridge.LastActionMessage = "Skill request sent: " + skill.Record.GetRealName();
        return null;
    }

    private static Dictionary<string, string> GetIcons(string[] iconKeys)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (iconKeys == null || iconKeys.Length == 0)
            return result;

        RunOnUi(() =>
        {
            foreach (var key in iconKeys.Distinct(StringComparer.OrdinalIgnoreCase).Take(250))
            {
                if (string.IsNullOrWhiteSpace(key))
                    continue;
                result[key] = GetOrCreateIconPng(key);
            }
        });
        return result;
    }

    private static string GetOrCreateIconPng(string key)
    {
        lock (IconLock)
        {
            if (IconCache.TryGetValue(key, out var cached))
                return cached;

            Image source = null;
            try
            {
                if (key.StartsWith("skill:", StringComparison.OrdinalIgnoreCase)
                    && uint.TryParse(key.Substring(6), NumberStyles.None, CultureInfo.InvariantCulture, out var skillId))
                {
                    var skill = Game.Player?.Skills.GetSkillInfoById(skillId);
                    if (skill?.Record != null)
                        source = skill.Record.GetIcon();
                    else
                        source = Game.ReferenceManager?.GetRefSkill(skillId)?.GetIcon();
                }
                else if (key.StartsWith("perk:", StringComparison.OrdinalIgnoreCase)
                    && uint.TryParse(key.Substring(5), NumberStyles.None, CultureInfo.InvariantCulture, out var itemId))
                {
                    source = Game.ReferenceManager?.GetRefItem(itemId)?.GetIcon();
                }
            }
            catch
            {
                source = null;
            }

            var png = EncodeIcon(source);
            IconCache[key] = png;
            return png;
        }
    }

    private static string EncodeIcon(Image source)
    {
        const int size = 32;
        using var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            graphics.SmoothingMode = SmoothingMode.HighQuality;
            graphics.Clear(Color.Transparent);
            if (source != null && source.Width > 0 && source.Height > 0 && HasVisiblePixels(source))
            {
                graphics.DrawImage(source, 0, 0, size, size);
            }
            else
            {
                using var brush = new LinearGradientBrush(new Rectangle(0, 0, size, size), Color.FromArgb(45, 212, 191), Color.FromArgb(56, 189, 248), 45f);
                graphics.FillRectangle(brush, 1, 1, size - 2, size - 2);
                using var pen = new Pen(Color.FromArgb(226, 232, 240), 1);
                graphics.DrawRectangle(pen, 1, 1, size - 2, size - 2);
                using var font = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel);
                using var textBrush = new SolidBrush(Color.White);
                var text = "?";
                var bounds = graphics.MeasureString(text, font);
                graphics.DrawString(text, font, textBrush, (size - bounds.Width) / 2, (size - bounds.Height) / 2);
            }
        }

        using var stream = new System.IO.MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return Convert.ToBase64String(stream.ToArray());
    }

    private static bool HasVisiblePixels(Image source)
    {
        try
        {
            using var bitmap = new Bitmap(source);
            for (int y = 0; y < bitmap.Height; y++)
            {
                for (int x = 0; x < bitmap.Width; x++)
                {
                    if (bitmap.GetPixel(x, y).A != 0)
                        return true;
                }
            }
        }
        catch
        {
            return false;
        }
        return false;
    }

    private static bool HasActiveCharacterConfig() =>
        PlayerConfig.IsLoaded && Game.Ready && Game.Player != null &&
        string.Equals(PlayerConfig.LoadedCharacter, Game.Player.Name, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(PlayerConfig.LoadedServer, Game.JoinedServer, StringComparison.OrdinalIgnoreCase);

    private static string MutateSkills(Action<SkillConfig> action)
    {
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Skills config is loaded.";

        try
        {
            RunOnUi(() =>
            {
                if (!HasActiveCharacterConfig())
                    throw new InvalidOperationException("Character changed or disconnected; reconnect and try again.");
                action(PlayerConfig.Profile.Skills);
                PlayerConfig.Save();
            });
            SkillsBridge.LastActionError = null;
            SkillsBridge.LastActionMessage = null;
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            SkillsBridge.LastActionError = ex.Message;
            SkillsBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static void RefreshOriginalView()
    {
        var refresh = SkillsBridge.RefreshView;
        if (refresh == null)
            return;
        RunOnUi(refresh);
    }

    private static void RunOnUi(System.Action action)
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
