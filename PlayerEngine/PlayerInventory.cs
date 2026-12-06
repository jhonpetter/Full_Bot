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
        Weapon = 0,     // 0x00 / 4
        Cap = 1,        // 0x04 / 4
        Colar = 2,      // 0x08 / 4
        Manto = 3,      // 0x0C / 4
        Armor = 4,      // 0x10 / 4
        Cinto = 5,      // 0x14 / 4
        Perneira = 6,   // 0x18 / 4
        Botas = 7,      // 0x1C / 4
        Mangas = 8,     // 0x20 / 4
        Ring1 = 9,      // 0x24 / 4
        Ring2 = 10,     // 0x28 / 4
        Munition = 11,  // 0x2C / 4
        Flyer = 12,     // 0x30 / 4
        Amuleto = 20,   // 0x50 / 4
        Hierograma = 21 // 0x54 / 4
    }

    public class EquippedItemInfo
    {
        public EquippedSlotType SlotType { get; set; }
        public int SlotIndex { get; set; }
        public string SlotNodeKey { get; set; }
        public uint SlotOffset { get; set; }
        public uint ItemPtr { get; set; }
        public uint EssencePtr { get; set; }

        public uint ItemId { get; set; }
        public string Name { get; set; }
        public uint MaxAmount { get; set; }
        public uint Level { get; set; }
        public uint Grade { get; set; }
        public uint GradeMin { get; set; }
        public uint GradeMax { get; set; }
        public string CraftedBy { get; set; }

        // Campos específicos de arma
        public string WeaponType { get; set; }
        public uint AtkPhysMin { get; set; }
        public uint AtkPhysMax { get; set; }
        public uint AtkMagMin { get; set; }
        public uint AtkMagMax { get; set; }

        // Atributos / defesas / resistências (lidos da Essence)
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
            public string EssencePtrKey;

            public string IdKey;
            public string NameKey;
            public string MaxKey;
            public string LevelKey;
            public string GradeKey;
            public string GradeMinKey;
            public string GradeMaxKey;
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
                EssencePtrKey = "equip_item_weapon_essence_ptr",
                IdKey = "equip_item_weapon_id",
                NameKey = "equip_item_weapon_name",
                MaxKey = "equip_item_weapon_max",
                LevelKey = "equip_item_weapon_lvl",
                GradeKey = "equip_item_weapon_grade",
                CraftedByKey = "equip_item_weapon_crafted_by",
                WeaponTypeKey = "equip_item_weapon_typo",
                StrKey = "equip_item_weapon_str",
                DexKey = "equip_item_weapon_des",
                IntKey = "equip_item_weapon_int",
                AtkPhysMinKey = "equip_item_weapon_atkFmin",
                AtkPhysMaxKey = "equip_item_weapon_atakFmax",
                AtkMagMinKey = "equip_item_weapon_atakMmin",
                AtkMagMaxKey = "equip_item_weapon_atakMmax"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Cap,
                SlotNodeKey = "equip_slot_cap",
                EssencePtrKey = "equip_item_cap_essence_ptr",
                IdKey = "equip_item_cap_id",
                NameKey = "equip_item_cap_name",
                MaxKey = "equip_item_cap_max",
                LevelKey = "equip_item_cap_lvl",
                CraftedByKey = "equip_item_cap_crafted_by",
                StrKey = "equip_item_cap_str",
                HpKey = "equip_item_cap_hp",
                MpKey = "equip_item_cap_mp"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Colar,
                SlotNodeKey = "equip_slot_colar",
                EssencePtrKey = "equip_item_colar_essence_ptr",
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
                AtkMagMaxKey = "equip_item_colar_atakMmax"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Manto,
                SlotNodeKey = "equip_slot_manto",
                EssencePtrKey = "equip_item_manto_essence_ptr",
                IdKey = "equip_item_manto_id",
                NameKey = "equip_item_manto_name",
                MaxKey = "equip_item_manto_max",
                LevelKey = "equip_item_manto_lvl",
                CraftedByKey = "equip_item_manto_crafted_by",
                EvasionKey = "equip_item_manto_esq"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Armor,
                SlotNodeKey = "equip_slot_armor",
                EssencePtrKey = "equip_item_armor_essence_ptr",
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
                DefGroundKey = "equip_item_armor_defGround"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Cinto,
                SlotNodeKey = "equip_slot_cinto",
                EssencePtrKey = "equip_item_cinto_essence_ptr",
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
                AtkMagMaxKey = "equip_item_cinto_atakMmax"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Perneira,
                SlotNodeKey = "equip_slot_perneira",
                EssencePtrKey = "equip_item_perneira_essence_ptr",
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
                DefGroundKey = "equip_item_perneira_defGround"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Botas,
                SlotNodeKey = "equip_slot_botas",
                EssencePtrKey = "equip_item_botas_essence_ptr",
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
                DefGroundKey = "equip_item_botas_defGround"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Mangas,
                SlotNodeKey = "equip_slot_mangas",
                EssencePtrKey = "equip_item_mangas_essence_ptr",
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
                DefGroundKey = "equip_item_mangas_defGround"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Ring1,
                SlotNodeKey = "equip_slot_ring1",
                EssencePtrKey = "equip_item_ring1_essence_ptr",
                IdKey = "equip_item_ring1_id",
                NameKey = "equip_item_ring1_name",
                MaxKey = "equip_item_ring1_max",
                LevelKey = "equip_item_ring1_lvl",
                CraftedByKey = "equip_item_ring1_crafted_by",
                AtkPhysMinKey = "equip_item_ring1_atakF",
                AtkMagMinKey = "equip_item_ring1_atakM"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Ring2,
                SlotNodeKey = "equip_slot_ring2",
                EssencePtrKey = "equip_item_ring2_essence_ptr",
                IdKey = "equip_item_ring2_id",
                NameKey = "equip_item_ring2_name",
                MaxKey = "equip_item_ring2_max",
                LevelKey = "equip_item_ring2_lvl",
                CraftedByKey = "equip_item_ring2_crafted_by",
                AtkPhysMinKey = "equip_item_ring2_atakF",
                AtkMagMinKey = "equip_item_ring2_atakM"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Munition,
                SlotNodeKey = "equip_slot_munition",
                EssencePtrKey = "equip_item_munition_essence_ptr",
                IdKey = "equip_item_munition_id",
                NameKey = "equip_item_munition_name",
                MaxKey = "equip_item_munition_max",
                GradeMinKey = "equip_item_munition_grademin",
                GradeMaxKey = "equip_item_munition_grademax",
                CraftedByKey = "equip_item_munition_crafted_by",
                AtkPhysMinKey = "equip_item_munition_atakF"
            },
            new EquippedSlotSpec
            {
                SlotType = EquippedSlotType.Flyer,
                SlotNodeKey = "equip_slot_flyer",
                IdKey = "equip_item_flyer_id",
                NameKey = "equip_item_flyer_name",
                MaxKey = "equip_item_flyer_max",
                LevelKey = "equip_item_flyer_lvl",
                CraftedByKey = "equip_item_flyer_crafted_by"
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
            int computedIndex = (int)(slotOffset / 4u);

            if ((int)spec.SlotType != computedIndex)
                return null;

            uint itemPtr = _mem.ReadUInt(unchecked(equipArrayPtr + slotOffset));
            if (!MemoryProcess.IsValidPointer(itemPtr))
                return null;

            uint essencePtr = !string.IsNullOrWhiteSpace(spec.EssencePtrKey)
                ? _mem.ReadUIntFromNodeAtBase(itemPtr, spec.EssencePtrKey)
                : 0u;

            uint statsBase = MemoryProcess.IsValidPointer(essencePtr) ? essencePtr : itemPtr;

            uint itemId = _mem.ReadUIntFromNodeAtBase(statsBase, spec.IdKey);
            if (itemId == 0u)
                return null;

            uint gradeMin = _mem.ReadUIntFromNodeAtBase(statsBase, spec.GradeMinKey);
            uint gradeMax = _mem.ReadUIntFromNodeAtBase(statsBase, spec.GradeMaxKey);
            uint grade = _mem.ReadUIntFromNodeAtBase(statsBase, spec.GradeKey);
            if (grade == 0u && gradeMin != 0u)
                grade = gradeMin;

            string itemName = MemoryProcess.IsValidPointer(essencePtr)
                ? ReadDirectNameFromEssence(essencePtr, spec.NameKey, 32)
                : ReadTrimmedUnicodeChain(itemPtr, spec.NameKey, 32);

            return new EquippedItemInfo
            {
                SlotType = spec.SlotType,
                SlotIndex = computedIndex,
                SlotNodeKey = spec.SlotNodeKey,
                SlotOffset = slotOffset,
                ItemPtr = itemPtr,
                EssencePtr = essencePtr,
                ItemId = itemId,
                Name = itemName,
                MaxAmount = _mem.ReadUIntFromNodeAtBase(statsBase, spec.MaxKey),
                Level = _mem.ReadUIntFromNodeAtBase(statsBase, spec.LevelKey),
                Grade = grade,
                GradeMin = gradeMin,
                GradeMax = gradeMax,
                CraftedBy = ReadTrimmedUnicodeChain(itemPtr, spec.CraftedByKey, 32),
                WeaponType = ReadTrimmedUnicodeChain(statsBase, spec.WeaponTypeKey, 100),
                AtkPhysMin = _mem.ReadUIntFromNodeAtBase(statsBase, spec.AtkPhysMinKey),
                AtkPhysMax = _mem.ReadUIntFromNodeAtBase(statsBase, spec.AtkPhysMaxKey),
                AtkMagMin = _mem.ReadUIntFromNodeAtBase(statsBase, spec.AtkMagMinKey),
                AtkMagMax = _mem.ReadUIntFromNodeAtBase(statsBase, spec.AtkMagMaxKey),
                Str = _mem.ReadUIntFromNodeAtBase(statsBase, spec.StrKey),
                Dex = _mem.ReadUIntFromNodeAtBase(statsBase, spec.DexKey),
                Int = _mem.ReadUIntFromNodeAtBase(statsBase, spec.IntKey),
                Evasion = _mem.ReadUIntFromNodeAtBase(statsBase, spec.EvasionKey),
                Defense = _mem.ReadUIntFromNodeAtBase(statsBase, spec.DefenseKey),
                DefPhys = _mem.ReadUIntFromNodeAtBase(statsBase, spec.DefPhysKey),
                DefMetal = _mem.ReadUIntFromNodeAtBase(statsBase, spec.DefMetalKey),
                DefWood = _mem.ReadUIntFromNodeAtBase(statsBase, spec.DefWoodKey),
                DefWater = _mem.ReadUIntFromNodeAtBase(statsBase, spec.DefWaterKey),
                DefFire = _mem.ReadUIntFromNodeAtBase(statsBase, spec.DefFireKey),
                DefGround = _mem.ReadUIntFromNodeAtBase(statsBase, spec.DefGroundKey),
                HpBonus = _mem.ReadUIntFromNodeAtBase(statsBase, spec.HpKey),
                MpBonus = _mem.ReadUIntFromNodeAtBase(statsBase, spec.MpKey),
                CurrentValue = _mem.ReadUIntFromNodeAtBase(itemPtr, spec.CurrentKey)
            };
        }

        private string ReadDirectNameFromEssence(uint essencePtr, string nameNodeKey, int maxChars)
        {
            if (!MemoryProcess.IsValidPointer(essencePtr) || string.IsNullOrWhiteSpace(nameNodeKey))
                return string.Empty;

            if (_mem.GetNode(nameNodeKey) == null)
                return string.Empty;

            uint nameOffset = _mem.GetNodeOffset(nameNodeKey);
            uint nameAddr = unchecked(essencePtr + nameOffset);
            if (!MemoryProcess.IsValidPointer(nameAddr))
                return string.Empty;

            string text = _mem.ReadUnicodeString(nameAddr, maxChars);
            return string.IsNullOrWhiteSpace(text) ? string.Empty : text.Trim();
        }

        private string ReadTrimmedUnicodeChain(uint startPtr, string nodeKey, int maxChars)
        {
            if (string.IsNullOrWhiteSpace(nodeKey) || !MemoryProcess.IsValidPointer(startPtr))
                return string.Empty;

            string text = _mem.ReadUnicodeStringByChain(startPtr, nodeKey, maxChars);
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
            uint pBase = _player != null ? _player.Base : 0u;
            if (!MemoryProcess.IsValidPointer(pBase)) return list;

            uint invBase = _mem.ReadUIntFromNodeAtBase(pBase, baseKey);
            if (!MemoryProcess.IsValidPointer(invBase)) return list;

            var baseNode = _mem.GetNode(baseKey);
            var slotNode = _mem.GetNode(slotArrayKey);
            if (slotNode == null) return list;

            uint arrayPtrOff = FindArrayOffset(baseNode);
            if (arrayPtrOff == 0u) return list;

            uint arrayPtr = _mem.ReadUInt(unchecked(invBase + arrayPtrOff));
            if (!MemoryProcess.IsValidPointer(arrayPtr)) return list;

            uint idOff = _mem.GetNodeOffset(idKey);
            uint amountOff = _mem.GetNodeOffset(amountKey);
            uint maxOff = _mem.GetNodeOffset(maxKey);
            bool hasPrice = !string.IsNullOrWhiteSpace(priceKey) && _mem.GetNode(priceKey) != null;
            uint priceOff = hasPrice ? _mem.GetNodeOffset(priceKey) : 0u;

            for (int i = 0; i < maxSlots; i++)
            {
                uint itemPtr = _mem.ReadUInt(unchecked(arrayPtr + slotNode.EvaluateFormula((uint)i)));
                if (!MemoryProcess.IsValidPointer(itemPtr)) continue;

                uint itemId = _mem.ReadUInt(unchecked(itemPtr + idOff));
                if (itemId == 0u) continue;

                list.Add(new InventoryItemInfo
                {
                    Slot = i,
                    ItemId = itemId,
                    Amount = _mem.ReadUInt(unchecked(itemPtr + amountOff)),
                    MaxAmount = _mem.ReadUInt(unchecked(itemPtr + maxOff)),
                    Price = hasPrice ? _mem.ReadUInt(unchecked(itemPtr + priceOff)) : 0u,
                    Name = _mem.ReadUnicodeStringByChain(itemPtr, nameKey, 48).Trim()
                });
            }

            return list;
        }
    }
}