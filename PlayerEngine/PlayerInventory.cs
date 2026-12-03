using System;
using System.Collections.Generic;

namespace Full_Bot
{
    public class InventoryItemInfo
    {
        public int Slot { get; set; }
        public uint ItemId { get; set; }
        public string Name { get; set; }
        public uint Amount { get; set; }
        public uint MaxAmount { get; set; }
        public uint Price { get; set; }
    }

    public enum EquippedSlotType
    {
        Weapon = 0,
        Cap = 1,
        Colar = 2,
        Manto = 3,
        Armor = 4,
        Cinto = 5,
        Perneira = 6,
        Botas = 7,
        Mangas = 8,
        Ring1 = 9,
        Ring2 = 10,
        Munition = 11,
        Flyer = 12,
        Amuleto = 13,
        Hierograma = 14
    }

    public class EquippedItemInfo
    {
        public EquippedSlotType SlotType { get; set; }
        public string SlotNodeKey { get; set; }
        public uint SlotOffset { get; set; }
        public uint ItemPtr { get; set; }

        public uint ItemId { get; set; }
        public string Name { get; set; }
        public uint MaxAmount { get; set; }
        public uint Level { get; set; }
        public string CraftedBy { get; set; }

        // Campos específicos de arma
        public string WeaponType { get; set; }
        public uint AtkPhysMin { get; set; }
        public uint AtkPhysMax { get; set; }
        public uint AtkMagMin { get; set; }
        public uint AtkMagMax { get; set; }

        // Atributos / defesas / resistências
        public uint Str { get; set; }
        public uint Dex { get; set; }
        public uint Int { get; set; }
        public uint Evasion { get; set; }
        public uint Defense { get; set; }
        public uint DefPhys { get; set; }
        public uint DefMetal { get; set; }
        public uint DefWood { get; set; }
        public uint DefWater { get; set; }
        public uint DefFire { get; set; }
        public uint DefGround { get; set; }
        public uint HpBonus { get; set; }
        public uint MpBonus { get; set; }
        public uint Essence { get; set; }

        // Campos específicos de amuleto / hierograma
        public uint CurrentValue { get; set; }
    }

    public partial class PlayerInventory
    {
        private readonly MemoryProcess _mem;
        private readonly PlayerCore _player;

        public PlayerInventory(MemoryProcess mem, PlayerCore player)
        {
            _mem = mem;
            _player = player;
        }

        private sealed class EquippedSlotSpec
        {
            public EquippedSlotType SlotType;
            public string SlotNodeKey;

            public string IdKey;
            public string NameKey;
            public string MaxKey;
            public string LevelKey;
            public string CraftedByKey;
            public string WeaponTypeKey;

            public string AtkPhysMinKey;
            public string AtkPhysMaxKey;
            public string AtkMagMinKey;
            public string AtkMagMaxKey;

            public string StrKey;
            public string DexKey;
            public string IntKey;
            public string EvasionKey;
            public string DefenseKey;
            public string DefPhysKey;
            public string DefMetalKey;
            public string DefWoodKey;
            public string DefWaterKey;
            public string DefFireKey;
            public string DefGroundKey;
            public string HpKey;
            public string MpKey;
            public string CurrentKey;
            public string Essence;
        }

        public List<InventoryItemInfo> GetBagItems()
            => ReadContainer("inv_items_base", "inv_item_slot_ptr-index-mul-4", "inv_item_id", "inv_item_amount", "inv_item_max", "inv_item_name", 80, "inv_item_price");

        public List<InventoryItemInfo> GetEquippedItems()
        {
            var detailed = GetEquippedItemsDetailed();
            var list = new List<InventoryItemInfo>(detailed.Count);

            for (int i = 0; i < detailed.Count; i++)
            {
                var eq = detailed[i];
                list.Add(new InventoryItemInfo
                {
                    Slot = (int)eq.SlotType,
                    ItemId = eq.ItemId,
                    Name = eq.Name,
                    Amount = eq.ItemId != 0u ? 1u : 0u,
                    MaxAmount = eq.MaxAmount,
                    Price = 0u
                });
            }

            return list;
        }

        public List<EquippedItemInfo> GetEquippedItemsDetailed()
        {
            var result = new List<EquippedItemInfo>();
            uint equipArrayPtr = ResolveEquipArrayPointer();
            if (!MemoryProcess.IsValidPointer(equipArrayPtr))
                return result;

            foreach (var spec in EquippedSlotDefinitions)
            {
                EquippedItemInfo item = ReadEquippedSlot(equipArrayPtr, spec);
                if (item != null)
                    result.Add(item);
            }

            return result;
        }

        public List<InventoryItemInfo> GetQuestItems()
            => ReadContainer("inv_quest_base", "inv_quest_slot_ptr-index-mul-4", "inv_quest_item_id", "inv_quest_item_amount", "inv_quest_item_max", "inv_quest_item_name", 40);

        private static readonly EquippedSlotSpec[] EquippedSlotDefinitions = new[]
        {
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Weapon,
                SlotNodeKey = "equip_slot_weapon",
                IdKey = "equip_item_weapon_id",
                NameKey = "equip_item_weapon_name",
                MaxKey = "equip_item_weapon_max",
                LevelKey = "equip_item_weapon_lvl",
                CraftedByKey = "equip_item_weapon_crafted_by",
                WeaponTypeKey = "equip_item_weapon_typo",
                StrKey = "equip_item_weapon_str",
                IntKey = "equip_item_weapon_int",
                AtkPhysMinKey = "equip_item_weapon_atkFmin",
                AtkPhysMaxKey = "equip_item_weapon_atakFmax",
                AtkMagMinKey = "equip_item_weapon_atakMmin",
                AtkMagMaxKey = "equip_item_weapon_atakMmax",
                Essence = "equip_item_weapon_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Cap,
                SlotNodeKey = "equip_slot_cap",
                IdKey = "equip_item_cap_id",
                NameKey = "equip_item_cap_name",
                MaxKey = "equip_item_cap_max",
                LevelKey = "equip_item_cap_lvl",
                CraftedByKey = "equip_item_cap_crafted_by",
                StrKey = "equip_item_cap_str",
                HpKey = "equip_item_cap_hp",
                MpKey = "equip_item_cap_mp",
                Essence = "equip_item_cap_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Colar,
                SlotNodeKey = "equip_slot_colar",
                IdKey = "equip_item_colar_id",
                NameKey = "equip_item_colar_name",
                MaxKey = "equip_item_colar_max",
                LevelKey = "equip_item_colar_lvl",
                CraftedByKey = "equip_item_colar_crafted_by",
                EvasionKey = "equip_item_colar_esq",
                DefenseKey = "equip_item_colar_def",
                DefMetalKey = "equip_item_colar_defMetal",
                DefWoodKey = "equip_item_colar_defWood",
                DefWaterKey = "equip_item_colar_defWather",
                DefFireKey = "equip_item_colar_defFire",
                DefGroundKey = "equip_item_colar_defGround",
                AtkPhysMinKey = "equip_item_colar_atkFmin",
                AtkPhysMaxKey = "equip_item_colar_atakFmax",
                AtkMagMinKey = "equip_item_colar_atakMmin",
                AtkMagMaxKey = "equip_item_colar_atakMmax",
                Essence = "equip_item_colar_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Manto,
                SlotNodeKey = "equip_slot_manto",
                IdKey = "equip_item_manto_id",
                NameKey = "equip_item_manto_name",
                MaxKey = "equip_item_manto_max",
                LevelKey = "equip_item_manto_lvl",
                CraftedByKey = "equip_item_manto_crafted_by",
                EvasionKey = "equip_item_manto_esq",
                Essence = "equip_item_manto_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Armor,
                SlotNodeKey = "equip_slot_armor",
                IdKey = "equip_item_armor_id",
                NameKey = "equip_item_armor_name",
                MaxKey = "equip_item_armor_max",
                LevelKey = "equip_item_armor_lvl",
                CraftedByKey = "equip_item_armor_crafted_by",
                StrKey = "equip_item_armor_str",
                DexKey = "equip_item_armor_des",
                IntKey = "equip_item_armor_int",
                DefPhysKey = "equip_item_armor_defFisic",
                DefMetalKey = "equip_item_armor_defMetal",
                DefWoodKey = "equip_item_armor_defWood",
                DefWaterKey = "equip_item_armor_defWather",
                DefFireKey = "equip_item_armor_defFire",
                DefGroundKey = "equip_item_armor_defGround",
                Essence = "equip_item_armor_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Cinto,
                SlotNodeKey = "equip_slot_cinto",
                IdKey = "equip_item_cinto_id",
                NameKey = "equip_item_cinto_name",
                MaxKey = "equip_item_cinto_max",
                LevelKey = "equip_item_cinto_lvl",
                CraftedByKey = "equip_item_cinto_crafted_by",
                EvasionKey = "equip_item_cinto_esq",
                DefenseKey = "equip_item_cinto_def",
                DefMetalKey = "equip_item_cinto_defMetal",
                DefWoodKey = "equip_item_cinto_defWood",
                DefWaterKey = "equip_item_cinto_defWather",
                DefFireKey = "equip_item_cinto_defFire",
                DefGroundKey = "equip_item_cinto_defGround",
                AtkPhysMinKey = "equip_item_cinto_atkFmin",
                AtkPhysMaxKey = "equip_item_cinto_atakFmax",
                AtkMagMinKey = "equip_item_cinto_atakMmin",
                AtkMagMaxKey = "equip_item_cinto_atakMmax",
                Essence = "equip_item_cinto_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Perneira,
                SlotNodeKey = "equip_slot_perneira",
                IdKey = "equip_item_perneira_id",
                NameKey = "equip_item_perneira_name",
                MaxKey = "equip_item_perneira_max",
                LevelKey = "equip_item_perneira_lvl",
                CraftedByKey = "equip_item_perneira_crafted_by",
                StrKey = "equip_item_perneira_str",
                DexKey = "equip_item_perneira_des",
                IntKey = "equip_item_perneira_int",
                DefPhysKey = "equip_item_perneira_defFisic",
                DefMetalKey = "equip_item_perneira_defMetal",
                DefWoodKey = "equip_item_perneira_defWood",
                DefWaterKey = "equip_item_perneira_defWather",
                DefFireKey = "equip_item_perneira_defFire",
                DefGroundKey = "equip_item_perneira_defGround",
                Essence = "equip_item_perneira_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Botas,
                SlotNodeKey = "equip_slot_botas",
                IdKey = "equip_item_botas_id",
                NameKey = "equip_item_botas_name",
                MaxKey = "equip_item_botas_max",
                LevelKey = "equip_item_botas_lvl",
                CraftedByKey = "equip_item_botas_crafted_by",
                StrKey = "equip_item_botas_str",
                DexKey = "equip_item_botas_des",
                IntKey = "equip_item_botas_int",
                DefPhysKey = "equip_item_botas_defFisic",
                DefMetalKey = "equip_item_botas_defMetal",
                DefWoodKey = "equip_item_botas_defWood",
                DefWaterKey = "equip_item_botas_defWather",
                DefFireKey = "equip_item_botas_defFire",
                DefGroundKey = "equip_item_botas_defGround",
                Essence = "equip_item_botas_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Mangas,
                SlotNodeKey = "equip_slot_mangas",
                IdKey = "equip_item_mangas_id",
                NameKey = "equip_item_mangas_name",
                MaxKey = "equip_item_mangas_max",
                LevelKey = "equip_item_mangas_lvl",
                CraftedByKey = "equip_item_mangas_crafted_by",
                StrKey = "equip_item_mangas_str",
                DexKey = "equip_item_mangas_des",
                IntKey = "equip_item_mangas_int",
                DefPhysKey = "equip_item_mangas_defFisic",
                DefMetalKey = "equip_item_mangas_defMetal",
                DefWoodKey = "equip_item_mangas_defWood",
                DefWaterKey = "equip_item_mangas_defWather",
                DefFireKey = "equip_item_mangas_defFire",
                DefGroundKey = "equip_item_mangas_defGround",
                Essence = "equip_item_mangas_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Ring1,
                SlotNodeKey = "equip_slot_ring1",
                IdKey = "equip_item_ring1_id",
                NameKey = "equip_item_ring1_name",
                MaxKey = "equip_item_ring1_max",
                LevelKey = "equip_item_ring1_lvl",
                CraftedByKey = "equip_item_ring1_crafted_by",
                AtkPhysMinKey = "equip_item_ring1_atakF",
                AtkMagMinKey = "equip_item_ring1_atakM",
                Essence = "equip_item_ring1_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Ring2,
                SlotNodeKey = "equip_slot_ring2",
                IdKey = "equip_item_ring2_id",
                NameKey = "equip_item_ring2_name",
                MaxKey = "equip_item_ring2_max",
                LevelKey = "equip_item_ring2_lvl",
                CraftedByKey = "equip_item_ring2_crafted_by",
                AtkPhysMinKey = "equip_item_ring2_atakF",
                AtkMagMinKey = "equip_item_ring2_atakM",
                Essence = "equip_item_ring2_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Munition,
                SlotNodeKey = "equip_slot_munition",
                IdKey = "equip_item_munition_id",
                NameKey = "equip_item_munition_name",
                MaxKey = "equip_item_munition_max",
                CraftedByKey = "equip_item_munition_crafted_by",
                AtkPhysMinKey = "equip_item_munition_atakF",
                Essence = "equip_item_munition_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Flyer,
                SlotNodeKey = "equip_slot_flyer",
                IdKey = "equip_item_flyer_id",
                NameKey = "equip_item_flyer_name",
                MaxKey = "equip_item_flyer_max",
                LevelKey = "equip_item_flyer_lvl",
                CraftedByKey = "equip_item_flyer_crafted_by",
                Essence = "equip_item_flyer_essence_ptr"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Amuleto,
                SlotNodeKey = "equip_slot_amuleto",
                IdKey = "equip_item_amuleto_id",
                NameKey = "equip_item_amuleto_name",
                MaxKey = "equip_item_amuleto_max",
                CurrentKey = "equip_item_amuleto_current"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Hierograma,
                SlotNodeKey = "equip_slot_hierograma",
                IdKey = "equip_item_hierograma_id",
                NameKey = "equip_item_hierograma_name",
                MaxKey = "equip_item_hierograma_max",
                CurrentKey = "equip_item_hierograma_current"
            }
        };

        private uint ResolveEquipArrayPointer()
        {
            uint pBase = _player != null ? _player.Base : 0u;
            if (!MemoryProcess.IsValidPointer(pBase))
                return 0u;

            uint equipBase = _mem.ReadUIntFromNodeAtBase(pBase, "equip_base");
            if (!MemoryProcess.IsValidPointer(equipBase))
                return 0u;

            uint equipArrayOff = _mem.GetNodeOffset("equip_array");
            uint equipArrayPtr = _mem.ReadUInt(unchecked(equipBase + equipArrayOff));
            return MemoryProcess.IsValidPointer(equipArrayPtr) ? equipArrayPtr : 0u;
        }

        private EquippedItemInfo ReadEquippedSlot(uint equipArrayPtr, EquippedSlotSpec spec)
        {
            if (spec == null || string.IsNullOrWhiteSpace(spec.SlotNodeKey))
                return null;

            if (_mem.GetNode(spec.SlotNodeKey) == null)
                return null;

            uint slotOffset = _mem.GetNodeOffset(spec.SlotNodeKey);
            uint itemPtr = _mem.ReadUInt(unchecked(equipArrayPtr + slotOffset));
            if (!MemoryProcess.IsValidPointer(itemPtr))
                return null;

            uint itemId = ReadNodeUIntAtItem(itemPtr, spec.IdKey);
            if (itemId == 0u)
                return null;

            return new EquippedItemInfo
            {
                SlotType = spec.SlotType,
                SlotNodeKey = spec.SlotNodeKey,
                SlotOffset = slotOffset,
                ItemPtr = itemPtr,
                ItemId = itemId,
                Name = ReadNodeUnicodeStringAtItem(itemPtr, spec.NameKey, 100),
                MaxAmount = ReadNodeUIntAtItem(itemPtr, spec.MaxKey),
                Level = ReadNodeUIntAtItem(itemPtr, spec.LevelKey),
                CraftedBy = ReadNodeUnicodeStringAtItem(itemPtr, spec.CraftedByKey, 32),
                WeaponType = ReadNodeUnicodeStringAtItem(itemPtr, spec.WeaponTypeKey, 100),
                AtkPhysMin = ReadNodeUIntAtItem(itemPtr, spec.AtkPhysMinKey),
                AtkPhysMax = ReadNodeUIntAtItem(itemPtr, spec.AtkPhysMaxKey),
                AtkMagMin = ReadNodeUIntAtItem(itemPtr, spec.AtkMagMinKey),
                AtkMagMax = ReadNodeUIntAtItem(itemPtr, spec.AtkMagMaxKey),
                Str = ReadNodeUIntAtItem(itemPtr, spec.StrKey),
                Dex = ReadNodeUIntAtItem(itemPtr, spec.DexKey),
                Int = ReadNodeUIntAtItem(itemPtr, spec.IntKey),
                Evasion = ReadNodeUIntAtItem(itemPtr, spec.EvasionKey),
                Defense = ReadNodeUIntAtItem(itemPtr, spec.DefenseKey),
                DefPhys = ReadNodeUIntAtItem(itemPtr, spec.DefPhysKey),
                DefMetal = ReadNodeUIntAtItem(itemPtr, spec.DefMetalKey),
                DefWood = ReadNodeUIntAtItem(itemPtr, spec.DefWoodKey),
                DefWater = ReadNodeUIntAtItem(itemPtr, spec.DefWaterKey),
                DefFire = ReadNodeUIntAtItem(itemPtr, spec.DefFireKey),
                DefGround = ReadNodeUIntAtItem(itemPtr, spec.DefGroundKey),
                HpBonus = ReadNodeUIntAtItem(itemPtr, spec.HpKey),
                MpBonus = ReadNodeUIntAtItem(itemPtr, spec.MpKey),
                CurrentValue = ReadNodeUIntAtItem(itemPtr, spec.CurrentKey),
                Essence = ReadNodeUIntAtItem(itemPtr, spec.Essence)
            };
        }

        private uint ReadNodeUIntAtItem(uint itemPtr, string nodeKey)
        {
            if (string.IsNullOrWhiteSpace(nodeKey) || !MemoryProcess.IsValidPointer(itemPtr))
                return 0u;

            if (_mem.GetNode(nodeKey) == null)
                return 0u;

            uint off = _mem.GetNodeOffset(nodeKey);
            return _mem.ReadUInt(unchecked(itemPtr + off));
        }

        private string ReadNodeUnicodeStringAtItem(uint itemPtr, string nodeKey, int maxChars)
        {
            uint strAddr = ResolveStringAddressAtItem(itemPtr, nodeKey);
            if (!MemoryProcess.IsValidPointer(strAddr))
                return string.Empty;

            string text = _mem.ReadUnicodeString(strAddr, maxChars);
            return string.IsNullOrWhiteSpace(text) ? string.Empty : text.Trim();
        }

        private uint FindArrayOffset(CtEntryNode baseNode)
        {
            if (baseNode?.Children == null) return 0u;

            foreach (var child in baseNode.Children)
            {
                if (child == null) continue;
                if (child.Key.Contains("array") && !child.HasFormula)
                {
                    var offs = child.GetLocalOffsetsUInt();
                    if (offs != null && offs.Length > 0)
                        return offs[0];
                }
            }

            return 0u;
        }

        private List<InventoryItemInfo> ReadContainer(
            string baseKey,
            string slotArrayKey,
            string idKey,
            string amountKey,
            string maxKey,
            string nameKey,
            int maxSlots,
            string priceKey = null)
        {
            var list = new List<InventoryItemInfo>();
            uint pBase = _player.Base;
            if (!MemoryProcess.IsValidPointer(pBase)) return list;

            uint invBase = _mem.ReadUIntFromNodeAtBase(pBase, baseKey);
            if (!MemoryProcess.IsValidPointer(invBase)) return list;

            var baseNode = _mem.GetNode(baseKey);
            var slotNode = _mem.GetNode(slotArrayKey);
            if (slotNode == null) return list;

            uint arrayPtrOff = FindArrayOffset(baseNode);
            if (arrayPtrOff == 0u) return list;

            uint arrayPtr = _mem.ReadUInt(invBase + arrayPtrOff);
            if (!MemoryProcess.IsValidPointer(arrayPtr)) return list;

            uint idOff = _mem.GetNodeOffset(idKey);
            uint amountOff = _mem.GetNodeOffset(amountKey);
            uint maxOff = _mem.GetNodeOffset(maxKey);
            bool hasPrice = !string.IsNullOrWhiteSpace(priceKey) && _mem.GetNode(priceKey) != null;
            uint priceOff = hasPrice ? _mem.GetNodeOffset(priceKey) : 0u;

            for (int i = 0; i < maxSlots; i++)
            {
                uint itemPtr = _mem.ReadUInt(arrayPtr + slotNode.EvaluateFormula((uint)i));
                if (!MemoryProcess.IsValidPointer(itemPtr)) continue;

                uint itemId = _mem.ReadUInt(itemPtr + idOff);
                if (itemId == 0u) continue;

                list.Add(new InventoryItemInfo
                {
                    Slot = i,
                    ItemId = itemId,
                    Amount = _mem.ReadUInt(itemPtr + amountOff),
                    MaxAmount = _mem.ReadUInt(itemPtr + maxOff),
                    Price = hasPrice ? _mem.ReadUInt(itemPtr + priceOff) : 0u,
                    Name = _mem.ReadUnicodeStringByChain(itemPtr, nameKey, 48)
                });
            }

            return list;
        }
        private uint ResolveStringAddressAtItem(uint itemPtr, string nodeKey)
        {
            if (string.IsNullOrWhiteSpace(nodeKey) || !MemoryProcess.IsValidPointer(itemPtr))
                return 0u;

            var node = _mem.GetNode(nodeKey);
            if (node == null)
                return 0u;

            var offs = node.GetLocalOffsetsUInt();
            if (offs == null || offs.Length == 0)
                return 0u;

            uint current = itemPtr;

            for (int i = 0; i < offs.Length; i++)
            {
                uint addr = unchecked(current + offs[i]);
                if (!MemoryProcess.IsValidPointer(addr))
                    return 0u;

                bool isLast = (i == offs.Length - 1);
                if (isLast)
                    return addr;

                current = _mem.ReadUInt(addr);
                if (!MemoryProcess.IsValidPointer(current))
                    return 0u;
            }

            return 0u;
        }
    }
}