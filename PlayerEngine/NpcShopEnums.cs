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
    /// <summary>
    /// Tipo principal do item na loja do NPC (item_type).
    /// </summary>
    public enum NpcItemType : int
    {
        Weapon = 4,     // Armas em geral
        Armor = 7,      // Armaduras, elmos, perneiras, botas, mangas e mantas
        Jewelry = 10,   // Joias (colares, ornamentos/cintos e anéis)
        Munition = 32   // Munições (flechas, dardos e balas)
    }

    /// <summary>
    /// Subtipo / Major do item na loja do NPC (item_major).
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

    public static partial class NpcShopSlots
    {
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
}