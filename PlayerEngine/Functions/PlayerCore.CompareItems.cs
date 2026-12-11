using System;

namespace Full_Bot
{
    public class ItemComparator
    {
        private readonly MemoryProcess _mem;
        private readonly PlayerCore _player;

        public ItemComparator(MemoryProcess mem, PlayerCore player)
        {
            _mem = mem ?? throw new ArgumentNullException(nameof(mem));
            _player = player ?? throw new ArgumentNullException(nameof(player));
        }

        private uint ObterEnderecoEssence(uint itemIdOuEssencePtr)
        {
            if (itemIdOuEssencePtr == 0u)
                return 0u;

            if (itemIdOuEssencePtr >= 0x01000000u && MemoryProcess.IsValidPointer(itemIdOuEssencePtr))
                return itemIdOuEssencePtr;

            uint[] dados = _player.GetItemEssenceData(itemIdOuEssencePtr);
            return (dados != null && dados.Length > 0) ? dados[0] : 0u;
        }

        private uint LerCampoPorChave(uint essencePtr, string nodeKey)
        {
            if (!MemoryProcess.IsValidPointer(essencePtr) || string.IsNullOrWhiteSpace(nodeKey))
                return 0u;

            if (_mem.GetNode(nodeKey) == null)
                return 0u;

            uint offset = _mem.GetNodeOffset(nodeKey);
            return _mem.ReadUInt(unchecked(essencePtr + offset));
        }

        private bool PodeUsarItemAlvo(uint targetPtr, int data_type, int char_type)
        {
            if (!MemoryProcess.IsValidPointer(targetPtr))
                return false;

            uint lvlAtual = _player.Level;
            uint strAtual = _player.PointsFor;
            uint dexAtual = _player.PointsDes;
            uint intAtual = _player.PointsInt;

            switch (data_type)
            {
                // Arma: lvl, str e (int para char 2 | des para char 0 e 1)
                case 4:
                    {
                        if (LerCampoPorChave(targetPtr, "equip_item_weapon_lvl") > lvlAtual)
                            return false;

                        if (LerCampoPorChave(targetPtr, "equip_item_weapon_str") > strAtual)
                            return false;

                        if (char_type == 2)
                            return LerCampoPorChave(targetPtr, "equip_item_weapon_int") <= intAtual;

                        return LerCampoPorChave(targetPtr, "equip_item_weapon_des") <= dexAtual;
                    }

                // Armadura: lvl, str e (int para char 2 | des para char 0 e 1)
                case 7:
                    {
                        if (LerCampoPorChave(targetPtr, "equip_item_armor_lvl") > lvlAtual)
                            return false;

                        if (LerCampoPorChave(targetPtr, "equip_item_armor_str") > strAtual)
                            return false;

                        if (char_type == 2)
                            return LerCampoPorChave(targetPtr, "equip_item_armor_int") <= intAtual;

                        return LerCampoPorChave(targetPtr, "equip_item_armor_des") <= dexAtual;
                    }

                // Anel: apenas lvl
                case 10:
                    {
                        return LerCampoPorChave(targetPtr, "equip_item_ring1_lvl") <= lvlAtual;
                    }

                // Colar e cinto: apenas lvl
                case 171:
                case 234:
                    {
                        string chaveLvl = (data_type == 234) ? "equip_item_cinto_lvl" : "equip_item_colar_lvl";
                        return LerCampoPorChave(targetPtr, chaveLvl) <= lvlAtual;
                    }

                // Manto: apenas lvl
                case 369:
                    {
                        return LerCampoPorChave(targetPtr, "equip_item_manto_lvl") <= lvlAtual;
                    }

                default:
                    return false;
            }
        }
        public bool CompareItems(uint bot_item_essence, uint target_item_essence, int data_type, int char_type)
        {
            uint botPtr = ObterEnderecoEssence(bot_item_essence);
            uint targetPtr = ObterEnderecoEssence(target_item_essence);

            if (!MemoryProcess.IsValidPointer(targetPtr))
                return false;

            if (!MemoryProcess.IsValidPointer(botPtr))
                return PodeUsarItemAlvo(targetPtr, data_type, char_type);

            bool isBetter = false;

            switch (data_type)
            {
                // Anéis: char 0 e 1 = atakF | char 2 = atakM
                case 10:
                    {
                        string chaveAtk = (char_type == 2) ? "equip_item_ring1_atakM" : "equip_item_ring1_atakF";
                        isBetter = LerCampoPorChave(botPtr, chaveAtk) < LerCampoPorChave(targetPtr, chaveAtk);
                        break;
                    }

                // Cinto e colar: char 0 = defF | char 1 = esq | char 2 = defM
                case 171:
                case 234:
                    {
                        string prefixo = (data_type == 234) ? "equip_item_cinto_" : "equip_item_colar_";

                        if (char_type == 0)
                            isBetter = LerCampoPorChave(botPtr, prefixo + "def") < LerCampoPorChave(targetPtr, prefixo + "def");
                        else if (char_type == 1)
                            isBetter = LerCampoPorChave(botPtr, prefixo + "esq") < LerCampoPorChave(targetPtr, prefixo + "esq");
                        else if (char_type == 2)
                            isBetter = LerCampoPorChave(botPtr, prefixo + "defMetal") < LerCampoPorChave(targetPtr, prefixo + "defMetal");
                        break;
                    }

                // Armaduras: char 0 = defF | char 1 = média de todas as defesas | char 2 = defM
                case 7:
                    {
                        if (char_type == 0)
                        {
                            isBetter = LerCampoPorChave(botPtr, "equip_item_armor_defFisic") < LerCampoPorChave(targetPtr, "equip_item_armor_defFisic");
                        }
                        else if (char_type == 1)
                        {
                            string[] chavesDef =
                            {
                            "equip_item_armor_defFisic",
                            "equip_item_armor_defMetal",
                            "equip_item_armor_defWood",
                            "equip_item_armor_defWather",
                            "equip_item_armor_defFire",
                            "equip_item_armor_defGround"
                        };

                            double somaBot = 0;
                            double somaTarget = 0;
                            int totalSomado = 0;

                            foreach (string chave in chavesDef)
                            {
                                if (_mem.GetNode(chave) != null)
                                {
                                    somaBot += LerCampoPorChave(botPtr, chave);
                                    somaTarget += LerCampoPorChave(targetPtr, chave);
                                    totalSomado++;
                                }
                            }

                            if (totalSomado > 0)
                                isBetter = (somaBot / totalSomado) < (somaTarget / totalSomado);
                        }
                        else if (char_type == 2)
                        {
                            isBetter = LerCampoPorChave(botPtr, "equip_item_armor_defMetal") < LerCampoPorChave(targetPtr, "equip_item_armor_defMetal");
                        }
                        break;
                    }

                // Manto: universal, compara esq
                case 369:
                    {
                        isBetter = LerCampoPorChave(botPtr, "equip_item_manto_esq") < LerCampoPorChave(targetPtr, "equip_item_manto_esq");
                        break;
                    }

                // Armas: char 0 e 1 = atakF | char 2 = atakM
                case 4:
                    {
                        if (char_type == 2)
                            isBetter = LerCampoPorChave(botPtr, "equip_item_weapon_atakMmin") < LerCampoPorChave(targetPtr, "equip_item_weapon_atakMmin");
                        else
                            isBetter = LerCampoPorChave(botPtr, "equip_item_weapon_atkFmin") < LerCampoPorChave(targetPtr, "equip_item_weapon_atkFmin");
                        break;
                    }
            }

            if (!isBetter)
                return false;

            return PodeUsarItemAlvo(targetPtr, data_type, char_type);
        }
    }
    public partial class PlayerCore
    {
        private ItemComparator _itemComparator;

        private ItemComparator Comparator
        {
            get
            {
                if (_itemComparator == null)
                    _itemComparator = new ItemComparator(_mem, this);
                return _itemComparator;
            }
        }
        public bool CompareRewardWithEquipped(
            uint currentEquippedEssence,
            uint targetEssence,
            int dataType,
            int charType)
        {
            return Comparator.CompareItems(currentEquippedEssence, targetEssence, dataType, charType);
        }

    }
}