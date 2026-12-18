using System.Collections.Generic;
using System.Linq;
using RSBot.Core;
using RSBot.Core.Network;
using RSBot.Core.Objects;
using RSBot.Core.Objects.Inventory;

namespace RSBot.Inventory
{
    public class InventoryManager
    {
        /// <summary>
        /// Uses an item from a specific slot
        /// </summary>
        public static void UseItemBySlot(byte slot)
        {
            var item = Game.Player.Inventory.GetItemAt(slot);
            item?.Use();
        }

        public static void UseItemBySlot(byte slot, byte destinationSlot, int mapId = -1)
        {
            var item = Game.Player.Inventory.GetItemAt(slot);
            if (item == null)
                return;
            if (destinationSlot == 0)
                item.Use();
            else
                item.UseTo(destinationSlot, mapId);
        }

        /// <summary>
        /// Drops an item from a specific slot
        /// </summary>
        public static void DropItemBySlot(byte slot, bool cos = false, uint? cosUniqueId = null)
        {
            Game.Player.Inventory.GetItemAt(slot)?.Drop(cos, cosUniqueId);
        }

        public static void DropAbilityPetItemBySlot(byte slot, uint uniqueId)
        {
            Game.Player.AbilityPet?.Inventory.GetItemAt(slot)?.Drop(true, uniqueId);
        }

        public static bool MoveItemToPet(byte slot)
        {
            var pet = Game.Player.AbilityPet;
            var item = Game.Player.Inventory.GetItemAt(slot);
            if (pet == null || item == null)
                return false;

            var freeSlot = pet.Inventory.GetFreeSlot();
            if (freeSlot == 0xFF)
                return false;

            var packet = new Packet(0x7034);
            packet.WriteByte(InventoryOperation.SP_MOVE_ITEM_PC_PET);
            packet.WriteUInt(pet.UniqueId);
            packet.WriteByte(item.Slot);
            packet.WriteByte(freeSlot);
            PacketManager.SendPacket(packet, PacketDestination.Server);
            return true;
        }

        public static bool MoveItemToPlayer(byte slot)
        {
            var pet = Game.Player.AbilityPet;
            var item = pet?.Inventory.GetItemAt(slot);
            if (pet == null || item == null)
                return false;

            var freeSlot = Game.Player.Inventory.GetFreeSlot();
            if (freeSlot < CharacterInventory.NORMAL_PART_MIN_SLOT)
                return false;

            var packet = new Packet(0x7034);
            packet.WriteByte(InventoryOperation.SP_MOVE_ITEM_PET_PC);
            packet.WriteUInt(pet.UniqueId);
            packet.WriteByte(item.Slot);
            packet.WriteByte(freeSlot);
            PacketManager.SendPacket(packet, PacketDestination.Server);
            return true;
        }

        /// <summary>
        /// Toggles the state of an item for the use at the training place.
        /// </summary>
        public static bool ToggleItemAtTrainplaceByCodeName(string codeName)
        {
            var items = PlayerConfig.Profile.Inventory.ItemsAtTrainplace;
            bool isEnabled;

            if (items.Contains(codeName))
            {
                items.Remove(codeName);
                isEnabled = false;
            }
            else
            {
                items.Add(codeName);
                isEnabled = true;
            }

            PlayerConfig.Profile.Inventory.ItemsAtTrainplace = items;
            PlayerConfig.Save();
            return isEnabled;
        }

        /// <summary>
        /// Toggles the state of an item for automatic use.
        /// </summary>
        public static bool ToggleAutoUseByCodeName(string codeName)
        {
            var items = PlayerConfig.Profile.Inventory.AutoUseAccordingToPurpose;
            bool isNowEnabled;

            if (items.Contains(codeName))
            {
                items.Remove(codeName);
                isNowEnabled = false;
            }
            else
            {
                items.Add(codeName);
                isNowEnabled = true;
            }

            PlayerConfig.Profile.Inventory.AutoUseAccordingToPurpose = items;
            PlayerConfig.Save();
            return isNowEnabled;
        }

        public static List<string> GetItemsAtTrainplace() =>
            PlayerConfig.Profile.Inventory.ItemsAtTrainplace;

        public static List<string> GetItemsByPurpose() =>
            PlayerConfig.Profile.Inventory.AutoUseAccordingToPurpose;
    }
}
