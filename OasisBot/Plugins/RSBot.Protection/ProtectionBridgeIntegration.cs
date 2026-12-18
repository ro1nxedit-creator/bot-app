using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RSBot.Core;
using RSBot.Core.Bridge;
using RSBot.Core.PlayerConfigProfile;
using RSBot.Protection.Components.Player;
using SkillInfo = RSBot.Core.Objects.Skill.SkillInfo;

namespace RSBot.Protection;

internal static class ProtectionBridgeIntegration
{
    private static SynchronizationContext _uiContext;

    public static void Register()
    {
        _uiContext = SynchronizationContext.Current;
        ProtectionBridge.GetState = BuildState;
        ProtectionBridge.SetOption = SetOption;
        ProtectionBridge.SetNumber = SetNumber;
        ProtectionBridge.SetSkill = SetSkill;
        ProtectionBridge.RunAction = RunAction;
        ProtectionBridge.LastActionError = null;
        ProtectionBridge.LastActionMessage = null;
    }

    private static ProtectionSettings BuildState()
    {
        ProtectionSettings state = null;
        RunOnUi(() => state = BuildStateCore());
        return state;
    }

    private static ProtectionSettings BuildStateCore()
    {
        var defaults = new ProtectionConfig();
        var state = new ProtectionSettings
        {
            profileLoaded = HasActiveCharacterConfig(),
            playerReady = Game.Player != null && Game.Ready,
            botRunning = Kernel.Bot?.Running ?? false,
            protectionSkills = Array.Empty<SkillChoice>(),
            statIncreaseRunning = StatPointsHandler.IsRunning,
            useHpPotions = defaults.UseHpPotions,
            minHpPotionPercent = defaults.MinHpPotionPercent,
            minHpPotionsLeft = defaults.MinHpPotionsLeft,
            useMpPotions = defaults.UseMpPotions,
            minMpPotionPercent = defaults.MinMpPotionPercent,
            minMpPotionsLeft = defaults.MinMpPotionsLeft,
            useVigorHp = defaults.UseVigorHp,
            minPlayerHpVigorPercent = defaults.MinPlayerHpVigorPercent,
            useVigorMp = defaults.UseVigorMp,
            minPlayerMpVigorPercent = defaults.MinPlayerMpVigorPercent,
            useUniversalPills = defaults.UseUniversalPills,
            useAbnormalStatePotion = defaults.UseAbnormalStatePotion,
            useSkillHp = defaults.UseSkillHp,
            minSkillHpPercent = defaults.MinSkillHpPercent,
            useSkillMp = defaults.UseSkillMp,
            minSkillMpPercent = defaults.MinSkillMpPercent,
            useBadStatusSkill = defaults.UseBadStatusSkill,
            autoIncreaseStr = defaults.AutoIncreaseStr,
            pointsToStr = defaults.PointsToStr,
            autoIncreaseInt = defaults.AutoIncreaseInt,
            pointsToInt = defaults.PointsToInt,
            usePetHp = defaults.UsePetHp,
            minPetHpPercent = defaults.MinPetHpPercent,
            usePetHgp = defaults.UsePetHgp,
            minPetHgpPercent = defaults.MinPetHgpPercent,
            autoSummonAttackPet = defaults.AutoSummonAttackPet,
            autoReviveAttackPet = defaults.AutoReviveAttackPet,
            returnOnFullPetInventory = defaults.ReturnOnFullPetInventory,
            checkDead = defaults.CheckDead,
            deadTimeoutSeconds = defaults.DeadTimeoutSeconds,
            checkDurability = defaults.CheckDurability,
            checkInventoryFull = defaults.CheckInventoryFull,
            checkNoArrows = defaults.CheckNoArrows,
            checkNoHpPotions = defaults.CheckNoHpPotions,
            checkNoMpPotions = defaults.CheckNoMpPotions,
            checkLevelUp = defaults.CheckLevelUp,
            stopBotOnReturnToTown = defaults.StopBotOnReturnToTown,
            increaseWhenBotStopped = defaults.IncreaseWhenBotStopped,
            checkShardFatigue = defaults.CheckShardFatigue,
            shardFatigueMinToDc = defaults.ShardFatigueMinToDc,
            lastActionError = ProtectionBridge.LastActionError,
            lastActionMessage = ProtectionBridge.LastActionMessage
        };

        if (HasActiveCharacterConfig())
        {
            var config = PlayerConfig.Profile.Protection;
            state.useHpPotions = config.UseHpPotions;
            state.minHpPotionPercent = config.MinHpPotionPercent;
            state.minHpPotionsLeft = config.MinHpPotionsLeft;
            state.useMpPotions = config.UseMpPotions;
            state.minMpPotionPercent = config.MinMpPotionPercent;
            state.minMpPotionsLeft = config.MinMpPotionsLeft;
            state.useVigorHp = config.UseVigorHp;
            state.minPlayerHpVigorPercent = config.MinPlayerHpVigorPercent;
            state.useVigorMp = config.UseVigorMp;
            state.minPlayerMpVigorPercent = config.MinPlayerMpVigorPercent;
            state.useUniversalPills = config.UseUniversalPills;
            state.useAbnormalStatePotion = config.UseAbnormalStatePotion;
            state.useSkillHp = config.UseSkillHp;
            state.minSkillHpPercent = config.MinSkillHpPercent;
            state.hpSkillId = config.HpSkillId ?? 0;
            state.useSkillMp = config.UseSkillMp;
            state.minSkillMpPercent = config.MinSkillMpPercent;
            state.mpSkillId = config.MpSkillId ?? 0;
            state.useBadStatusSkill = config.UseBadStatusSkill;
            state.badStatusSkillId = config.BadStatusSkillId ?? 0;
            state.autoIncreaseStr = config.AutoIncreaseStr;
            state.pointsToStr = config.PointsToStr;
            state.autoIncreaseInt = config.AutoIncreaseInt;
            state.pointsToInt = config.PointsToInt;
            state.usePetHp = config.UsePetHp;
            state.minPetHpPercent = config.MinPetHpPercent;
            state.usePetHgp = config.UsePetHgp;
            state.minPetHgpPercent = config.MinPetHgpPercent;
            state.autoSummonAttackPet = config.AutoSummonAttackPet;
            state.autoReviveAttackPet = config.AutoReviveAttackPet;
            state.returnOnFullPetInventory = config.ReturnOnFullPetInventory;
            state.checkDead = config.CheckDead;
            state.deadTimeoutSeconds = config.DeadTimeoutSeconds;
            state.checkDurability = config.CheckDurability;
            state.checkInventoryFull = config.CheckInventoryFull;
            state.checkNoArrows = config.CheckNoArrows;
            state.checkNoHpPotions = config.CheckNoHpPotions;
            state.checkNoMpPotions = config.CheckNoMpPotions;
            state.checkLevelUp = config.CheckLevelUp;
            state.stopBotOnReturnToTown = config.StopBotOnReturnToTown;
            state.increaseWhenBotStopped = config.IncreaseWhenBotStopped;
            state.checkShardFatigue = config.CheckShardFatigue;
            state.shardFatigueMinToDc = config.ShardFatigueMinToDc;
        }

        if (Game.Player == null)
            return state;

        var player = Game.Player;
        state.playerHp = player.Health;
        state.playerHpMax = player.MaximumHealth;
        state.playerMp = player.Mana;
        state.playerMpMax = player.MaximumMana;
        state.statPoints = player.StatPoints;
        state.growthPetPresent = player.Growth != null;
        state.fellowPetPresent = player.Fellow != null;
        state.protectionSkills = (player.Skills?.KnownSkills ?? new List<SkillInfo>())
            .Where(IsProtectionSkill)
            .Select(skill => new SkillChoice
            {
                id = skill.Id,
                name = skill.Record.GetRealName(),
                level = skill.Record.Basic_Level
            })
            .ToArray();
        return state;
    }

    private static bool IsProtectionSkill(SkillInfo skill)
    {
        return skill?.Record != null
            && skill.Enabled
            && !skill.IsPassive
            && (!skill.Record.Target_Required || skill.Record.TargetGroup_Self);
    }

    private static string SetOption(string name, bool value)
    {
        if (!ProtectionBridgeContract.IsOption(name))
            return "Unknown Protection option: " + name;

        return MutateProtection(config =>
        {
            switch (name)
            {
                case "useHpPotions": config.UseHpPotions = value; break;
                case "useMpPotions": config.UseMpPotions = value; break;
                case "useVigorHp": config.UseVigorHp = value; break;
                case "useVigorMp": config.UseVigorMp = value; break;
                case "useUniversalPills": config.UseUniversalPills = value; break;
                case "useAbnormalStatePotion": config.UseAbnormalStatePotion = value; break;
                case "useSkillHp": config.UseSkillHp = value; break;
                case "useSkillMp": config.UseSkillMp = value; break;
                case "useBadStatusSkill": config.UseBadStatusSkill = value; break;
                case "autoIncreaseStr": config.AutoIncreaseStr = value; break;
                case "autoIncreaseInt": config.AutoIncreaseInt = value; break;
                case "usePetHp": config.UsePetHp = value; break;
                case "usePetHgp": config.UsePetHgp = value; break;
                case "autoSummonAttackPet": config.AutoSummonAttackPet = value; break;
                case "autoReviveAttackPet": config.AutoReviveAttackPet = value; break;
                case "returnOnFullPetInventory": config.ReturnOnFullPetInventory = value; break;
                case "checkDead": config.CheckDead = value; break;
                case "checkDurability": config.CheckDurability = value; break;
                case "checkInventoryFull": config.CheckInventoryFull = value; break;
                case "checkNoArrows": config.CheckNoArrows = value; break;
                case "checkNoHpPotions": config.CheckNoHpPotions = value; break;
                case "checkNoMpPotions": config.CheckNoMpPotions = value; break;
                case "checkLevelUp": config.CheckLevelUp = value; break;
                case "stopBotOnReturnToTown": config.StopBotOnReturnToTown = value; break;
                case "increaseWhenBotStopped": config.IncreaseWhenBotStopped = value; break;
                case "checkShardFatigue": config.CheckShardFatigue = value; break;
            }
        });
    }

    private static string SetNumber(string name, decimal value)
    {
        var validationError = ProtectionBridgeContract.ValidateNumber(name, value);
        if (validationError != null)
            return validationError;

        return MutateProtection(config =>
        {
            if (name == "pointsToStr" && config.PointsToInt + (int)value > 3)
                throw new ArgumentOutOfRangeException(nameof(value), "STR + INT points cannot exceed 3.");
            if (name == "pointsToInt" && config.PointsToStr + (int)value > 3)
                throw new ArgumentOutOfRangeException(nameof(value), "STR + INT points cannot exceed 3.");

            switch (name)
            {
                case "minHpPotionPercent": config.MinHpPotionPercent = (int)value; break;
                case "minMpPotionPercent": config.MinMpPotionPercent = (int)value; break;
                case "minPlayerHpVigorPercent": config.MinPlayerHpVigorPercent = (int)value; break;
                case "minPlayerMpVigorPercent": config.MinPlayerMpVigorPercent = (int)value; break;
                case "minSkillHpPercent": config.MinSkillHpPercent = (int)value; break;
                case "minSkillMpPercent": config.MinSkillMpPercent = (int)value; break;
                case "minPetHpPercent": config.MinPetHpPercent = (int)value; break;
                case "minPetHgpPercent": config.MinPetHgpPercent = (int)value; break;
                case "deadTimeoutSeconds": config.DeadTimeoutSeconds = (int)value; break;
                case "minHpPotionsLeft": config.MinHpPotionsLeft = (int)value; break;
                case "minMpPotionsLeft": config.MinMpPotionsLeft = (int)value; break;
                case "pointsToStr": config.PointsToStr = (int)value; break;
                case "pointsToInt": config.PointsToInt = (int)value; break;
                case "shardFatigueMinToDc": config.ShardFatigueMinToDc = (int)value; break;
            }
        });
    }

    private static string SetSkill(string name, uint id)
    {
        if (!ProtectionBridgeContract.IsSkill(name))
            return "Unknown Protection skill selection: " + name;
        if (Game.Player == null || !Game.Ready)
            return "Connect a character before selecting a protection skill.";

        return MutateProtection(config =>
        {
            SkillInfo skill = null;
            if (id != 0)
            {
                skill = (Game.Player.Skills?.KnownSkills ?? new List<SkillInfo>())
                    .FirstOrDefault(item => item.Id == id && IsProtectionSkill(item));
                if (skill == null)
                    throw new ArgumentException("Selected protection skill is not available.");
            }

            switch (name)
            {
                case "hp": config.HpSkillId = id; break;
                case "mp": config.MpSkillId = id; break;
                case "badStatus": config.BadStatusSkillId = id; break;
            }
        });
    }

    private static string RunAction(string action)
    {
        if (action == "refresh")
        {
            RefreshOriginalView();
            ProtectionBridge.LastActionError = null;
            ProtectionBridge.LastActionMessage = "Protection refreshed.";
            return null;
        }

        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Protection config is loaded.";
        if (Game.Player == null || !Game.Ready)
            return "Connect a character before running stat increase.";

        if (action == "increaseStats")
        {
            var error = StartStatIncrease();
            if (error != null)
                return error;
            ProtectionBridge.LastActionError = null;
            ProtectionBridge.LastActionMessage = "Stat increase started.";
            return null;
        }

        if (action == "cancelStats")
        {
            if (!StatPointsHandler.IsRunning)
                return "Stat increase is not running.";
            StatPointsHandler.CancellationRequested = true;
            ProtectionBridge.LastActionError = null;
            ProtectionBridge.LastActionMessage = "Stat increase cancellation requested.";
            return null;
        }

        return "Unknown Protection action: " + action;
    }

    private static string StartStatIncrease()
    {
        string error = null;
        RunOnUi(() =>
        {
            if (!HasActiveCharacterConfig())
            {
                error = "Character changed or disconnected; reconnect and try again.";
                return;
            }
            var config = PlayerConfig.Profile.Protection;
            var stepSize = (config.AutoIncreaseInt ? config.PointsToInt : 0) +
                (config.AutoIncreaseStr ? config.PointsToStr : 0);
            if (stepSize <= 0)
            {
                error = "Set at least one STR or INT point before running stat increase.";
                return;
            }
            if ((!config.AutoIncreaseStr || config.PointsToStr <= 0)
                && (!config.AutoIncreaseInt || config.PointsToInt <= 0))
            {
                error = "Enable STR or INT increase before running stat increase.";
                return;
            }
            if (StatPointsHandler.IsRunning)
            {
                error = "Stat increase is already running.";
                return;
            }
            if (Game.Player.StatPoints < stepSize)
            {
                error = "Not enough stat points for one complete step.";
                return;
            }

            var steps = Game.Player.StatPoints == stepSize
                ? 1
                : (int)Math.Floor(Game.Player.StatPoints / (decimal)stepSize);
            if (!StatPointsHandler.TryStart(steps))
                error = "Stat increase is already running or the character disconnected.";
        });
        return error;
    }

    private static bool HasActiveCharacterConfig() =>
        PlayerConfig.IsLoaded && Game.Ready && Game.Player != null &&
        string.Equals(PlayerConfig.LoadedCharacter, Game.Player.Name, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(PlayerConfig.LoadedServer, Game.JoinedServer, StringComparison.OrdinalIgnoreCase);

    private static string MutateProtection(Action<ProtectionConfig> action)
    {
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Protection config is loaded.";

        try
        {
            RunOnUi(() =>
            {
                if (!HasActiveCharacterConfig())
                    throw new InvalidOperationException("Character changed or disconnected; reconnect and try again.");
                action(PlayerConfig.Profile.Protection);
                PlayerConfig.Save();
            });
            ProtectionBridge.LastActionError = null;
            ProtectionBridge.LastActionMessage = null;
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            ProtectionBridge.LastActionError = ex.Message;
            ProtectionBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static void RefreshOriginalView()
    {
        var refresh = ProtectionBridge.RefreshView;
        if (refresh == null)
            return;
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
