using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using RSBot.Core;
using RSBot.Core.Bridge;
using RSBot.Core.Components;
using RSBot.Core.Event;
using RSBot.Core.Objects;
using RSBot.Core.PlayerConfigProfile;
using RSBot.Training.Bot;

namespace RSBot.Training;

internal static class TrainingBridgeIntegration
{
    private static SynchronizationContext _uiContext;
    private static int _navLinkUpdating;

    public static void Register()
    {
        _uiContext = SynchronizationContext.Current;
        TrainingBridge.GetState = BuildState;
        TrainingBridge.SetOption = SetOption;
        TrainingBridge.SetNumber = SetNumber;
        TrainingBridge.SetPath = SetPath;
        TrainingBridge.SetArea = SetArea;
        TrainingBridge.SetMode = SetMode;
        TrainingBridge.SetAvoidance = SetAvoidance;
        TrainingBridge.RunAction = RunAction;
        TrainingBridge.LastActionError = null;
        TrainingBridge.LastActionMessage = null;
    }

    private static TrainingSettings BuildState()
    {
        TrainingSettings state = null;
        RunOnUi(() =>
        {
            lock (Container.Lock)
                state = BuildStateCore();
        });
        return state;
    }

    private static TrainingSettings BuildStateCore()
    {
        var state = new TrainingSettings
        {
            profileLoaded = HasActiveCharacterConfig(),
            playerReady = Game.Player != null && Game.Ready,
            trainingSelected = string.Equals(Kernel.Bot?.Botbase?.Name, "RSBot.Training", StringComparison.OrdinalIgnoreCase),
            botRunning = Kernel.Bot?.Running ?? false,
            areas = Array.Empty<TrainingAreaInfo>(),
            avoidance = Array.Empty<TrainingAvoidanceInfo>(),
            radius = 50,
            minBerserkMonsterAmount = 5,
            lastActionError = TrainingBridge.LastActionError,
            lastActionMessage = TrainingBridge.LastActionMessage
        };

        if (!HasActiveCharacterConfig())
            return state;

        var profile = PlayerConfig.Profile;
        var training = profile.Training;
        var areas = training.Areas ?? new System.Collections.Generic.List<TrainingAreaConfig>();
        var active = areas.Find(area => area.IsActive);

        state.areas = areas.Select((area, index) => new TrainingAreaInfo
        {
            Index = index,
            Name = string.IsNullOrWhiteSpace(area.Name) ? "Area " + (index + 1) : area.Name,
            RegionName = GetRegionName(area.Region),
            Region = area.Region,
            X = new Position((ushort)area.Region, area.X, area.Y, area.Z).X,
            Y = new Position((ushort)area.Region, area.X, area.Y, area.Z).Y,
            Z = area.Z,
            Radius = area.Radius,
            IsActive = area.IsActive
        }).ToArray();

        if (active != null)
        {
            state.hasActiveArea = true;
            state.activeAreaIndex = areas.IndexOf(active);
            var worldPosition = new Position((ushort)active.Region, active.X, active.Y, active.Z);
            state.x = worldPosition.X;
            state.y = worldPosition.Y;
            state.z = active.Z;
            state.region = active.Region;
            state.radius = active.Radius;
        }

        state.walkAround = training.WalkAround;
        state.returnToCenter = training.ReturnToCenter;
        state.castBuffs = training.CastBuffs;
        state.useMount = training.UseMount;
        state.useSpeedDrug = training.UseSpeedDrug;
        state.useReverseScroll = training.UseReverseScroll;
        state.walkbackFile = training.WalkbackFile ?? string.Empty;
        state.walkbackFileExists = !string.IsNullOrWhiteSpace(training.WalkbackFile) && File.Exists(training.WalkbackFile);
        state.berserkWhenFull = training.BerserkWhenFull;
        state.berserkOnMonsterRarity = training.BerserkOnMonsterRarity;
        state.berserkOnMonsterAmount = training.BerserkOnMonsterAmount;
        state.minBerserkMonsterAmount = training.MinBerserkMonsterAmount;
        state.berserkAvoidance = training.BerserkAvoidance;
        state.attackWeakerFirst = training.AttackWeakerFirst;
        state.dontFollowMobs = training.DontFollowMobs;
        state.ignoreDimensionPillar = training.IgnoreDimensionPillar;

        var avoidance = profile.Avoidance ?? new AvoidanceConfig();
        var avoid = avoidance.AvoidMonsters ?? new System.Collections.Generic.List<MonsterRarity>();
        var prefer = avoidance.PreferMonsters ?? new System.Collections.Generic.List<MonsterRarity>();
        var berserk = avoidance.BerserkMonsters ?? new System.Collections.Generic.List<MonsterRarity>();
        state.avoidance = TrainingBridgeContract.Avoidance.Select(definition => new TrainingAvoidanceInfo
        {
            Key = definition.Key,
            Label = definition.Label,
            Behavior = GetBehavior(definition.Rarity, avoid, prefer, berserk)
        }).ToArray();

        return state;
    }

    private static string GetBehavior(MonsterRarity rarity, System.Collections.Generic.List<MonsterRarity> avoid, System.Collections.Generic.List<MonsterRarity> prefer, System.Collections.Generic.List<MonsterRarity> berserk)
    {
        if (avoid.Any(item => TrainingBridgeContract.MatchesStoredRarity(item, rarity)))
            return TrainingBridgeContract.BehaviorAvoid;
        if (prefer.Any(item => TrainingBridgeContract.MatchesStoredRarity(item, rarity)))
            return TrainingBridgeContract.BehaviorPrefer;
        if (berserk.Any(item => TrainingBridgeContract.MatchesStoredRarity(item, rarity)))
            return TrainingBridgeContract.BehaviorBerserk;
        return TrainingBridgeContract.BehaviorNone;
    }

    private static string GetRegionName(int region)
    {
        try
        {
            return Game.ReferenceManager?.GetTranslation(region.ToString(CultureInfo.InvariantCulture)) ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string SetOption(string name, bool value)
    {
        return MutateTraining(training =>
        {
            switch (name)
            {
                case "castBuffs": training.CastBuffs = value; break;
                case "useMount": training.UseMount = value; break;
                case "useSpeedDrug": training.UseSpeedDrug = value; break;
                case "useReverseScroll": training.UseReverseScroll = value; break;
                case "berserkWhenFull": training.BerserkWhenFull = value; break;
                case "berserkOnMonsterRarity": training.BerserkOnMonsterRarity = value; break;
                case "berserkOnMonsterAmount": training.BerserkOnMonsterAmount = value; break;
                case "berserkAvoidance": training.BerserkAvoidance = value; break;
                case "attackWeakerFirst": training.AttackWeakerFirst = value; break;
                case "dontFollowMobs": training.DontFollowMobs = value; break;
                case "ignoreDimensionPillar": training.IgnoreDimensionPillar = value; break;
                default: throw new ArgumentException("Unknown Training option: " + name);
            }
        });
    }

    private static string SetNumber(string name, decimal value)
    {
        if (decimal.Truncate(value) != value)
            return "Enter a whole number.";

        var error = MutateTraining(training =>
        {
            switch (name)
            {
                case "radius":
                    if (value < 5 || value > 100) throw new ArgumentOutOfRangeException(nameof(value), "Radius must be between 5 and 100.");
                    var area = GetOrCreateActiveArea(training);
                    area.Radius = (int)value;
                    break;
                case "minBerserkMonsterAmount":
                    if (value < 2 || value > 10) throw new ArgumentOutOfRangeException(nameof(value), "Berserk monster amount must be between 2 and 10.");
                    training.MinBerserkMonsterAmount = (byte)value;
                    break;
                default: throw new ArgumentException("Unknown Training number: " + name);
            }
        });
        if (error == null && name == "radius") DispatchEvent("OnSetTrainingArea");
        return error;
    }

    private static string SetPath(string path)
    {
        path = path.Trim();
        if (!string.Equals(Path.GetExtension(path), ".rbs", StringComparison.OrdinalIgnoreCase))
            return "Choose a walkback script with the .rbs extension.";
        if (!File.Exists(path))
            return "Walkback script not found. Choose an existing .rbs file.";

        return MutateTraining(training => training.WalkbackFile = path);
    }

    private static string SetArea(float x, float y, int region, int radius)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y))
            return "X and Y must be finite numbers.";
        if (region < 0 || region > ushort.MaxValue)
            return "Region must be between 0 and 65535.";
        if (radius < 5 || radius > 100)
            return "Radius must be between 5 and 100.";

        string error = null;
        RunOnUi(() =>
        {
            error = MutateTraining(training =>
            {
                var area = GetOrCreateActiveArea(training);
                var position = new Position(x, y, (ushort)region);
                area.Region = position.Region.Id;
                area.X = position.XOffset;
                area.Y = position.YOffset;
                area.Z = position.ZOffset;
                area.Radius = radius;
            });
            if (error == null)
                DispatchEvent("OnSetTrainingArea");
        });
        return error;
    }

    private static string SetMode(string mode)
    {
        return MutateTraining(training =>
        {
            switch (mode)
            {
                case "walkAround":
                    training.WalkAround = true;
                    training.ReturnToCenter = false;
                    break;
                case "returnToCenter":
                    training.WalkAround = false;
                    training.ReturnToCenter = true;
                    break;
                default: throw new ArgumentException("Unknown Training movement mode: " + mode);
            }
        });
    }

    private static string SetAvoidance(string key, string behavior)
    {
        if (!TrainingBridgeContract.TryGetAvoidance(key, out var definition))
            return "Unknown monster rarity.";
        if (!TrainingBridgeContract.IsValidBehavior(behavior))
            return "Unknown monster behavior.";

        behavior = behavior.ToLowerInvariant();
        return MutateProfile(profile =>
        {
            var avoidance = profile.Avoidance ??= new AvoidanceConfig();
            avoidance.AvoidMonsters ??= new System.Collections.Generic.List<MonsterRarity>();
            avoidance.PreferMonsters ??= new System.Collections.Generic.List<MonsterRarity>();
            avoidance.BerserkMonsters ??= new System.Collections.Generic.List<MonsterRarity>();

            RemoveRarity(avoidance.AvoidMonsters, definition.Rarity);
            RemoveRarity(avoidance.PreferMonsters, definition.Rarity);
            RemoveRarity(avoidance.BerserkMonsters, definition.Rarity);

            switch (behavior)
            {
                case TrainingBridgeContract.BehaviorAvoid:
                    avoidance.AvoidMonsters.Add(definition.Rarity);
                    break;
                case TrainingBridgeContract.BehaviorPrefer:
                    avoidance.PreferMonsters.Add(definition.Rarity);
                    break;
                case TrainingBridgeContract.BehaviorBerserk:
                    avoidance.BerserkMonsters.Add(definition.Rarity);
                    break;
            }
        });
    }

    private static void RemoveRarity(System.Collections.Generic.List<MonsterRarity> list, MonsterRarity rarity)
    {
        list.RemoveAll(item => TrainingBridgeContract.MatchesStoredRarity(item, rarity));
    }

    private static string RunAction(string action, int? areaIndex, string message, int? radius)
    {
        if (action == "updateNavLink")
            return UpdateNavLink();

        if (action == "recordScript")
        {
            if (Game.Player == null || !Game.Ready)
                return "Connect a character before recording a walkback script.";
            DispatchEvent("OnShowScriptRecorder", 2000, true);
            TrainingBridge.LastActionError = null;
            TrainingBridge.LastActionMessage = "Script recorder requested for this profile.";
            return null;
        }

        if (action == "addCurrentArea")
        {
            if (Game.Player == null || !Game.Ready)
                return "Connect a character before adding the current position as a training area.";
            if (string.IsNullOrWhiteSpace(message))
                return "Enter a name for the new training area.";
            if (!radius.HasValue || radius.Value < 5 || radius.Value > 100)
                return "New area radius must be between 5 and 100.";

            string error = null;
            RunOnUi(() =>
            {
                error = MutateTraining(training =>
                {
                    training.Areas ??= new System.Collections.Generic.List<TrainingAreaConfig>();
                    var position = Game.Player.Position;
                    training.Areas.Add(new TrainingAreaConfig
                    {
                        Name = message.Trim(),
                        Region = position.Region.Id,
                        X = position.XOffset,
                        Y = position.YOffset,
                        Z = position.ZOffset,
                        Radius = radius.Value,
                        IsActive = true
                    });
                    foreach (var area in training.Areas)
                        area.IsActive = ReferenceEquals(area, training.Areas.Last());
                    training.Index = training.Areas.Count - 1;
                });
            });
            if (error == null) DispatchEvent("OnSetTrainingArea");
            return error;
        }

        if (action == "selectArea")
        {
            if (!areaIndex.HasValue)
                return "Select a training area.";
            string error = null;
            RunOnUi(() =>
            {
                error = MutateTraining(training =>
                {
                    training.Areas ??= new System.Collections.Generic.List<TrainingAreaConfig>();
                    if (areaIndex.Value < 0 || areaIndex.Value >= training.Areas.Count)
                        throw new ArgumentException("Training area no longer exists. Refresh and try again.");
                    for (int i = 0; i < training.Areas.Count; i++)
                        training.Areas[i].IsActive = i == areaIndex.Value;
                    training.Index = areaIndex.Value;
                });
            });
            if (error == null) DispatchEvent("OnSetTrainingArea");
            return error;
        }

        if (action == "removeArea")
        {
            if (!areaIndex.HasValue)
                return "Select a training area.";
            string error = null;
            RunOnUi(() =>
            {
                error = MutateTraining(training =>
                {
                    training.Areas ??= new System.Collections.Generic.List<TrainingAreaConfig>();
                    if (training.Areas.Count <= 1)
                        throw new InvalidOperationException("Keep at least one training area.");
                    if (areaIndex.Value < 0 || areaIndex.Value >= training.Areas.Count)
                        throw new ArgumentException("Training area no longer exists. Refresh and try again.");

                    bool removingActive = training.Areas[areaIndex.Value].IsActive;
                    int selectedIndex = training.Index;
                    training.Areas.RemoveAt(areaIndex.Value);
                    if (areaIndex.Value < selectedIndex)
                        selectedIndex--;
                    training.Index = Math.Clamp(selectedIndex, 0, Math.Max(0, training.Areas.Count - 1));
                    if (removingActive)
                    {
                        for (int i = 0; i < training.Areas.Count; i++)
                            training.Areas[i].IsActive = i == training.Index;
                    }
                });
            });
            if (error == null) DispatchEvent("OnSetTrainingArea");
            return error;
        }

        if (action == "useCurrentPosition")
        {
            if (Game.Player == null || !Game.Ready)
                return "Connect a character before using the current position.";
            string error = null;
            RunOnUi(() =>
            {
                error = MutateTraining(training =>
                {
                    var area = GetOrCreateActiveArea(training);
                    var position = Game.Player.Position;
                    area.Region = position.Region.Id;
                    area.X = position.XOffset;
                    area.Y = position.YOffset;
                    area.Z = position.ZOffset;
                });
                if (error == null)
                    DispatchEvent("OnSetTrainingArea");
            });
            return error;
        }

        if (action == "clearWalkback")
            return MutateTraining(training => training.WalkbackFile = string.Empty);

        return "Unknown Training action: " + action;
    }

    private static string UpdateNavLink()
    {
        if (Interlocked.CompareExchange(ref _navLinkUpdating, 1, 0) != 0)
            return "NavLink update is already running.";

        TrainingBridge.LastActionError = null;
        TrainingBridge.LastActionMessage = "Updating NavLink…";
        _ = System.Threading.Tasks.Task.Run(async () =>
        {
            try
            {
                var success = await NavigationManager.FetchRemoteLinkageData();
                TrainingBridge.LastActionMessage = success ? "NavLink updated." : "NavLink update failed. Check the bot log.";
                if (!success)
                    TrainingBridge.LastActionError = "NavLink update failed. Check the bot log for details.";
            }
            catch (Exception ex)
            {
                TrainingBridge.LastActionError = "NavLink update failed: " + ex.Message;
                TrainingBridge.LastActionMessage = null;
            }
            finally
            {
                Interlocked.Exchange(ref _navLinkUpdating, 0);
            }
        });
        return null;
    }

    private static TrainingAreaConfig GetOrCreateActiveArea(TrainingConfig training)
    {
        training.Areas ??= new System.Collections.Generic.List<TrainingAreaConfig>();
        var area = training.Areas.Find(item => item.IsActive);
        if (area != null)
            return area;

        area = new TrainingAreaConfig { Name = "Custom Area", Radius = 50, IsActive = true };
        training.Areas.Add(area);
        training.Index = training.Areas.Count - 1;
        return area;
    }

    private static bool HasActiveCharacterConfig()
    {
        return PlayerConfig.IsLoaded && Game.Ready && Game.Player != null &&
            string.Equals(PlayerConfig.LoadedCharacter, Game.Player.Name, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(PlayerConfig.LoadedServer, Game.JoinedServer, StringComparison.OrdinalIgnoreCase);
    }

    private static string MutateTraining(Action<TrainingConfig> action)
    {
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Training config is loaded.";

        try
        {
            RunOnUi(() =>
            {
                lock (Container.Lock)
                {
                    if (!HasActiveCharacterConfig()) throw new InvalidOperationException("Character changed or disconnected; reconnect and try again.");
                    action(PlayerConfig.Profile.Training);
                    PlayerConfig.Save();
                }
            });
            TrainingBridge.LastActionError = null;
            TrainingBridge.LastActionMessage = null;
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            TrainingBridge.LastActionError = ex.Message;
            TrainingBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static string MutateProfile(Action<PlayerConfig.PlayerConfigProfile> action)
    {
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Training config is loaded.";

        try
        {
            RunOnUi(() =>
            {
                lock (Container.Lock)
                {
                    if (!HasActiveCharacterConfig()) throw new InvalidOperationException("Character changed or disconnected; reconnect and try again.");
                    action(PlayerConfig.Profile);
                    PlayerConfig.Save();
                }
            });
            TrainingBridge.LastActionError = null;
            TrainingBridge.LastActionMessage = null;
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            TrainingBridge.LastActionError = ex.Message;
            TrainingBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static void RefreshOriginalView()
    {
        var refresh = TrainingBridge.RefreshView;
        if (refresh == null)
            return;
        RunOnUi(refresh);
    }

    private static void DispatchEvent(string name, params object[] args)
    {
        if (_uiContext != null)
            _uiContext.Post(_ => EventManager.FireEvent(name, args), null);
        else
            EventManager.FireEvent(name, args);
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
