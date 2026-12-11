using System;
using System.Collections.Generic;
using System.Linq;

namespace Full_Bot
{
    public enum CultivoPointsMode
    {
        EveryLevel = 0,
        OddEvenLevel = 1,
        CustomCycle = 2
    }

    public enum CultivoAttackStyle
    {
        SkillsOnly = 0,
        BothSkillsAndAutoAttack = 1
    }

    public enum CultivoEquipPreferenceMode
    {
        AutoDetect = 0,
        Customize = 1
    }

    public enum CultivoSkillBuyChoice
    {
        All = 1,
        NewOnly = 2,
        UpgradesOnly = 3,
        UpgradesFromList = 4,
        NewFromList = 5
    }

    public sealed class CultivoWorldLocation
    {
        public float X { get; set; }
        public float Z { get; set; }

        public bool IsValid()
        {
            return !float.IsNaN(X) && !float.IsInfinity(X) &&
                   !float.IsNaN(Z) && !float.IsInfinity(Z) &&
                   (Math.Abs(X) > 0.01f || Math.Abs(Z) > 0.01f);
        }

        public CultivoWorldLocation Clone() => new CultivoWorldLocation
        {
            X = X,
            Z = Z
        };
    }

    public sealed class CultivoStatBlock
    {
        public uint Con { get; set; }
        public uint Int { get; set; }
        public uint Str { get; set; }
        public uint Dex { get; set; }
        public uint Total => Con + Int + Str + Dex;

        public CultivoStatBlock Clone() => new CultivoStatBlock
        {
            Con = Con,
            Int = Int,
            Str = Str,
            Dex = Dex
        };
    }

    public sealed class CultivoPointsSettings
    {
        public bool Enabled { get; set; } = true;
        public CultivoPointsMode Mode { get; set; } = CultivoPointsMode.EveryLevel;

        public CultivoStatBlock EveryLevelBlock { get; set; } = new CultivoStatBlock();

        public CultivoStatBlock OddLevelBlock { get; set; } = new CultivoStatBlock();
        public CultivoStatBlock EvenLevelBlock { get; set; } = new CultivoStatBlock();

        public int StartLevel { get; set; } = 1;
        public int FirstCycleLevels { get; set; } = 2;
        public CultivoStatBlock FirstCycleBlock { get; set; } = new CultivoStatBlock();
        public int SecondCycleLevels { get; set; } = 1;
        public CultivoStatBlock SecondCycleBlock { get; set; } = new CultivoStatBlock();

        public void Normalize()
        {
            if (StartLevel < 1) StartLevel = 1;
            if (FirstCycleLevels < 1) FirstCycleLevels = 1;
            if (SecondCycleLevels < 1) SecondCycleLevels = 1;

            EveryLevelBlock = EveryLevelBlock ?? new CultivoStatBlock();
            OddLevelBlock = OddLevelBlock ?? new CultivoStatBlock();
            EvenLevelBlock = EvenLevelBlock ?? new CultivoStatBlock();
            FirstCycleBlock = FirstCycleBlock ?? new CultivoStatBlock();
            SecondCycleBlock = SecondCycleBlock ?? new CultivoStatBlock();
        }

        public CultivoStatBlock ResolveStatBlockForLevel(int currentLevel)
        {
            if (!Enabled || currentLevel < 1)
                return null;

            switch (Mode)
            {
                case CultivoPointsMode.EveryLevel:
                    return EveryLevelBlock;

                case CultivoPointsMode.OddEvenLevel:
                    return (currentLevel % 2 != 0) ? OddLevelBlock : EvenLevelBlock;

                case CultivoPointsMode.CustomCycle:
                    {
                        if (currentLevel < StartLevel)
                            return null;

                        int period = FirstCycleLevels + SecondCycleLevels;
                        int delta = currentLevel - StartLevel;
                        int pos = ((delta % period) + period) % period;

                        return pos < FirstCycleLevels ? FirstCycleBlock : SecondCycleBlock;
                    }

                default:
                    return null;
            }
        }

        public CultivoPointsSettings Clone() => new CultivoPointsSettings
        {
            Enabled = Enabled,
            Mode = Mode,
            EveryLevelBlock = (EveryLevelBlock ?? new CultivoStatBlock()).Clone(),
            OddLevelBlock = (OddLevelBlock ?? new CultivoStatBlock()).Clone(),
            EvenLevelBlock = (EvenLevelBlock ?? new CultivoStatBlock()).Clone(),
            StartLevel = StartLevel,
            FirstCycleLevels = FirstCycleLevels,
            FirstCycleBlock = (FirstCycleBlock ?? new CultivoStatBlock()).Clone(),
            SecondCycleLevels = SecondCycleLevels,
            SecondCycleBlock = (SecondCycleBlock ?? new CultivoStatBlock()).Clone()
        };
    }

    public sealed class CultivoEquipPreferenceSettings
    {
        public bool AutoBuyEquipEnabled { get; set; } = false;
        public int BuyBaseStartLevel { get; set; } = 1;
        public int BuyEveryXLevels { get; set; } = 1;
        public List<CultivoWorldLocation> AllowedItemLocations { get; set; } = new List<CultivoWorldLocation>
        {
            new CultivoWorldLocation(),
            new CultivoWorldLocation(),
            new CultivoWorldLocation()
        };

        public CultivoEquipPreferenceMode PreferenceMode { get; set; } = CultivoEquipPreferenceMode.AutoDetect;

        public CharBuildType ArmorBuildType { get; set; } = CharBuildType.Heavy;
        public CharBuildType HelmetBuildType { get; set; } = CharBuildType.Heavy;

        public CharBuildType NecklaceBuildType { get; set; } = CharBuildType.Heavy;
        public CharBuildType BeltBuildType { get; set; } = CharBuildType.Heavy;
        public CharBuildType RingBuildType { get; set; } = CharBuildType.Heavy;

        public uint WeaponCategoryMajor { get; set; } = (uint)NpcItemMajor.Any;
        public string WeaponSpecificType { get; set; } = string.Empty;

        public void Normalize(CharBuildType defaultCharType)
        {
            if (BuyBaseStartLevel < 1) BuyBaseStartLevel = 1;
            if (BuyEveryXLevels < 1) BuyEveryXLevels = 1;

            var cleanLocs = new List<CultivoWorldLocation>();
            foreach (var loc in AllowedItemLocations ?? new List<CultivoWorldLocation>())
                cleanLocs.Add((loc ?? new CultivoWorldLocation()).Clone());
            while (cleanLocs.Count < 3)
                cleanLocs.Add(new CultivoWorldLocation());
            AllowedItemLocations = cleanLocs.Take(3).ToList();

            if (!Enum.IsDefined(typeof(CharBuildType), ArmorBuildType))
                ArmorBuildType = defaultCharType;

            if (HelmetBuildType != CharBuildType.Heavy && HelmetBuildType != CharBuildType.Magic)
                HelmetBuildType = defaultCharType == CharBuildType.Magic ? CharBuildType.Magic : CharBuildType.Heavy;

            if (!Enum.IsDefined(typeof(CharBuildType), NecklaceBuildType))
                NecklaceBuildType = defaultCharType;

            if (!Enum.IsDefined(typeof(CharBuildType), BeltBuildType))
                BeltBuildType = defaultCharType;

            if (RingBuildType != CharBuildType.Heavy && RingBuildType != CharBuildType.Magic)
                RingBuildType = defaultCharType == CharBuildType.Magic ? CharBuildType.Magic : CharBuildType.Heavy;

            WeaponSpecificType = (WeaponSpecificType ?? string.Empty).Trim();
        }

        public CultivoEquipPreferenceSettings Clone() => new CultivoEquipPreferenceSettings
        {
            AutoBuyEquipEnabled = AutoBuyEquipEnabled,
            BuyBaseStartLevel = BuyBaseStartLevel,
            BuyEveryXLevels = BuyEveryXLevels,
            AllowedItemLocations = (AllowedItemLocations ?? new List<CultivoWorldLocation>())
                .Select(l => (l ?? new CultivoWorldLocation()).Clone())
                .ToList(),
            PreferenceMode = PreferenceMode,
            ArmorBuildType = ArmorBuildType,
            HelmetBuildType = HelmetBuildType,
            NecklaceBuildType = NecklaceBuildType,
            BeltBuildType = BeltBuildType,
            RingBuildType = RingBuildType,
            WeaponCategoryMajor = WeaponCategoryMajor,
            WeaponSpecificType = WeaponSpecificType
        };
    }

    public sealed class CultivoSkillSettings
    {
        public bool Enabled { get; set; } = true;
        public int StartLevel { get; set; } = 1;
        public int EveryXLevels { get; set; } = 1;
        public List<CultivoWorldLocation> AllowedSkillLocations { get; set; } = new List<CultivoWorldLocation>
        {
            new CultivoWorldLocation(),
            new CultivoWorldLocation(),
            new CultivoWorldLocation()
        };

        public CultivoSkillBuyChoice BuyChoice { get; set; } = CultivoSkillBuyChoice.All;
        public List<uint> PreferredSkillIds { get; set; } = new List<uint>();
        public List<uint> UpgradeOnlySkillIds { get; set; } = new List<uint>();
        public List<uint> NewFromListSkillIds { get; set; } = new List<uint>();

        public SkillBuyFilter Filter { get; set; } = SkillBuyFilter.AllAvailable;
        public List<uint> AllowedUpdateSkillIds { get; set; } = new List<uint>();

        public void Normalize()
        {
            if (StartLevel < 1) StartLevel = 1;
            if (EveryXLevels < 1) EveryXLevels = 1;

            var cleanLocs = new List<CultivoWorldLocation>();
            foreach (var loc in AllowedSkillLocations ?? new List<CultivoWorldLocation>())
                cleanLocs.Add((loc ?? new CultivoWorldLocation()).Clone());
            while (cleanLocs.Count < 3)
                cleanLocs.Add(new CultivoWorldLocation());
            AllowedSkillLocations = cleanLocs.Take(3).ToList();

            PreferredSkillIds = (PreferredSkillIds ?? new List<uint>()).Where(id => id > 0u).Distinct().ToList();
            AllowedUpdateSkillIds = (AllowedUpdateSkillIds ?? new List<uint>()).Where(id => id > 0u).Distinct().ToList();
            UpgradeOnlySkillIds = ((UpgradeOnlySkillIds != null && UpgradeOnlySkillIds.Count > 0)
                ? UpgradeOnlySkillIds
                : AllowedUpdateSkillIds)
                .Where(id => id > 0u)
                .Distinct()
                .ToList();
            AllowedUpdateSkillIds = new List<uint>(UpgradeOnlySkillIds);
            NewFromListSkillIds = (NewFromListSkillIds ?? new List<uint>()).Where(id => id > 0u).Distinct().ToList();

            if (!Enum.IsDefined(typeof(CultivoSkillBuyChoice), BuyChoice))
            {
                int rawFilter = Convert.ToInt32(Filter);
                if (rawFilter == 1)
                    BuyChoice = CultivoSkillBuyChoice.NewOnly;
                else if (rawFilter == 2)
                    BuyChoice = CultivoSkillBuyChoice.UpgradesOnly;
                else
                    BuyChoice = CultivoSkillBuyChoice.All;
            }

            switch (BuyChoice)
            {
                case CultivoSkillBuyChoice.NewOnly:
                case CultivoSkillBuyChoice.NewFromList:
                    Filter = (SkillBuyFilter)1;
                    break;
                case CultivoSkillBuyChoice.UpgradesOnly:
                case CultivoSkillBuyChoice.UpgradesFromList:
                    Filter = (SkillBuyFilter)2;
                    break;
                default:
                    Filter = SkillBuyFilter.AllAvailable;
                    break;
            }
        }

        public CultivoSkillSettings Clone() => new CultivoSkillSettings
        {
            Enabled = Enabled,
            StartLevel = StartLevel,
            EveryXLevels = EveryXLevels,
            AllowedSkillLocations = (AllowedSkillLocations ?? new List<CultivoWorldLocation>())
                .Select(l => (l ?? new CultivoWorldLocation()).Clone())
                .ToList(),
            BuyChoice = BuyChoice,
            PreferredSkillIds = new List<uint>(PreferredSkillIds ?? new List<uint>()),
            UpgradeOnlySkillIds = new List<uint>(UpgradeOnlySkillIds ?? new List<uint>()),
            NewFromListSkillIds = new List<uint>(NewFromListSkillIds ?? new List<uint>()),
            Filter = Filter,
            AllowedUpdateSkillIds = new List<uint>(AllowedUpdateSkillIds ?? new List<uint>())
        };
    }

    public sealed class CultivoGroupBuffEntry
    {
        public uint SkillId { get; set; }
        public bool RequiresTarget { get; set; }
    }

    public sealed class CultivoGroupSettings
    {
        public bool IsInDungeon { get; set; }
        public float MaxLeaderDistanceToKill { get; set; } = 35f;
        public bool WaitPartyBeforeKilling { get; set; } = true;
        public float BuffGatherDistance { get; set; } = 10f;
        public int BuffGatherTimeoutSec { get; set; } = 20;
        public bool AcceptInviteOnlyFromFriends { get; set; } = true;
        public bool EpHasResurrectSkill { get; set; }
        public int EpResurrectWaitSec { get; set; } = 25;
        public List<CultivoGroupBuffEntry> GroupBuffs { get; set; } = new List<CultivoGroupBuffEntry>();

        public void Normalize()
        {
            if (MaxLeaderDistanceToKill <= 0f) MaxLeaderDistanceToKill = 35f;
            if (BuffGatherDistance <= 0f) BuffGatherDistance = 10f;
            if (BuffGatherTimeoutSec < 1) BuffGatherTimeoutSec = 20;
            if (EpResurrectWaitSec < 1) EpResurrectWaitSec = 25;

            var clean = new List<CultivoGroupBuffEntry>();
            var seen = new HashSet<uint>();
            foreach (var item in GroupBuffs ?? new List<CultivoGroupBuffEntry>())
            {
                if (item == null || item.SkillId == 0u || seen.Contains(item.SkillId)) continue;
                seen.Add(item.SkillId);
                clean.Add(new CultivoGroupBuffEntry { SkillId = item.SkillId, RequiresTarget = item.RequiresTarget });
            }
            GroupBuffs = clean;
        }
    }

    public sealed class CultivoSoloSettings
    {
        public CharBuildType CharBuild { get; set; } = CharBuildType.Heavy;
        public CultivoAttackStyle AttackStyle { get; set; } = CultivoAttackStyle.SkillsOnly;

        public float MobAreaRadius { get; set; } = 100f;
        public bool KeepInMobRadius { get; set; } = true;

        public bool AutoSkillAttackEnabled { get; set; } = true;
        public string SoloAttackMacroName { get; set; } = string.Empty;

        public bool AutoBuffByIconEnabled { get; set; } = true;
        public string SoloBuffMacroName { get; set; } = string.Empty;

        public CultivoEquipPreferenceSettings EquipPreferences { get; set; } = new CultivoEquipPreferenceSettings();

        public void Normalize(CharBuildType defaultCharType)
        {
            if (!Enum.IsDefined(typeof(CharBuildType), CharBuild))
                CharBuild = defaultCharType;

            if (!Enum.IsDefined(typeof(CultivoAttackStyle), AttackStyle))
                AttackStyle = CharBuild == CharBuildType.Magic
                    ? CultivoAttackStyle.SkillsOnly
                    : CultivoAttackStyle.BothSkillsAndAutoAttack;

            if (MobAreaRadius < 1f)
                MobAreaRadius = 100f;

            SoloAttackMacroName = (SoloAttackMacroName ?? string.Empty).Trim();
            SoloBuffMacroName = (SoloBuffMacroName ?? string.Empty).Trim();

            EquipPreferences = EquipPreferences ?? new CultivoEquipPreferenceSettings();
            EquipPreferences.Normalize(CharBuild);
        }

        public CultivoSoloSettings Clone() => new CultivoSoloSettings
        {
            CharBuild = CharBuild,
            AttackStyle = AttackStyle,
            MobAreaRadius = MobAreaRadius,
            KeepInMobRadius = KeepInMobRadius,
            AutoSkillAttackEnabled = AutoSkillAttackEnabled,
            SoloAttackMacroName = SoloAttackMacroName,
            AutoBuffByIconEnabled = AutoBuffByIconEnabled,
            SoloBuffMacroName = SoloBuffMacroName,
            EquipPreferences = (EquipPreferences ?? new CultivoEquipPreferenceSettings()).Clone()
        };
    }

    public static class CultivoCharPresets
    {
        public static CharBuildType DetectBuildFromCharClass(uint charClass)
        {
            switch (charClass)
            {
                case 0u:
                case 4u:
                case 8u:
                    return CharBuildType.Heavy;

                case 5u:
                case 6u:
                case 10u:
                    return CharBuildType.Light;

                default:
                    return CharBuildType.Magic;
            }
        }

        public static CultivoSoloSettings BuildPresetForChar(PlayerCore player)
        {
            uint charClass = player != null ? player.CharClass : 0u;
            CharBuildType build = DetectBuildFromCharClass(charClass);

            return new CultivoSoloSettings
            {
                CharBuild = build,
                AttackStyle = build == CharBuildType.Magic
                    ? CultivoAttackStyle.SkillsOnly
                    : CultivoAttackStyle.BothSkillsAndAutoAttack,
                MobAreaRadius = 100f,
                KeepInMobRadius = true,
                AutoSkillAttackEnabled = true,
                AutoBuffByIconEnabled = true,
                EquipPreferences = new CultivoEquipPreferenceSettings
                {
                    AutoBuyEquipEnabled = false,
                    BuyBaseStartLevel = 1,
                    BuyEveryXLevels = 1,
                    PreferenceMode = CultivoEquipPreferenceMode.AutoDetect,
                    ArmorBuildType = build,
                    HelmetBuildType = build == CharBuildType.Magic ? CharBuildType.Magic : CharBuildType.Heavy,
                    NecklaceBuildType = build,
                    BeltBuildType = build,
                    RingBuildType = build == CharBuildType.Magic ? CharBuildType.Magic : CharBuildType.Heavy,
                    WeaponCategoryMajor = (uint)NpcItemMajor.Any,
                    WeaponSpecificType = GetDefaultWeaponSpecificType(charClass)
                }
            };
        }

        public static string GetDefaultWeaponSpecificType(uint charClass)
        {
            switch (charClass)
            {
                case 0u: return "Espada";
                case 1u: return "Cajado";
                case 2u: return "Cetro";
                case 3u: return "Espada mágica";
                case 4u: return "Machado longo";
                case 5u: return "Punho de ferro";
                case 6u: return "Arco";
                case 7u: return "Cajado";
                case 8u: return "Espada mágica";
                case 9u: return "Roda";
                case 10u: return "Lâmina";
                case 11u: return "Roda";
                default: return "Espada";
            }
        }
    }

    public partial class CharBotConfig
    {
        public int CultivoAttackModeType { get; set; } = 0;
        public List<string> CultivoIgnoredQuestRules { get; set; } = new List<string>
        {
            "1656,46546,132316",
            "16568",
            "2-50"
        };

        public CultivoSoloSettings CultivoSolo { get; set; } = new CultivoSoloSettings();
        public CultivoPointsSettings CultivoPoints { get; set; } = new CultivoPointsSettings();
        public CultivoSkillSettings CultivoSkills { get; set; } = new CultivoSkillSettings();
        public CultivoGroupSettings CultivoGroup { get; set; } = new CultivoGroupSettings();

        public void NormalizeCultivoSettings(uint charClass = 0u)
        {
            Normalize();

            if (CultivoAttackModeType != 0 && CultivoAttackModeType != 1)
                CultivoAttackModeType = 0;

            CultivoIgnoredQuestRules = (CultivoIgnoredQuestRules ?? new List<string>())
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Select(r => r.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            CharBuildType defaultBuild = CultivoCharPresets.DetectBuildFromCharClass(charClass);

            CultivoSolo = CultivoSolo ?? CultivoCharPresets.BuildPresetForChar(null);
            CultivoSolo.Normalize(defaultBuild);

            CultivoAttackModeType = CultivoSolo.CharBuild == CharBuildType.Magic ? 1 : 0;

            CultivoPoints = CultivoPoints ?? new CultivoPointsSettings();
            CultivoPoints.Normalize();

            CultivoSkills = CultivoSkills ?? new CultivoSkillSettings();
            CultivoSkills.Normalize();

            CultivoGroup = CultivoGroup ?? new CultivoGroupSettings();
            CultivoGroup.Normalize();
        }
    }
}