using System.Linq;

namespace Full_Bot
{
    public static class CultivoQuestRewardSelector
    {
        public static int? EscolherIndiceRecompensaPorEssence(PlayerCore player, ActiveQuestInfo quest, int buildType)
        {
            CharBuildType resolvedBuild = ResolveBuildType(buildType);
            QuestRewardItemInfo chosen = EscolherRecompensa(player, quest, resolvedBuild, logDetails: true);
            return chosen != null ? chosen.Index : (int?)null;
        }

        public static int? EscolherIndiceRecompensaPorSpecInfo(PlayerCore player, ActiveQuestInfo quest, CharBuildType buildType)
        {
            QuestRewardItemInfo chosen = EscolherRecompensa(player, quest, buildType, logDetails: true);
            return chosen != null ? chosen.Index : (int?)null;
        }

        public static QuestRewardItemInfo EscolherRecompensa(
            PlayerCore player,
            ActiveQuestInfo quest,
            CharBuildType buildType,
            bool logDetails = true,
            CharBotConfig cfg = null)
        {
            if (player == null || quest == null || quest.AwardItems == null || quest.AwardItems.Count == 0)
                return null;

            CharBuildType effectiveBuild = ResolveEffectiveBuild(player, cfg, buildType);

            if (!quest.RequiresRewardSelection)
            {
                var fixedReward = quest.AwardItems.FirstOrDefault(r => r != null);
                if (logDetails && fixedReward != null)
                {
                    CultivoNavigationBase.Log(string.Format(
                        "[QuestReward] Quest={0} | Sem selecao obrigatoria -> usando Index={1}, ItemId={2}.",
                        quest.QuestId,
                        fixedReward.Index,
                        fixedReward.ItemId));
                }
                return fixedReward;
            }

            QuestRewardItemInfo bestReward = null;
            ItemSpecInfo bestSpec = default(ItemSpecInfo);
            int bestScore = int.MinValue;

            foreach (var reward in quest.AwardItems)
            {
                if (reward == null || reward.ItemId == 0u)
                    continue;

                ItemSpecInfo spec = player.GetItemSpecInfo(reward.ItemId);
                if (!spec.IsValid || spec.ItemType == NpcItemType.Munition)
                {
                    if (logDetails)
                    {
                        CultivoNavigationBase.Log(string.Format(
                            "[QuestCycle:RecompensaEval] Quest={0} | Index={1} | ItemId={2} | Valid={3} | Type={4} | Major={5} | SpecBuild={6} | Score=-1",
                            quest.QuestId,
                            reward.Index,
                            reward.ItemId,
                            spec != null && spec.IsValid,
                            spec != null ? spec.ItemType.ToString() : "None",
                            spec != null ? spec.ItemMajor.ToString() : "None",
                            spec != null ? spec.BuildType.ToString() : "None"));
                    }
                    continue;
                }

                CharBuildType expectedBuild = ResolveExpectedBuildForItem(cfg, spec, effectiveBuild);
                bool exactBuildMatch = spec.BuildType == expectedBuild || spec.BuildType == effectiveBuild;

                int compareDataType = ResolveSafeCompareDataType(spec);
                bool canUse = compareDataType != 0
                    ? CultivoQuestCycleHelpers.CanUseRewardForProfile(player, spec, reward.ItemId, expectedBuild)
                    : true;

                int score = 0;

                if (exactBuildMatch)
                {
                    score += 100;
                }
                else if (effectiveBuild == CharBuildType.Magic &&
                         (spec.ItemMajor == NpcItemMajor.MagicWeapon ||
                          spec.ItemType == NpcItemType.Jewelry))
                {
                    score += 65;
                }
                else if (spec.ItemType == NpcItemType.Jewelry)
                {
                    score += 35;
                }
                else
                {
                    score += 10;
                }

                if (canUse)
                    score += 25;

                EquippedSlotType? mappedSlot = ResolveEquippedSlot(spec);
                if (mappedSlot.HasValue && CultivoQuestCycleHelpers.IsEquipSlotEmpty(player, (int)mappedSlot.Value))
                    score += 20;

                var eq = (cfg != null && cfg.CultivoSolo != null) ? cfg.CultivoSolo.EquipPreferences : null;
                if (spec.ItemType == NpcItemType.Weapon &&
                    eq != null &&
                    eq.PreferenceMode == CultivoEquipPreferenceMode.Customize &&
                    eq.WeaponCategoryMajor != (uint)NpcItemMajor.Any)
                {
                    if ((uint)spec.ItemMajor == eq.WeaponCategoryMajor)
                        score += 25;
                    else
                        score -= 30;
                }

                if (logDetails)
                {
                    CultivoNavigationBase.Log(string.Format(
                        "[QuestCycle:RecompensaEval] Quest={0} | Index={1} | ItemId={2} | Valid={3} | Type={4} | Major={5} | SpecBuild={6} | ExpectedBuild={7} | CanUse={8} | Score={9}",
                        quest.QuestId,
                        reward.Index,
                        reward.ItemId,
                        spec.IsValid,
                        spec.ItemType,
                        spec.ItemMajor,
                        spec.BuildType,
                        expectedBuild,
                        canUse,
                        score));
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestReward = reward;
                    bestSpec = spec;
                }
            }

            if (bestReward != null && bestScore > 10)
            {
                if (logDetails)
                {
                    CultivoNavigationBase.Log(string.Format(
                        "[QuestCycle:RecompensaSim] eu vou escolher esse pq e o que encaixa no meu perfil {0} item_id={1} no index={2} (Type={3}, Major={4}, Score={5}).",
                        DescribeProfileName(effectiveBuild),
                        bestReward.ItemId,
                        bestReward.Index,
                        bestSpec.ItemType,
                        bestSpec.ItemMajor,
                        bestScore));
                }
                return bestReward;
            }

            QuestRewardItemInfo fallbackReward = quest.AwardItems.FirstOrDefault(r => r != null && r.Index == 0)
                ?? quest.AwardItems.FirstOrDefault(r => r != null && r.Index == 1)
                ?? quest.AwardItems.FirstOrDefault(r => r != null);

            if (logDetails && fallbackReward != null)
            {
                CultivoNavigationBase.Log(string.Format(
                    "[QuestCycle:RecompensaSim] Nenhum item compativel com o perfil {0}; fallback index={1} item_id={2}.",
                    DescribeProfileName(effectiveBuild),
                    fallbackReward.Index,
                    fallbackReward.ItemId));
            }

            return fallbackReward;
        }

        private static CharBuildType ResolveEffectiveBuild(PlayerCore player, CharBotConfig cfg, CharBuildType fallbackBuild)
        {
            if (cfg != null && cfg.CultivoSolo != null)
                return cfg.CultivoSolo.CharBuild;

            if (player != null)
                return CultivoQuestCycleHelpers.ResolveBuildTypeFromClass(player, cfg);

            return fallbackBuild;
        }

        private static CharBuildType ResolveExpectedBuildForItem(CharBotConfig cfg, ItemSpecInfo spec, CharBuildType defaultBuild)
        {
            var eq = (cfg != null && cfg.CultivoSolo != null) ? cfg.CultivoSolo.EquipPreferences : null;
            if (eq == null || eq.PreferenceMode != CultivoEquipPreferenceMode.Customize || spec == null || !spec.IsValid)
                return defaultBuild;

            switch (spec.ItemType)
            {
                case NpcItemType.Armor:
                    if (spec.ItemMajor == NpcItemMajor.Helmet)
                        return eq.HelmetBuildType;
                    return eq.ArmorBuildType;

                case NpcItemType.Jewelry:
                    if (spec.ItemMajor == NpcItemMajor.Necklace)
                        return eq.NecklaceBuildType;
                    if (spec.ItemMajor == NpcItemMajor.BeltOrnament)
                        return eq.BeltBuildType;
                    if (spec.ItemMajor == NpcItemMajor.Ring)
                        return eq.RingBuildType;
                    return defaultBuild;

                case NpcItemType.Munition:
                    return CharBuildType.Light;

                default:
                    return defaultBuild;
            }
        }

        private static int ResolveSafeCompareDataType(ItemSpecInfo spec)
        {
            if (spec == null || !spec.IsValid)
                return 0;

            if (spec.ItemType == NpcItemType.Jewelry)
            {
                if (spec.ItemMajor == NpcItemMajor.Necklace)
                    return (int)NpcItemMajor.Necklace;
                if (spec.ItemMajor == NpcItemMajor.BeltOrnament)
                    return (int)NpcItemMajor.BeltOrnament;
                if (spec.ItemMajor == NpcItemMajor.Ring)
                    return (int)NpcItemType.Jewelry;
                return 0;
            }

            return spec.RawDataType != 0 ? spec.RawDataType : (int)spec.ItemType;
        }

        private static EquippedSlotType? ResolveEquippedSlot(ItemSpecInfo spec)
        {
            if (spec == null || !spec.IsValid)
                return null;

            return ItemHelper.GetSlotForItemMajor(spec.ItemMajor);
        }

        public static CharBuildType ResolveBuildType(int buildType)
        {
            switch (buildType)
            {
                case (int)CharBuildType.Heavy:
                    return CharBuildType.Heavy;
                case (int)CharBuildType.Light:
                    return CharBuildType.Light;
                default:
                    return CharBuildType.Magic;
            }
        }

        public static string DescribeProfileName(CharBuildType buildType)
        {
            switch (buildType)
            {
                case CharBuildType.Heavy:
                    return "Pesado (Heavy)";
                case CharBuildType.Light:
                    return "Leve (Light)";
                default:
                    return "Mágico (Magic)";
            }
        }
    }
}