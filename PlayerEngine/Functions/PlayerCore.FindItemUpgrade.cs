using System;
using System.Collections.Generic;
using System.Linq;

namespace Full_Bot
{
    public sealed class NpcUpgradeCandidate
    {
        public uint NpcServerId { get; set; }
        public uint NpcTemplateId { get; set; }
        public uint SellServiceId { get; set; }
        public int FlatSlotIndex { get; set; }
        public int Bag { get; set; }
        public int Slot { get; set; }
        public uint ItemId { get; set; }
        public uint Major { get; set; }
        public uint EssencePtr { get; set; }
        public uint EquippedEssencePtr { get; set; }
    }

    public sealed class NpcEquipmentUpgradeAdvisor
    {
        private readonly PlayerCore _player;

        public NpcEquipmentUpgradeAdvisor(PlayerCore player)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
        }

        private bool IsSlotInRange(int slot, int[] slotsRange)
        {
            if (slotsRange == null || slotsRange.Length == 0)
                return true;

            for (int i = 0; i + 1 < slotsRange.Length; i += 2)
            {
                int min = Math.Min(slotsRange[i], slotsRange[i + 1]);
                int max = Math.Max(slotsRange[i], slotsRange[i + 1]);
                if (slot >= min && slot <= max)
                    return true;
            }

            return false;
        }

        private uint ResolveEquippedEssencePtr(int equipedIndex)
        {
            var current = _player.GetEquippedItemsDetailed()?
                .FirstOrDefault(e => e != null && e.SlotIndex == equipedIndex);

            if (current == null)
                return 0u;

            if (MemoryProcess.IsValidPointer(current.EssencePtr))
                return current.EssencePtr;

            return current.ItemId != 0u ? _player.GetItemEssenceAddress(current.ItemId) : 0u;
        }
        public NpcUpgradeCandidate FindBestNpcUpgradeCandidate(
            int equiped_index,
            int item_type,
            uint item_major,
            int char_type,
            int[] slots_range = null)
        {
            uint equippedEssence = ResolveEquippedEssencePtr(equiped_index);
            uint baselineEssence = equippedEssence;
            NpcUpgradeCandidate bestCandidate = null;

            var npcs = _player.GetNearbyNpcs()
                .Where(n => n != null && n.NpcServices != null && n.NpcServices.HasSell)
                .OrderBy(n => n.Distance)
                .ToList();

            foreach (var npc in npcs)
            {
                uint serviceId = npc.NpcServices.Sell;
                if (!_player.NpcGetServiceType(serviceId, item_type))
                    continue;

                NpcSellSlotEntry[] entries = _player.NpcGetSellServiceItems(serviceId);
                if (entries == null || entries.Length == 0)
                    continue;

                for (int i = 0; i < entries.Length; i++)
                {
                    var entry = entries[i];
                    if (entry == null || entry.ItemId == 0u || !MemoryProcess.IsValidPointer(entry.EssencePtr))
                        continue;

                    if (item_major != 0u && entry.Major != item_major)
                        continue;

                    if (!IsSlotInRange(entry.Slot, slots_range))
                        continue;

                    if (!_player.CompareItems(baselineEssence, entry.EssencePtr, item_type, char_type))
                        continue;

                    bestCandidate = new NpcUpgradeCandidate
                    {
                        NpcServerId = npc.ServerId,
                        NpcTemplateId = npc.TemplateId,
                        SellServiceId = serviceId,
                        FlatSlotIndex = entry.Index,
                        Bag = entry.Bag,
                        Slot = entry.Slot,
                        ItemId = entry.ItemId,
                        Major = entry.Major,
                        EssencePtr = entry.EssencePtr,
                        EquippedEssencePtr = equippedEssence
                    };

                    baselineEssence = entry.EssencePtr;
                }

                if (bestCandidate != null)
                    return bestCandidate;
            }

            return null;
        }
    }

    public partial class PlayerCore
    {
        private NpcEquipmentUpgradeAdvisor _npcUpgradeAdvisor;

        private NpcEquipmentUpgradeAdvisor NpcUpgradeModule
            => _npcUpgradeAdvisor ?? (_npcUpgradeAdvisor = new NpcEquipmentUpgradeAdvisor(this));

        
    }
}