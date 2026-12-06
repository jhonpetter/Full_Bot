using System;

namespace Full_Bot
{
    public sealed class NpcSellSlotEntry
    {
        public int Index { get; set; }
        public int Bag { get; set; }
        public int Slot { get; set; }
        public uint ItemId { get; set; }
        public uint Major { get; set; }
        public uint EssencePtr { get; set; }

        // Acesso direto estilo [item_id, major, essence_ptr]
        public uint this[int i]
        {
            get
            {
                if (i == 0) return ItemId;
                if (i == 1) return Major;
                if (i == 2) return EssencePtr;
                throw new IndexOutOfRangeException();
            }
        }
    }

    public sealed class NpcServices
    {
        private readonly MemoryProcess _mem;
        private readonly PlayerCore _player;

        public NpcServices(MemoryProcess mem, PlayerCore player)
        {
            _mem = mem ?? throw new ArgumentNullException(nameof(mem));
            _player = player ?? throw new ArgumentNullException(nameof(player));
        }

        private uint LerUIntPorChave(uint baseAddr, string nodeKey)
        {
            if (!MemoryProcess.IsValidPointer(baseAddr) || string.IsNullOrWhiteSpace(nodeKey))
                return 0u;

            if (_mem.GetNode(nodeKey) == null)
                return 0u;

            uint off = _mem.GetNodeOffset(nodeKey);
            return _mem.ReadUInt(unchecked(baseAddr + off));
        }

        private uint ObterMajorPorTipo(uint essencePtr, int dataType)
        {
            if (!MemoryProcess.IsValidPointer(essencePtr))
                return 0u;

            string majorKey = null;
            if (dataType == 4) majorKey = "equip_item_weapon_major";
            else if (dataType == 7) majorKey = "equip_item_armor_major";
            else if (dataType == 10) majorKey = "equip_item_ring1_major";
            else if (dataType == 171) majorKey = "equip_item_colar_major";
            else if (dataType == 234) majorKey = "equip_item_cinto_major";
            else if (dataType == 369) majorKey = "equip_item_manto_major";
            else majorKey = "equip_item_cap_major";

            if (!string.IsNullOrWhiteSpace(majorKey) && _mem.GetNode(majorKey) != null)
                return LerUIntPorChave(essencePtr, majorKey);

            return LerUIntPorChave(essencePtr, "item_essence_major");
        }

        /// <summary>
        /// Se service_id == 0 retorna false.
        /// Se item_type == 0 mas service_id existe retorna true.
        /// Caso contrário, lê o serviço, pega um item do serviço via GetItemEssenceData e compara o tipo retornado com item_type.
        /// </summary>
        public bool NpcGetServiceType(uint service_id, int item_type)
        {
            if (service_id == 0u)
                return false;

            uint[] serviceData = _player.GetItemEssenceData(service_id);
            uint servicePtr = (serviceData != null && serviceData.Length > 0) ? serviceData[0] : 0u;
            if (!MemoryProcess.IsValidPointer(servicePtr))
                return false;

            if (item_type == 0)
                return true;

            NpcSellSlotEntry[] slots = NpcGetSellServiceItems(service_id);
            if (slots == null)
                return false;

            for (int i = 0; i < slots.Length; i++)
            {
                uint sampleItemId = slots[i].ItemId;
                if (sampleItemId == 0u)
                    continue;

                uint[] itemData = _player.GetItemEssenceData(sampleItemId);
                if (itemData != null && itemData.Length > 1)
                {
                    int essenceType = unchecked((int)itemData[1]);
                    return essenceType == item_type;
                }
            }

            return false;
        }
        public NpcSellSlotEntry[] NpcGetSellServiceItems(uint service_id)
        {
            const int numBags = 8;
            const int slotsPerBag = 32;
            var result = new NpcSellSlotEntry[numBags * slotsPerBag];

            for (int idx = 0; idx < result.Length; idx++)
            {
                result[idx] = new NpcSellSlotEntry
                {
                    Index = idx,
                    Bag = idx / slotsPerBag,
                    Slot = idx % slotsPerBag,
                    ItemId = 0u,
                    Major = 0u,
                    EssencePtr = 0u
                };
            }

            if (service_id == 0u)
                return result;

            uint[] serviceData = _player.GetItemEssenceData(service_id);
            uint servicePtr = (serviceData != null && serviceData.Length > 0) ? serviceData[0] : 0u;
            if (!MemoryProcess.IsValidPointer(servicePtr))
                return result;

            uint bagHeaderOff = _mem.GetNode("npc_sell_bag_header") != null ? _mem.GetNodeOffset("npc_sell_bag_header") : 0u;
            uint bagTitleSize = _mem.GetNode("npc_sell_bag_title_size") != null ? _mem.GetNodeOffset("npc_sell_bag_title_size") : 0u;
            uint slotStride = _mem.GetNode("npc_sell_slot_stride") != null ? _mem.GetNodeOffset("npc_sell_slot_stride") : 0u;
            uint slotItemOff = _mem.GetNode("npc_sell_slot_item_id") != null ? _mem.GetNodeOffset("npc_sell_slot_item_id") : 0u;

            if (slotStride == 0u)
                return result;

            uint bagTotalSize = bagTitleSize + (slotsPerBag * slotStride);

            for (int bag = 0; bag < numBags; bag++)
            {
                uint pBag = unchecked(servicePtr + bagHeaderOff + (uint)(bag * bagTotalSize));

                for (int slot = 0; slot < slotsPerBag; slot++)
                {
                    int flatIndex = (bag * slotsPerBag) + slot;
                    uint slotAddr = unchecked(pBag + bagTitleSize + (uint)(slot * slotStride) + slotItemOff);
                    uint itemId = _mem.ReadUInt(slotAddr);

                    if (itemId == 0u)
                        continue;

                    uint[] essenceInfo = _player.GetItemEssenceData(itemId);
                    uint essencePtr = (essenceInfo != null && essenceInfo.Length > 0) ? essenceInfo[0] : 0u;
                    int dataType = (essenceInfo != null && essenceInfo.Length > 1) ? unchecked((int)essenceInfo[1]) : 0;
                    uint major = ObterMajorPorTipo(essencePtr, dataType);

                    result[flatIndex].ItemId = itemId;
                    result[flatIndex].Major = major;
                    result[flatIndex].EssencePtr = essencePtr;
                }
            }

            return result;
        }
    }

    public partial class PlayerCore
    {
        private NpcServices _npcServices;

        private NpcServices NpcServiceModule
        {
            get
            {
                if (_npcServices == null)
                    _npcServices = new NpcServices(_mem, this);
                return _npcServices;
            }
        }
        
    }
}