using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using RSBot.Core;
using RSBot.Core.Bridge;
using RSBot.Core.Client.ReferenceObjects;
using RSBot.Core.Objects;
using RSBot.Core.PlayerConfigProfile;
using Action = System.Action;

namespace RSBot.Inventory;

internal static class InventoryBridgeIntegration
{
    private static SynchronizationContext _uiContext;
    private static readonly string[] ContainerNames =
    {
        "Inventory", "Equipment", "Avatars", "Grab pet", "Storage", "Guild storage",
        "Job transport", "Specialty bag", "Job equipment", "Fellow pet"
    };

    public static void Register()
    {
        _uiContext = SynchronizationContext.Current;
        InventoryBridge.GetState = BuildState;
        InventoryBridge.SetOption = SetOption;
        InventoryBridge.SetList = SetList;
        InventoryBridge.RunAction = RunAction;
        InventoryBridge.LastActionError = null;
        InventoryBridge.LastActionMessage = null;
        Core.Event.EventManager.SubscribeEvent("OnAgentServerDisconnected", new Action(HandleDisconnected));
        Core.Event.EventManager.SubscribeEvent("OnLoadCharacter", new Action(HandleDisconnected));
    }

    private static void HandleDisconnected()
    {
        RunOnUi(() =>
        {
            InventoryBridge.LastActionError = null;
            InventoryBridge.LastActionMessage = null;
        });
    }

    private static InventorySettings BuildState(int containerIndex)
    {
        InventorySettings state = null;
        RunOnUi(() => state = BuildStateCore(containerIndex));
        return state;
    }

    private static InventorySettings BuildStateCore(int containerIndex)
    {
        containerIndex = Math.Clamp(containerIndex, 0, ContainerNames.Length - 1);
        var defaults = new InventoryConfig();
        var state = new InventorySettings
        {
            profileLoaded = HasActiveCharacterConfig(),
            playerReady = Game.Player != null && Game.Ready,
            botRunning = Kernel.Bot?.Running ?? false,
            containerIndex = containerIndex,
            containers = BuildContainers(),
            items = Array.Empty<InventoryItemInfo>(),
            itemsAtTrainplace = Array.Empty<string>(),
            autoUseAccordingToPurpose = Array.Empty<string>(),
            optionalTeleports = BuildTeleports(),
            autoSort = defaults.AutoSort,
            lastActionError = InventoryBridge.LastActionError,
            lastActionMessage = InventoryBridge.LastActionMessage
        };

        if (!state.profileLoaded)
            return state;

        var config = PlayerConfig.Profile.Inventory;
        state.autoSort = config.AutoSort;
        state.itemsAtTrainplace = config.ItemsAtTrainplace?.ToArray() ?? Array.Empty<string>();
        state.autoUseAccordingToPurpose = config.AutoUseAccordingToPurpose?.ToArray() ?? Array.Empty<string>();
        if (!state.playerReady)
            return state;

        var items = GetCollection(containerIndex);
        var selected = containerIndex == 0
            ? Game.Player.Inventory.GetNormalPartItems().Where(item => item.Amount > 0 && item.Record != null && !item.Record.IsGold).ToArray()
            : containerIndex == 1
                ? Game.Player.Inventory.GetEquippedPartItems().Where(item => item.Amount > 0 && item.Record != null && !item.Record.IsGold).ToArray()
                : items?.GetItems(item => item != null && item.Amount > 0 && item.Record != null && !item.Record.IsGold).ToArray()
                    ?? Array.Empty<InventoryItem>();
        state.items = selected.Select(item => BuildItem(item, config)).Where(item => item != null).ToArray();
        state.sorting = containerIndex == 0 && Game.Player.Inventory.IsSorting;
        state.gold = Game.Player.Gold;
        return state;
    }

    private static InventoryContainerInfo[] BuildContainers()
    {
        var player = Game.Player;
        var result = new InventoryContainerInfo[ContainerNames.Length];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = new InventoryContainerInfo
            {
                index = i,
                name = ContainerNames[i],
                available = false,
                itemCount = 0,
                freeSlots = 0,
                capacity = 0
            };
        }

        if (player == null)
            return result;

        result[0] = Summary(0, ContainerNames[0], player.Inventory, player.Inventory?.NormalPartSize ?? 0,
            player.Inventory?.FreeSlots ?? 0);
        var equipmentCapacity = CharacterInventory.NORMAL_PART_MIN_SLOT;
        result[1] = Summary(1, ContainerNames[1], player.Inventory?.GetEquippedPartItems().ToArray(), equipmentCapacity,
            Math.Max(0, equipmentCapacity - (player.Inventory?.GetEquippedPartItems().Count ?? 0)));
        result[2] = Summary(2, ContainerNames[2], player.Avatars, 0, 0);
        result[3] = Summary(3, ContainerNames[3], player.AbilityPet?.Inventory, 0, 0, player.HasActiveAbilityPet);
        result[4] = Summary(4, ContainerNames[4], player.Storage, 0, 0, player.Storage != null);
        result[5] = Summary(5, ContainerNames[5], player.GuildStorage, 0, 0, player.GuildStorage != null);
        result[6] = Summary(6, ContainerNames[6], player.JobTransport?.Inventory, 0, 0, player.JobTransport != null);
        result[7] = Summary(7, ContainerNames[7], player.Job2SpecialtyBag, 0, 0, player.Job2SpecialtyBag != null);
        result[8] = Summary(8, ContainerNames[8], player.Job2, 0, 0, player.Job2 != null);
        result[9] = Summary(9, ContainerNames[9], player.Fellow?.Inventory, 0, 0, player.HasActiveFellowPet);
        return result;
    }

    private static InventoryContainerInfo Summary(int index, string name, InventoryItemCollection collection,
        int capacity, int freeSlots, bool? available = null)
    {
        return new InventoryContainerInfo
        {
            index = index,
            name = name,
            available = available ?? collection != null,
            itemCount = collection?.Count ?? 0,
            freeSlots = freeSlots,
            capacity = capacity
        };
    }

    private static InventoryContainerInfo Summary(int index, string name, InventoryItem[] items,
        int capacity, int freeSlots)
    {
        return new InventoryContainerInfo
        {
            index = index,
            name = name,
            available = true,
            itemCount = items?.Length ?? 0,
            freeSlots = freeSlots,
            capacity = capacity
        };
    }

    private static InventoryItemCollection GetCollection(int containerIndex)
    {
        var player = Game.Player;
        return containerIndex switch
        {
            0 => player?.Inventory,
            1 => player?.Inventory,
            2 => player?.Avatars,
            3 => player?.AbilityPet?.Inventory,
            4 => player?.Storage,
            5 => player?.GuildStorage,
            6 => player?.JobTransport?.Inventory,
            7 => player?.Job2SpecialtyBag,
            8 => player?.Job2,
            9 => player?.Fellow?.Inventory,
            _ => null
        };
    }

    private static InventoryItemInfo BuildItem(InventoryItem item, InventoryConfig config)
    {
        try
        {
            var record = item.Record;
            if (record == null)
                return null;
            bool equipped = item.Slot < CharacterInventory.NORMAL_PART_MIN_SLOT;
            bool skillInUse = false;
            try { skillInUse = item.ItemSkillInUse; }
            catch { }

            return new InventoryItemInfo
            {
                slot = item.Slot,
                itemId = item.ItemId,
                codeName = record.CodeName ?? string.Empty,
                name = record.GetRealName() ?? record.CodeName ?? item.ItemId.ToString(),
                amount = item.Amount,
                rarity = record.Rarity.ToString(),
                optLevel = item.OptLevel,
                durability = item.Durability,
                maxStack = record.MaxStack,
                canUse = record.CanUse == ObjectUseType.Yes,
                canDrop = record.CanDrop != ObjectDropType.No,
                isEquip = record.IsEquip,
                isStackable = record.IsStackable,
                type1 = record.TypeID1,
                type2 = record.TypeID2,
                type3 = record.TypeID3,
                type4 = record.TypeID4,
                iconKey = "perk:" + record.ID,
                useAtTrainingPlace = config.ItemsAtTrainplace?.Contains(record.CodeName) ?? false,
                autoUseAccordingToPurpose = config.AutoUseAccordingToPurpose?.Contains(record.CodeName) ?? false,
                isReverseScroll = item.Equals(new TypeIdFilter(3, 3, 3, 3)),
                itemSkillInUse = skillInUse
            };
        }
        catch
        {
            return null;
        }
    }

    private static InventoryTeleportInfo[] BuildTeleports()
    {
        try
        {
            return Game.ReferenceManager?.OptionalTeleports?.Values
                .OrderBy(teleport => teleport.ID)
                .Select(teleport => new InventoryTeleportInfo
                {
                    id = teleport.ID,
                    name = string.IsNullOrWhiteSpace(teleport.ZoneName128)
                        ? (teleport.Region > 0 ? Game.ReferenceManager.GetTranslation(teleport.Region.ToString()) : "Region " + teleport.Region)
                        : teleport.ZoneName128
                }).ToArray() ?? Array.Empty<InventoryTeleportInfo>();
        }
        catch
        {
            return Array.Empty<InventoryTeleportInfo>();
        }
    }

    private static string SetOption(string name, bool value)
    {
        if (!InventoryBridgeContract.IsOption(name))
            return "Unknown Inventory option: " + name;
        return MutateInventory(config =>
        {
            switch (name)
            {
                case "autoSort": config.AutoSort = value; break;
            }
        });
    }

    private static string SetList(string name, string[] values)
    {
        var validationError = InventoryBridgeContract.ValidateList(name, values);
        if (validationError != null)
            return validationError;

        return MutateInventory(config =>
        {
            var list = values.ToList();
            switch (name)
            {
                case "itemsAtTrainplace": config.ItemsAtTrainplace = list; break;
                case "autoUseAccordingToPurpose": config.AutoUseAccordingToPurpose = list; break;
            }
        });
    }

    private static bool HasActiveCharacterConfig() =>
        PlayerConfig.IsLoaded && Game.Ready && Game.Player != null &&
        string.Equals(PlayerConfig.LoadedCharacter, Game.Player.Name, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(PlayerConfig.LoadedServer, Game.JoinedServer, StringComparison.OrdinalIgnoreCase);

    private static string MutateInventory(Action<InventoryConfig> action)
    {
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Inventory config is loaded.";

        try
        {
            RunOnUi(() =>
            {
                if (!HasActiveCharacterConfig())
                    throw new InvalidOperationException("Character changed or disconnected; reconnect and try again.");
                action(PlayerConfig.Profile.Inventory);
                PlayerConfig.Save();
            });
            InventoryBridge.LastActionError = null;
            InventoryBridge.LastActionMessage = null;
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            InventoryBridge.LastActionError = ex.Message;
            InventoryBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static string RunAction(string action, int containerIndex, int slot, int mapId, string fingerprint)
    {
        if (!InventoryBridgeContract.IsAction(action))
            return "Unknown Inventory action: " + action;
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Inventory config is loaded.";
        if (Game.Player == null || !Game.Ready)
            return "Connect a character before using Inventory actions.";

        try
        {
            RunOnUi(() =>
            {
                if (!HasActiveCharacterConfig())
                    throw new InvalidOperationException("Character changed or disconnected; reconnect and try again.");
                var player = Game.Player;
                InventoryItem item = null;
                switch (containerIndex)
                {
                    case 0 when slot >= 0:
                    case 1 when slot >= 0:
                    case 2 when slot >= 0:
                    case 4 when slot >= 0:
                    case 5 when slot >= 0:
                    case 6 when slot >= 0:
                    case 7 when slot >= 0:
                    case 8 when slot >= 0:
                        item = player.Inventory?.GetItemAt((byte)slot);
                        if (containerIndex != 0 && containerIndex != 1)
                            item = GetCollection(containerIndex)?.GetItemAt((byte)slot);
                        break;
                    case 3 when slot >= 0:
                        item = player.AbilityPet?.Inventory.GetItemAt((byte)slot);
                        break;
                    case 9 when slot >= 0:
                        item = player.Fellow?.Inventory.GetItemAt((byte)slot);
                        break;
                }

                if (action != "sort" && action != "refresh")
                {
                    if (item == null || item.Record == null ||
                        !string.Equals(fingerprint, InventoryBridgeContract.ItemFingerprint(item.ItemId, item.Amount, item.OptLevel, item.Durability), StringComparison.Ordinal))
                        throw new InvalidOperationException("The selected item changed. Refresh the inventory and try again.");
                    if (containerIndex == 0 && item.Slot < CharacterInventory.NORMAL_PART_MIN_SLOT)
                        throw new InvalidOperationException("The selected item is not in the normal inventory.");
                }

                switch (action)
                {
                    case "refresh":
                        RefreshOriginalView();
                        break;
                    case "sort":
                        if (containerIndex != 0)
                            throw new InvalidOperationException("Sorting is available only in the Inventory container.");
                        if (player.Inventory.IsSorting)
                            throw new InvalidOperationException("Inventory sorting is already running.");
                        var sortingPlayer = player;
                        Task.Run(() =>
                        {
                            if (!HasActiveCharacterConfig() || !ReferenceEquals(Game.Player, sortingPlayer))
                                return;
                            sortingPlayer.Inventory.Sort();
                        });
                        break;
                    case "use":
                    case "useRecall":
                    case "useDeath":
                    case "useMap":
                        if (containerIndex != 0 || item == null)
                            throw new InvalidOperationException("The selected item is no longer in the character inventory.");
                        if (!item.Record.CanUse.Equals(ObjectUseType.Yes))
                            throw new InvalidOperationException("This item cannot be used.");
                        if (action != "use" && !item.Equals(new TypeIdFilter(3, 3, 3, 3)))
                            throw new InvalidOperationException("Select a reverse scroll for this destination.");
                        if (action == "useMap" && !Game.ReferenceManager.OptionalTeleports.ContainsKey(mapId))
                            throw new InvalidOperationException("Choose a valid optional teleport destination.");
                        var destination = action == "useRecall" ? (byte)2 : action == "useDeath" ? (byte)3 : action == "useMap" ? (byte)7 : (byte)0;
                        InventoryManager.UseItemBySlot(item.Slot, destination, action == "useMap" ? mapId : -1);
                        break;
                    case "drop":
                        if (item == null)
                            throw new InvalidOperationException("The selected item is no longer available.");
                        if (item.Record.CanDrop == ObjectDropType.No)
                            throw new InvalidOperationException("This item cannot be dropped.");
                        if (containerIndex == 3)
                            InventoryManager.DropAbilityPetItemBySlot(item.Slot, player.AbilityPet.UniqueId);
                        else if (containerIndex == 0)
                            InventoryManager.DropItemBySlot(item.Slot);
                        else
                            throw new InvalidOperationException("Dropping is supported only from Inventory or Grab pet.");
                        break;
                    case "moveToPet":
                        if (containerIndex != 0 || !InventoryManager.MoveItemToPet((byte)slot))
                            throw new InvalidOperationException("The item could not be moved. Check the grab pet and its free slots.");
                        break;
                    case "moveToPlayer":
                        if (containerIndex != 3 || !InventoryManager.MoveItemToPlayer((byte)slot))
                            throw new InvalidOperationException("The item could not be moved. Check the character's free inventory slots.");
                        break;
                    case "toggleTrainingItem":
                    case "togglePurposeItem":
                        if (containerIndex != 0 || item == null)
                            throw new InvalidOperationException("Select an item in the character inventory first.");
                        if (!item.Record.CanUse.Equals(ObjectUseType.Yes))
                            throw new InvalidOperationException("Only usable items can be added to automatic-use lists.");
                        if (action == "toggleTrainingItem")
                            InventoryManager.ToggleItemAtTrainplaceByCodeName(item.Record.CodeName);
                        else
                            InventoryManager.ToggleAutoUseByCodeName(item.Record.CodeName);
                        break;
                }

                InventoryBridge.LastActionError = null;
                InventoryBridge.LastActionMessage = action == "refresh" ? "Inventory refreshed." : "Inventory request sent.";
            });
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            InventoryBridge.LastActionError = ex.Message;
            InventoryBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static void RefreshOriginalView()
    {
        var refresh = InventoryBridge.RefreshView;
        if (refresh == null)
            return;
        RunOnUi(() => refresh(Views.View.Instance.SelectedContainerIndex));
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
