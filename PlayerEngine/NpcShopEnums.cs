namespace Full_Bot
{
    /// <summary>
    /// Servicos de Skills por classe
    /// </summary>
    public static class CharClassService
    {
        public const uint WR = 2252u;   // Guerreiro
        public const uint MG = 2253u;   // Mago
        public const uint WB = 2256u;   // Bárbaro
        public const uint WF = 2255u;   // Feiticeira
        public const uint EA = 2257u;   // Arqueiro
        public const uint EP = 2258u;   // Sacerdote
        public const uint MC = 24124u;  // Mercenário
        public const uint ESP = 24125u; // Espiritualista
        public const uint SK = 29258u;  // Arcano
        public const uint MS = 29259u;  // Místico
        public const uint RT = 43955u;  // Retalhador
        public const uint TM = 43956u;  // Tormentador
    }
    /*
     Slots para equipar item
     */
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
    /// <summary>
    /// Tipo principal do item na loja do NPC / Essence data (item_type).
    /// </summary>
    public enum NpcItemType : int
    {
        Weapon = 4,     // Armas em geral
        Armor = 7,      // Armaduras, elmos, perneiras, botas, mangas e mantas
        Jewelry = 10,   // Joias (colares, ornamentos/cintos e anéis)
        Munition = 32   // Munições (flechas, dardos e balas)
    }

    /// <summary>
    /// Subtipo / Major do item na loja do NPC / Essence data(item_major).
    /// </summary>
    public enum NpcItemMajor : uint
    {
        Any = 0u,              // Ignora filtro de major

        // --- ARMADURAS (NpcItemType.Armor = 7) ---
        ArmorBody = 125u,      // Armadura (Peito / Calça superior) - Ex: ☆Armadura Protetora
        Leggings = 150u,       // Perneiras - Ex: ☆Perneiras Protetoras
        Boots = 216u,          // Botas - Ex: ☆Botas Protetoras
        Helmet = 316u,         // Elmo / Chapéu - Ex: ☆Elmo de Bronze
        Bracers = 346u,        // Mangas / Braceletes - Ex: ☆Mangas Protetoras
        Cape = 369u,           // Manta / Capa - Ex: ☆Manta Protetora

        // --- ARMAS (NpcItemType.Weapon = 4) ---
        DualSwords = 1u,       // Espadas Duplas / Lâminas Duplas - Ex: ☆Espadas Duplas Mãe e Filho
        Polearm = 5u,          // Lâmina de Cabo Longo / Lança / Alabarda - Ex: ☆Lâmina de Cabo Longo
        AxeHammer = 9u,        // Machados e Martelos - Ex: ☆Mach. Longo da Pedra Afiada
        Bow = 13u,             // Arco / Besta / Atiradeira - Ex: ☆Arco de Bambu
        FistClaw = 182u,       // Punho / Garra - Ex: ☆Punho de Couro
        MagicWeapon = 292u,    // Cetro / Cajado / Espada Mágica - Ex: ☆Cetro de Madeira Escassa

        // --- JOIAS (NpcItemType.Jewelry = 10) ---
        Necklace = 171u,       // Colar - Ex: ☆Colar do Osso da Fera
        BeltOrnament = 234u,   // Ornamento / Cinto - Ex: ☆Ornamento de Jade Branca
        Ring = 247u,           // Anel - Ex: ☆Anel de Chifre de Touro

        // --- MUNIÇÕES (NpcItemType.Munition = 32) ---
        Arrow = 8546u,         // Flecha (para Arco) - Ex: Flecha Presa de Lobo
        Bolt = 8547u,          // Dardo (para Besta) - Ex: Dardo de Osso
        Bullet = 8548u         // Bala (para Atiradeira) - Ex: Bala de Ferro
    }

    /// <summary>
    /// Tipo de build/armadura do personagem (char_type).
    /// </summary>
    public enum CharBuildType : int
    {
        Heavy = 0,  // Pesado (Físico / Força)
        Light = 1,  // Leve (Destreza / Misto)
        Magic = 2   // Mágico (Inteligência / Místico)

    }
    /// <summary>
    /// Funcao para obter qual slot equipa o item pelo seu tipo major
    /// </summary>
    public static class ItemHelper
    {
        // Sobrecarga que aceita uint diretamente (resolve o erro com const uint e leituras de memória)
        public static EquippedSlotType? GetSlotForItemMajor(uint itemMajorId)
        {
            return GetSlotForItemMajor((NpcItemMajor)itemMajorId);
        }

        // Função original usando o enum
        public static EquippedSlotType? GetSlotForItemMajor(NpcItemMajor itemMajor)
        {
            switch (itemMajor)
            {
                // --- ARMADURAS ---
                case NpcItemMajor.ArmorBody:
                    return EquippedSlotType.Armor;
                case NpcItemMajor.Leggings:
                    return EquippedSlotType.Perneira;
                case NpcItemMajor.Boots:
                    return EquippedSlotType.Botas;
                case NpcItemMajor.Helmet:
                    return EquippedSlotType.Cap;
                case NpcItemMajor.Bracers:
                    return EquippedSlotType.Mangas;
                case NpcItemMajor.Cape:
                    return EquippedSlotType.Manto;

                // --- ARMAS ---
                case NpcItemMajor.DualSwords:
                case NpcItemMajor.Polearm:
                case NpcItemMajor.AxeHammer:
                case NpcItemMajor.Bow:
                case NpcItemMajor.FistClaw:
                case NpcItemMajor.MagicWeapon:
                    return EquippedSlotType.Weapon;

                // --- JOIAS ---
                case NpcItemMajor.Necklace:
                    return EquippedSlotType.Colar;
                case NpcItemMajor.BeltOrnament:
                    return EquippedSlotType.Cinto;
                case NpcItemMajor.Ring:
                    return EquippedSlotType.Ring1;

                // --- MUNIÇÕES ---
                case NpcItemMajor.Arrow:
                case NpcItemMajor.Bolt:
                case NpcItemMajor.Bullet:
                    return EquippedSlotType.Munition;

                default:
                    return null;
            }
        }
    }
    public static partial class NpcShopSlots
    {
        // usado apenas para compras no npc
        // =========================================================
        // ARMAS (4x8 por Bag; quebra de linha vazia separa a Bag)
        // =========================================================

        // --- Bag 0: Espadas e Lâminas ---
        public static readonly int[] Weapon_DualSwords = { 0, 7 };       // Bag 0 - Espadas duplas
        public static readonly int[] Weapon_DualBlades = { 8, 15 };      // Bag 0 - Lâminas duplas
        public static readonly int[] Weapon_SingleBlade = { 16, 23 };    // Bag 0 - Lâmina
        public static readonly int[] Weapon_SingleSword = { 24, 31 };    // Bag 0 - Espada

        // --- Bag 1: Lanças e Estacas ---
        public static readonly int[] Weapon_JustaLance = { 0, 7 };       // Bag 1 - Lança justa
        public static readonly int[] Weapon_Lance = { 8, 15 };           // Bag 1 - Lança
        public static readonly int[] Weapon_Stake = { 16, 23 };          // Bag 1 - Estaca

        // --- Bag 2: Machados e Marretas ---
        public static readonly int[] Weapon_LongAxe = { 0, 7 };          // Bag 2 - Machado longo
        public static readonly int[] Weapon_Sledgehammer = { 8, 15 };    // Bag 2 - Marreta
        public static readonly int[] Weapon_DualAxes = { 16, 23 };       // Bag 2 - Machados duplos
        public static readonly int[] Weapon_DualHammers = { 24, 31 };    // Bag 2 - Marretas duplas

        // --- Bag 3: Punho e Garra ---
        public static readonly int[] Weapon_IronFist = { 0, 7 };         // Bag 3 - Punho de ferro
        public static readonly int[] Weapon_Claw = { 8, 15 };            // Bag 3 - Garra

        // --- Bag 4: Arco, Besta e Funda ---
        public static readonly int[] Weapon_Bow = { 0, 7 };              // Bag 4 - Arco
        public static readonly int[] Weapon_Crossbow = { 8, 15 };        // Bag 4 - Besta
        public static readonly int[] Weapon_Sling = { 16, 23 };          // Bag 4 - Funda

        // --- Bag 5: Cetro, Espada Mágica, Cajado e Roda ---
        public static readonly int[] Weapon_Scepter = { 0, 7 };          // Bag 5 - Cetro
        public static readonly int[] Weapon_MagicSword = { 8, 15 };      // Bag 5 - Espada mágica
        public static readonly int[] Weapon_Staff = { 16, 23 };          // Bag 5 - Cajado
        public static readonly int[] Weapon_Wheel = { 24, 31 };          // Bag 5 - Roda

        // =========================================================
        // MUNIÇÕES (4x8 por Bag)
        // =========================================================
        public static readonly int[] Munition_Arrow = { 0, 7 };          // Flecha (para Arco)
        public static readonly int[] Munition_Bolt = { 8, 15 };          // Dardo (para Besta)
        public static readonly int[] Munition_Bullet = { 16, 23 };

        // =========================================================
        // ARMADURAS (Peito, Perneira, Botas, Mangas - exceto Manta e Cap)
        // =========================================================
        public static readonly int[] Armor_Heavy = { 0, 7 };           // Armaduras Pesadas (Char 0)
        public static readonly int[] Armor_Light = { 8, 15 };          // Armaduras Leves (Char 1)
        public static readonly int[] Armor_Magic = { 16, 23 };         // Armaduras Mágicas (Char 2)

        // --- Manta ---
        public static readonly int[] Cape_Default = { 0, 7 };          // Manta / Capa (padrão)

        // --- Capacete (Cap) ---
        public static readonly int[] Cap_HeavyOrLight = { 0, 7 };      // Capacete para Pesado (Char 0) e Leve (Char 1)
        public static readonly int[] Cap_Magic = { 8, 15 };            // Capacete para Mágico (Char 2)

        // =========================================================
        // JOIAS (Colar, Cinto/Ornamento e Anel)
        // =========================================================
        public static readonly int[] NeckBelt_PhysDef = { 0, 7 };      // Colar e Cinto foco Defesa Física
        public static readonly int[] NeckBelt_Evasion = { 8, 15 };     // Colar e Cinto foco Esquiva / Evasão
        public static readonly int[] NeckBelt_MagDef = { 16, 23 };     // Colar e Cinto foco Defesa Mágica

        public static readonly int[] Ring_PhysAtk = { 0, 7 };          // Anel foco Ataque Físico
        public static readonly int[] Ring_MagAtk = { 8, 15 };          // Anel foco Ataque Mágico

    }

    /// <summary>
    /// Armaduras - códigos determinísticos de tipo na Essence.
    /// </summary>
    public static class InfoArmorStrong
    {
        /// <summary>
        /// Peitoral
        /// </summary>
        public static class Armor
        {
            public const uint Heavy = 127u;
            public const uint Light = 140u;
            public const uint Magic = 153u;
        }

        /// <summary>
        /// Perneiras
        /// </summary>
        public static class Leggings
        {
            public const uint Heavy = 163u;
            public const uint Light = 188u;
            public const uint Magic = 202u;
        }

        /// <summary>
        /// Botas
        /// </summary>
        public static class Boots
        {
            public const uint Heavy = 217u;
            public const uint Light = 218u;
            public const uint Magic = 219u;
        }

        /// <summary>
        /// Capacetes
        /// </summary>
        public static class Cap
        {
            public const uint Heavy = 318u;
            public const uint Magic = 317u;
        }
        /// <summary>
        /// Peitoral
        /// </summary>
        public static class Bracers
        {
            public const uint Heavy = 347u;
            public const uint Light = 2875u;
            public const uint Magic = 356u;
        }
    }

    /// <summary>
    /// Armas e munições - códigos determinísticos de tipo na Essence.
    /// </summary>
    public static class InfoWeaponStrong
    {
        /// <summary>
        /// Espadas
        /// </summary>
        public static class Swords
        {
            public const uint DualSwords = 35u;
            public const uint DualBlades = 46u;
            public const uint Blade = 2u;
            public const uint Sword = 18u;
        }

        /// <summary>
        /// Lanças
        /// </summary>
        public static class Polearms
        {
            public const uint Pike = 66u;         // lança-justa
            public const uint Spear = 56u;        // lança
            public const uint Halberd = 86u;      // estaca
        }

        /// <summary>
        /// Machados / martelos
        /// </summary>
        public static class Axes
        {
            public const uint Poleaxe = 98u;      // machado-longo
            public const uint Hammer = 10u;       // marreta
            public const uint DualAxes = 99u;     // machados-duplos
            public const uint DualHammers = 118u; // martelos-duplos
        }

        /// <summary>
        /// Punhos
        /// </summary>
        public static class Fists
        {
            public const uint Fist = 183u;        // punho
            public const uint Claw = 184u;        // garra
        }

        /// <summary>
        /// Arcos
        /// </summary>
        public static class Bows
        {
            public const uint Bow = 96u;          // arco
            public const uint Crossbow = 209u;    // besta
            public const uint Slingshot = 210u;   // funda
        }

        /// <summary>
        /// Armas mágicas
        /// </summary>
        public static class MagicWeapons
        {
            public const uint Wand = 338u;        // cetro
            public const uint MagicSword = 336u;  // espada-magica
            public const uint Staff = 340u;       // cajado
            public const uint Glaive = 339u;      // roda
        }

        /// <summary>
        /// Munições
        /// </summary>
        public static class Munitions
        {
            public const uint Arrow = 8546u;      // flecha
            public const uint Bolt = 8547u;       // dardo
            public const uint Bullet = 8548u;     // bala
        }
    }

    /// <summary>
    /// Acessórios - códigos determinísticos de tipo na Essence.
    /// </summary>
    public static class InfoAccessoryStrong
    {
        /// <summary>
        /// Colares
        /// </summary>
        public static class Necklace
        {
            public const uint Heavy = 243u;
            public const uint Light = 241u;
            public const uint Magic = 172u;
        }

        /// <summary>
        /// Cintos
        /// </summary>
        public static class Belt
        {
            public const uint Heavy = 245u;
            public const uint Light = 244u;
            public const uint Magic = 235u;
        }

        /// <summary>
        /// Anéis
        /// </summary>
        public static class Ring
        {
            public const uint Heavy = 248u;
            public const uint Magic = 250u;
        }
    }

}
