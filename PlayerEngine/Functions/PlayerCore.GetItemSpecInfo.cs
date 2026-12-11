using System;

namespace Full_Bot
{


    /// <summary>
    /// Resultado da análise de especificação de um item na Essence.
    /// Quando inválido ou fora dos critérios, todos os campos ficam zerados.
    /// </summary>
    public sealed class ItemSpecInfo
    {
        public uint ItemId { get; set; }
        public uint EssencePtr { get; set; }
        public int RawDataType { get; set; }
        public uint EssenceTypeCode { get; set; }
        public NpcItemType ItemType { get; set; }
        public NpcItemMajor ItemMajor { get; set; }
        public CharBuildType BuildType { get; set; }
        public bool IsValid { get; set; }

        public ItemSpecInfo()
        {
        }

        public ItemSpecInfo(NpcItemType itemType, NpcItemMajor itemMajor, CharBuildType buildType)
        {
            ItemType = itemType;
            ItemMajor = itemMajor;
            BuildType = buildType;
            RawDataType = (int)itemType;
            IsValid = true;
        }

        public static ItemSpecInfo Zero()
        {
            return new ItemSpecInfo
            {
                ItemId = 0u,
                EssencePtr = 0u,
                RawDataType = 0,
                EssenceTypeCode = 0u,
                ItemType = default(NpcItemType),
                ItemMajor = default(NpcItemMajor),
                BuildType = default(CharBuildType),
                IsValid = false
            };
        }
    }

    public sealed class ItemSpecAnalyzer
    {
        private readonly MemoryProcess _mem;
        private readonly PlayerCore _player;

        public ItemSpecAnalyzer(MemoryProcess mem, PlayerCore player)
        {
            _mem = mem ?? throw new ArgumentNullException(nameof(mem));
            _player = player ?? throw new ArgumentNullException(nameof(player));
        }

        private uint ReadUIntSafe(uint essencePtr, string nodeKey)
        {
            if (!MemoryProcess.IsValidPointer(essencePtr) || string.IsNullOrWhiteSpace(nodeKey))
                return 0u;

            if (_mem.GetNode(nodeKey) == null)
                return 0u;

            uint offset = _mem.GetNodeOffset(nodeKey);
            return _mem.ReadUInt(unchecked(essencePtr + offset));
        }

        private uint ReadFirstExistingTypeCode(uint essencePtr, params string[] nodeKeys)
        {
            if (!MemoryProcess.IsValidPointer(essencePtr) || nodeKeys == null)
                return 0u;

            for (int i = 0; i < nodeKeys.Length; i++)
            {
                string key = nodeKeys[i];
                if (!string.IsNullOrWhiteSpace(key) && _mem.GetNode(key) != null)
                {
                    uint val = ReadUIntSafe(essencePtr, key);
                    if (val != 0u)
                        return val;
                }
            }

            return 0u;
        }

        private NpcItemMajor ResolveItemMajor(uint essencePtr, NpcItemType itemType)
        {
            // Na Essence do PW, o offset 0x00 é o ID do item e o offset 0x04 é o Major/Subtipo
            uint rawMajor = _mem.ReadUInt(unchecked(essencePtr + 0x04u));

            if (Enum.IsDefined(typeof(NpcItemMajor), rawMajor))
                return (NpcItemMajor)rawMajor;

            if (itemType == NpcItemType.Munition)
                return NpcItemMajor.Arrow;

            return NpcItemMajor.Any;
        }

        private CharBuildType ResolveWeaponBuild(uint essencePtr, NpcItemMajor major, out uint typeCode)
        {
            typeCode = ReadFirstExistingTypeCode(essencePtr, "equip_item_weapon_type");

            if (typeCode == InfoWeaponStrong.MagicWeapons.Wand ||
                typeCode == InfoWeaponStrong.MagicWeapons.MagicSword ||
                typeCode == InfoWeaponStrong.MagicWeapons.Staff ||
                typeCode == InfoWeaponStrong.MagicWeapons.Glaive)
            {
                return CharBuildType.Magic;
            }

            if (typeCode == InfoWeaponStrong.Fists.Fist ||
                typeCode == InfoWeaponStrong.Fists.Claw ||
                typeCode == InfoWeaponStrong.Bows.Bow ||
                typeCode == InfoWeaponStrong.Bows.Crossbow ||
                typeCode == InfoWeaponStrong.Bows.Slingshot)
            {
                return CharBuildType.Light;
            }

            if (typeCode == InfoWeaponStrong.Swords.DualSwords ||
                typeCode == InfoWeaponStrong.Swords.DualBlades ||
                typeCode == InfoWeaponStrong.Swords.Blade ||
                typeCode == InfoWeaponStrong.Swords.Sword ||
                typeCode == InfoWeaponStrong.Polearms.Pike ||
                typeCode == InfoWeaponStrong.Polearms.Spear ||
                typeCode == InfoWeaponStrong.Polearms.Halberd ||
                typeCode == InfoWeaponStrong.Axes.Poleaxe ||
                typeCode == InfoWeaponStrong.Axes.Hammer ||
                typeCode == InfoWeaponStrong.Axes.DualAxes ||
                typeCode == InfoWeaponStrong.Axes.DualHammers)
            {
                return CharBuildType.Heavy;
            }

            // Fallback caso o código específico não esteja na tabela
            if (major == NpcItemMajor.MagicWeapon)
                return CharBuildType.Magic;

            if (major == NpcItemMajor.Bow || major == NpcItemMajor.FistClaw)
                return CharBuildType.Light;

            return CharBuildType.Heavy;
        }

        private CharBuildType ResolveArmorBuild(uint essencePtr, NpcItemMajor major, out uint typeCode)
        {
            typeCode = 0u;

            if (major == NpcItemMajor.Cape)
            {
                typeCode = ReadFirstExistingTypeCode(essencePtr, "equip_item_manto_type", "equip_item_armor_type");
                return CharBuildType.Light;
            }

            if (major == NpcItemMajor.Helmet)
            {
                typeCode = ReadFirstExistingTypeCode(essencePtr, "equip_item_cap_type", "equip_item_armor_type");
                if (typeCode == InfoArmorStrong.Cap.Magic)
                    return CharBuildType.Magic;
                if (typeCode == InfoArmorStrong.Cap.Heavy)
                    return CharBuildType.Heavy;

                return CharBuildType.Heavy;
            }

            if (major == NpcItemMajor.Leggings)
            {
                typeCode = ReadFirstExistingTypeCode(essencePtr, "equip_item_perneira_type", "equip_item_armor_type");
                if (typeCode == InfoArmorStrong.Leggings.Magic)
                    return CharBuildType.Magic;
                if (typeCode == InfoArmorStrong.Leggings.Light)
                    return CharBuildType.Light;
                if (typeCode == InfoArmorStrong.Leggings.Heavy)
                    return CharBuildType.Heavy;
            }
            else if (major == NpcItemMajor.Boots)
            {
                typeCode = ReadFirstExistingTypeCode(essencePtr, "equip_item_botas_type", "equip_item_armor_type");
                if (typeCode == InfoArmorStrong.Boots.Magic)
                    return CharBuildType.Magic;
                if (typeCode == InfoArmorStrong.Boots.Light)
                    return CharBuildType.Light;
                if (typeCode == InfoArmorStrong.Boots.Heavy)
                    return CharBuildType.Heavy;
            }
            else if (major == NpcItemMajor.Bracers)
            {
                typeCode = ReadFirstExistingTypeCode(essencePtr, "equip_item_mangas_type", "equip_item_armor_type");
                if (typeCode == InfoArmorStrong.Bracers.Magic)
                    return CharBuildType.Magic;
                if (typeCode == InfoArmorStrong.Bracers.Light)
                    return CharBuildType.Light;
                if (typeCode == InfoArmorStrong.Bracers.Heavy)
                    return CharBuildType.Heavy;
            }
            else
            {
                typeCode = ReadFirstExistingTypeCode(essencePtr, "equip_item_armor_type");
                if (typeCode == InfoArmorStrong.Armor.Magic)
                    return CharBuildType.Magic;
                if (typeCode == InfoArmorStrong.Armor.Light)
                    return CharBuildType.Light;
                if (typeCode == InfoArmorStrong.Armor.Heavy)
                    return CharBuildType.Heavy;
            }

            return CharBuildType.Heavy;
        }

        private CharBuildType ResolveJewelryBuild(uint essencePtr, NpcItemMajor major, out uint typeCode)
        {
            typeCode = 0u;

            if (major == NpcItemMajor.Ring)
            {
                typeCode = ReadFirstExistingTypeCode(essencePtr, "equip_item_ring1_type", "equip_item_ring2_type");
                if (typeCode == InfoAccessoryStrong.Ring.Magic)
                    return CharBuildType.Magic;
                if (typeCode == InfoAccessoryStrong.Ring.Heavy)
                    return CharBuildType.Heavy;

                return CharBuildType.Heavy;
            }

            if (major == NpcItemMajor.BeltOrnament)
            {
                typeCode = ReadFirstExistingTypeCode(essencePtr, "equip_item_cinto_type");
                if (typeCode == InfoAccessoryStrong.Belt.Magic)
                    return CharBuildType.Magic;
                if (typeCode == InfoAccessoryStrong.Belt.Light)
                    return CharBuildType.Light;
                if (typeCode == InfoAccessoryStrong.Belt.Heavy)
                    return CharBuildType.Heavy;

                return CharBuildType.Heavy;
            }

            // Colar (171)
            typeCode = ReadFirstExistingTypeCode(essencePtr, "equip_item_colar_type");
            if (typeCode == InfoAccessoryStrong.Necklace.Magic)
                return CharBuildType.Magic;
            if (typeCode == InfoAccessoryStrong.Necklace.Light)
                return CharBuildType.Light;
            if (typeCode == InfoAccessoryStrong.Necklace.Heavy)
                return CharBuildType.Heavy;

            return CharBuildType.Heavy;
        }

        private CharBuildType ResolveMunitionBuild(uint essencePtr, out uint typeCode)
        {
            typeCode = ReadFirstExistingTypeCode(essencePtr, "equip_item_munition_type");

            if (typeCode == 0u)
            {
                uint rawMajor = _mem.ReadUInt(unchecked(essencePtr + 0x04u));
                if (rawMajor == InfoWeaponStrong.Munitions.Arrow ||
                    rawMajor == InfoWeaponStrong.Munitions.Bolt ||
                    rawMajor == InfoWeaponStrong.Munitions.Bullet)
                {
                    typeCode = rawMajor;
                }
            }

            return CharBuildType.Light;
        }

        public ItemSpecInfo AnalyzeItem(uint itemId)
        {
            if (itemId == 0u)
                return ItemSpecInfo.Zero();

            // 1. Puxar o item pelo ID na Essence Data e guardar o data_type
            uint[] essenceData = _player.GetItemEssenceData(itemId);
            if (essenceData == null || essenceData.Length < 2)
                return ItemSpecInfo.Zero();

            uint essencePtr = essenceData[0];
            int dataType = unchecked((int)essenceData[1]);

            if (!MemoryProcess.IsValidPointer(essencePtr) || !Enum.IsDefined(typeof(NpcItemType), dataType))
                return ItemSpecInfo.Zero();

            // 2. Analisar o item para identificar o que ele é (NpcItemType + NpcItemMajor) e para quem é (CharBuildType)
            NpcItemType itemType = (NpcItemType)dataType;
            NpcItemMajor itemMajor = ResolveItemMajor(essencePtr, itemType);
            CharBuildType buildType;
            uint typeCode = 0u;

            switch (itemType)
            {
                case NpcItemType.Weapon:
                    buildType = ResolveWeaponBuild(essencePtr, itemMajor, out typeCode);
                    break;

                case NpcItemType.Armor:
                    buildType = ResolveArmorBuild(essencePtr, itemMajor, out typeCode);
                    break;

                case NpcItemType.Jewelry:
                    buildType = ResolveJewelryBuild(essencePtr, itemMajor, out typeCode);
                    break;

                case NpcItemType.Munition:
                    buildType = ResolveMunitionBuild(essencePtr, out typeCode);
                    break;

                default:
                    return ItemSpecInfo.Zero();
            }

            // 3. Retornar (criar) ItemSpecInfo (NpcItemType, NpcItemMajor, CharBuildType)
            return new ItemSpecInfo(itemType, itemMajor, buildType)
            {
                ItemId = itemId,
                EssencePtr = essencePtr,
                RawDataType = dataType,
                EssenceTypeCode = typeCode,
                IsValid = true
            };
        }
    }

    public partial class PlayerCore
    {
        private ItemSpecAnalyzer _itemSpecAnalyzer;

        private ItemSpecAnalyzer SpecAnalyzer
            => _itemSpecAnalyzer ?? (_itemSpecAnalyzer = new ItemSpecAnalyzer(_mem, this));

    }
}