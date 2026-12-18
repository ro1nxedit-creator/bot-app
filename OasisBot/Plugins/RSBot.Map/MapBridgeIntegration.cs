using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RSBot.Core;
using RSBot.Core.Bridge;
using RSBot.Core.Components;
using RSBot.Core.Event;
using RSBot.Core.Extensions;
using RSBot.Core.Objects;
using RSBot.Core.Objects.Spawn;
using Action = System.Action;

namespace RSBot.Map;

internal static class MapBridgeIntegration
{
    private static SynchronizationContext _uiContext;
    internal static int CurrentViewType = 6;
    private static readonly Dictionary<string, (Position Position, int Width, int Height, DateTime Created, RSBot.Core.Objects.Player Player)> Frames = new();

    public static void Register()
    {
        _uiContext = SynchronizationContext.Current;
        MapBridge.GetState = BuildState;
        MapBridge.SetOption = SetOption;
        MapBridge.SetViewType = SetViewType;
        MapBridge.RunAction = RunAction;
        MapBridge.GetImage = GetImage;
        MapBridge.LastActionError = null;
        MapBridge.LastActionMessage = null;
        EventManager.SubscribeEvent("OnAgentServerDisconnected", new Action(HandleDisconnected));
        EventManager.SubscribeEvent("OnLoadCharacter", new Action(HandleDisconnected));
    }

    private static void HandleDisconnected()
    {
        RunOnUi(() =>
        {
            Frames.Clear();
            MapBridge.LastActionError = null;
            MapBridge.LastActionMessage = null;
        });
    }

    private static MapSettings BuildState()
    {
        MapSettings state = null;
        RunOnUi(() => state = BuildStateCore());
        return state;
    }

    private static MapSettings BuildStateCore()
    {
        var view = Views.View.Instance;
        var playerReady = Game.Player != null && Game.Ready;
        if (playerReady)
            view.RefreshMapForBridge();

        var entitiesTruncated = false;
        var totalEntities = 0;
        var entities = playerReady ? BuildEntities(out entitiesTruncated, out totalEntities) : Array.Empty<MapEntityInfo>();
        var truncated = playerReady && entitiesTruncated;
        var state = new MapSettings
        {
            profileLoaded = HasActiveCharacterConfig(),
            playerReady = playerReady,
            botRunning = Kernel.Bot?.Running ?? false,
            collisionDetection = Kernel.EnableCollisionDetection,
            autoSelectUnique = HasActiveCharacterConfig() && PlayerConfig.Profile.AutoSelectUniqueOnMap,
            viewType = CurrentViewType,
            regionName = playerReady ? view.CurrentRegionName ?? string.Empty : string.Empty,
            position = playerReady ? Game.Player.Position.ToString() : string.Empty,
            sectorX = playerReady ? GetSectorX(Game.Player.Position) : 0,
            sectorY = playerReady ? GetSectorY(Game.Player.Position) : 0,
            isDungeon = playerReady && Game.Player.Position.Region.IsDungeon,
            debugMode = Kernel.Debug,
            navMeshReady = playerReady && Game.Player.Position.TryGetNavMeshTransform(out _),
            mapWidth = view.MapWidth,
            mapHeight = view.MapHeight,
            entityCount = totalEntities,
            uniqueCount = entities.Count(entity => entity.unique),
            entitiesTruncated = truncated,
            entities = entities,
            lastActionError = MapBridge.LastActionError,
            lastActionMessage = MapBridge.LastActionMessage
        };
        return state;
    }

    private static int GetSectorX(Position position)
    {
        return position.Region.IsDungeon ? position.GetSectorFromOffset(position.XOffset) : position.Region.X;
    }

    private static int GetSectorY(Position position)
    {
        return position.Region.IsDungeon ? position.GetSectorFromOffset(position.YOffset) : position.Region.Y;
    }

    private static MapEntityInfo[] BuildEntities(out bool truncated, out int totalEntities)
    {
        var result = new List<MapEntityInfo>();
        var viewType = CurrentViewType;
        var selectedId = Game.SelectedEntity?.UniqueId ?? 0;

        void Add(uint uniqueId, string name, string type, int level, Position position, string rarity = "", bool unique = false)
        {
            result.Add(new MapEntityInfo
            {
                uniqueId = uniqueId,
                name = string.IsNullOrWhiteSpace(name) ? "No name" : name,
                type = type ?? string.Empty,
                level = level,
                x = position.X,
                y = position.Y,
                z = position.ZOffset,
                distance = position.DistanceToPlayer(),
                rarity = rarity ?? string.Empty,
                unique = unique,
                selected = uniqueId != 0 && uniqueId == selectedId
            });
        }

        if (viewType == 0 || viewType == 6)
        {
            if (SpawnManager.TryGetEntities<SpawnedMonster>(out var monsters))
                foreach (var entry in monsters)
                {
                    var unique = entry.Rarity == MonsterRarity.Unique || entry.Rarity == MonsterRarity.Unique2;
                    Add(entry.UniqueId, entry.Record.GetRealName(), entry.Rarity.GetName(), entry.Record.Level, entry.Movement.Source, entry.Rarity.ToString(), unique);
                }
        }

        if (viewType == 4 || viewType == 6)
        {
            if (SpawnManager.TryGetEntities<SpawnedCos>(out var coses))
                foreach (var entry in coses)
                    if (Game.Player.Vehicle?.UniqueId != entry.UniqueId)
                        Add(entry.UniqueId, entry.Name, entry.Record?.GetRealName(), entry.Record?.Level ?? 0, entry.Movement.Source);
        }

        if (viewType == 2 || viewType == 6)
        {
            if (Game.Party?.Members != null)
                foreach (var member in Game.Party.Members.ToArray())
                {
                    if (Game.Player.Position.DistanceTo(member.Position) > 50 || member.Name == Game.Player.Name)
                        continue;
                    Add(member.ObjectId, member.Name, "Party Member", member.Level, member.Position);
                }
        }

        if (viewType == 1 || viewType == 6)
        {
            if (SpawnManager.TryGetEntities<SpawnedPlayer>(out var players))
                foreach (var entry in players)
                {
                    if (Game.Party != null && Game.Party.Members != null && Game.Party.GetMemberByName(entry.Name) != null)
                        continue;
                    Add(entry.UniqueId, entry.Name, "Player", 0, entry.Movement.Source);
                }
        }

        if (viewType == 3 || viewType == 6)
        {
            if (SpawnManager.TryGetEntities<SpawnedNpcNpc>(out var npcs))
                foreach (var entry in npcs)
                    Add(entry.UniqueId, entry.Record.GetRealName(), entry.UniqueId.ToString(), entry.Record.Level, entry.Movement.Source);
        }

        if (viewType == 5 || viewType == 6)
        {
            if (SpawnManager.TryGetEntities<SpawnedPortal>(out var portals))
                foreach (var entry in portals)
                    Add(entry.UniqueId, entry.Record.GetRealName(), "Teleport", 0, entry.Movement.Source);
        }

        var ordered = result.OrderBy(entity => entity.distance).ThenBy(entity => entity.name, StringComparer.OrdinalIgnoreCase).ToList();
        totalEntities = ordered.Count;
        truncated = ordered.Count > 1000;
        if (truncated)
            ordered = ordered.Take(1000).ToList();
        return ordered.ToArray();
    }

    private static bool HasActiveCharacterConfig() =>
        PlayerConfig.IsLoaded && Game.Ready && Game.Player != null &&
        string.Equals(PlayerConfig.LoadedCharacter, Game.Player.Name, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(PlayerConfig.LoadedServer, Game.JoinedServer, StringComparison.OrdinalIgnoreCase);

    private static void RequireCharacter(RSBot.Core.Objects.Player expected)
    {
        if (!HasActiveCharacterConfig() || !ReferenceEquals(expected, Game.Player))
            throw new InvalidOperationException("Character changed or disconnected; reconnect and try again.");
    }

    private static bool SamePosition(Position a, Position b) =>
        a.Region.Id == b.Region.Id && a.WorldId == b.WorldId && a.LayerId == b.LayerId &&
        a.XOffset == b.XOffset && a.YOffset == b.YOffset && a.ZOffset == b.ZOffset;

    private static string SetOption(string name, bool value)
    {
        if (!MapBridgeContract.IsOption(name))
            return "Unknown Map option: " + name;
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Map config is loaded.";
        var expectedPlayer = Game.Player;
        try
        {
            RunOnUi(() =>
            {
                RequireCharacter(expectedPlayer);
                if (name == "collisionDetection")
                    Kernel.EnableCollisionDetection = value;
                else if (name == "autoSelectUnique")
                {
                    PlayerConfig.Profile.AutoSelectUniqueOnMap = value;
                    PlayerConfig.Save();
                }
            });
            MapBridge.LastActionError = null;
            MapBridge.LastActionMessage = name == "collisionDetection" ? "Collision detection updated for this bot process." : "Auto-select-unique saved for this character.";
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            MapBridge.LastActionError = ex.Message;
            MapBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static string SetViewType(int viewType)
    {
        if (!MapBridgeContract.IsValidViewType(viewType))
            return "Map view type must be between 0 and 6.";
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Map config is loaded.";
        var expectedPlayer = Game.Player;
        RunOnUi(() => { RequireCharacter(expectedPlayer); CurrentViewType = viewType; });
        MapBridge.LastActionError = null;
        MapBridge.LastActionMessage = "Map filter updated.";
        RefreshOriginalView();
        return null;
    }

    private static string RunAction(string action, float x, float y, string frameToken)
    {
        if (!MapBridgeContract.IsAction(action))
            return "Unknown Map action: " + action;
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Map config is loaded.";
        if (action == "moveTo" && !MapBridgeContract.IsValidMapPoint(x, y))
            return "Map movement coordinates must be normalized values between 0 and 1.";
        if (action == "moveTo" && (Game.Player == null || !Game.Ready))
            return "Connect and enter the game before moving on the map.";
        if (action == "resetNavMesh" && !Kernel.Debug)
            return "The NavMesh viewer is available only in debug mode.";
        var expectedPlayer = Game.Player;
        try
        {
            RunOnUi(() =>
            {
                RequireCharacter(expectedPlayer);
                switch (action)
                {
                    case "refresh": break;
                    case "moveTo":
                        if (string.IsNullOrEmpty(frameToken) || !Frames.TryGetValue(frameToken, out var frame) ||
                            !MapBridgeContract.IsFrameAgeValid(DateTime.UtcNow - frame.Created) ||
                            !ReferenceEquals(frame.Player, Game.Player) || !SamePosition(frame.Position, Game.Player.Movement.Source))
                            throw new InvalidOperationException("Map frame expired or character moved; refresh and choose the point again.");
                        Frames.Remove(frameToken);
                        Views.View.Instance.MoveToMapPointFromFrame(x, y, frame.Position, frame.Width, frame.Height);
                        break;
                    case "resetNavMesh": Views.View.Instance.ResetNavMeshToPlayer(); break;
                }
            });
            MapBridge.LastActionError = null;
            MapBridge.LastActionMessage = action switch
            {
                "moveTo" => "Map movement request sent.",
                "resetNavMesh" => "NavMesh view reset to the player.",
                _ => "Map refreshed."
            };
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            MapBridge.LastActionError = ex.Message;
            MapBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static MapFrame GetImage()
    {
        if (!HasActiveCharacterConfig()) return null;
        try
        {
            MapFrame result = null;
            var expectedPlayer = Game.Player;
            RunOnUi(() =>
            {
                RequireCharacter(expectedPlayer);
                var view = Views.View.Instance;
                var origin = expectedPlayer.Movement.Source;
                var width = view.MapWidth;
                var height = view.MapHeight;
                var png = view.CaptureMapPng();
                if (png == null || !view.HasMapGraphic || !SamePosition(origin, expectedPlayer.Movement.Source) ||
                    width != view.MapWidth || height != view.MapHeight) return;
                foreach (var key in Frames.Where(pair => DateTime.UtcNow - pair.Value.Created > TimeSpan.FromSeconds(30)).Select(pair => pair.Key).ToArray())
                    Frames.Remove(key);
                if (Frames.Count >= 32) Frames.Remove(Frames.OrderBy(pair => pair.Value.Created).First().Key);
                var token = Guid.NewGuid().ToString("N");
                Frames[token] = (origin, width, height, DateTime.UtcNow, expectedPlayer);
                result = new MapFrame { Image = Convert.ToBase64String(png), Token = token };
            });
            return result;
        }
        catch (Exception ex)
        {
            MapBridge.LastActionError = "Could not capture the map: " + ex.Message;
            MapBridge.LastActionMessage = null;
            return null;
        }
    }

    private static void RefreshOriginalView()
    {
        var refresh = MapBridge.RefreshView;
        if (refresh == null)
            return;
        RunOnUi(() => refresh());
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
