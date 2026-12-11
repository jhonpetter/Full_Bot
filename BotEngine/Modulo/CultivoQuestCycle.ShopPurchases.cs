using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Full_Bot
{
    public static partial class CultivoQuestCycle
    {
        private enum ShopPurchaseStep
        {
            SkipAndReturn,
            MoveToTarget,
            ExecuteShopRoutine
        }

        private static bool IsLevelEligibleForPurchase(int currentLevel, int startLevel, int everyXLevels)
        {
            int safeStart = Math.Max(1, startLevel);
            int safeStep = Math.Max(1, everyXLevels);
            return currentLevel >= safeStart && ((currentLevel - safeStart) % safeStep) == 0;
        }

        private static WorldEntityInfo FindNearestMatchingSkillNpc(PlayerCore player)
        {
            uint desiredSkill = player != null ? player.CharSkillService : 0u;
            if (player == null || desiredSkill == 0u)
                return null;

            return (player.GetNearbyNpcs() ?? new List<WorldEntityInfo>())
                .Where(n => n != null && n.ServerId != 0u && n.NpcServices != null && n.NpcServices.HasSkill && n.NpcServices.Skill == desiredSkill)
                .OrderBy(n => CultivoNavigationBase.Dist3D(player.X, player.Y, player.Z, n.X, n.Y, n.Z))
                .FirstOrDefault();
        }

        private static WorldEntityInfo FindNearestMatchingBuyNpc(PlayerCore player)
        {
            if (player == null)
                return null;

            return (player.GetNearbyNpcs() ?? new List<WorldEntityInfo>())
                .Where(n => n != null && n.ServerId != 0u && n.NpcServices != null && n.NpcServices.HasBuy)
                .OrderBy(n => CultivoNavigationBase.Dist3D(player.X, player.Y, player.Z, n.X, n.Y, n.Z))
                .FirstOrDefault();
        }

        private static NavigationTarget ChooseNearestShopTarget(
            PlayerCore player,
            WorldEntityInfo matchedNpc,
            IEnumerable<CultivoWorldLocation> allowedLocations,
            string npcLabel,
            string areaLabel)
        {
            var candidates = new List<NavigationTarget>();

            if (matchedNpc != null)
            {
                candidates.Add(new NavigationTarget
                {
                    IsTurnIn = false,
                    QuestId = 0u,
                    LookupId = matchedNpc.ServerId != 0u ? matchedNpc.ServerId : matchedNpc.TemplateId,
                    TargetName = matchedNpc.Name ?? npcLabel,
                    Map = "nearby_shop_npc",
                    X = matchedNpc.X,
                    Y = matchedNpc.Y,
                    Z = matchedNpc.Z,
                    Distance = CultivoNavigationBase.Dist3D(player.X, player.Y, player.Z, matchedNpc.X, matchedNpc.Y, matchedNpc.Z)
                });
            }

            if (allowedLocations != null)
            {
                foreach (var loc in allowedLocations.Where(l => l != null && l.IsValid()))
                {
                    candidates.Add(new NavigationTarget
                    {
                        IsTurnIn = false,
                        QuestId = 0u,
                        LookupId = 0u,
                        TargetName = areaLabel,
                        Map = "configured_shop_area",
                        X = loc.X,
                        Y = player.Y,
                        Z = loc.Z,
                        Distance = CultivoNavigationBase.Dist3D(player.X, player.Y, player.Z, loc.X, player.Y, loc.Z)
                    });
                }
            }

            return candidates.OrderBy(c => c.Distance).FirstOrDefault();
        }

        private static bool TargetAndOpenNpcDialog(PlayerCore player, WorldEntityInfo npc, string logPrefix)
        {
            if (player == null || npc == null || npc.ServerId == 0u)
                return false;

            if (player.TargetId != npc.ServerId)
            {
                player.SelectTargetById(npc.ServerId);
                Thread.Sleep(350);
            }

            int attempts = 0;
            while (player.NpcDialogIsOpen == 0u && attempts < 8)
            {
                if (player.TargetId != npc.ServerId)
                    player.SelectTargetById(npc.ServerId);

                player.OpenDialogWithNpcId(npc.ServerId);
                attempts++;
                Thread.Sleep(350);
            }

            CultivoNavigationBase.Log($"{logPrefix} Target={npc.ServerId} | Dialogo={player.NpcDialogIsOpen != 0u} (tentativas={attempts})");
            return player.NpcDialogIsOpen != 0u;
        }

        private static void FinishShopStage(PlayerCore player, QuestCycleSession session, int currentLevel, bool isSkillStage)
        {
            CultivoDialogModule.CloseDialogCleanly(player, isSkillStage ? "[QuestCycle:CompraSkill]" : "[QuestCycle:CompraItem]", maxAttempts: 50, sleepMs: 200);
            session.ResetNavigationStates();

            if (isSkillStage)
            {
                session.LastSkillPurchaseLevel = currentLevel;
                session.Stage = QuestCycleStage.BuyItems;
            }
            else
            {
                session.LastItemPurchaseLevel = currentLevel;
                session.Stage = session.ReturnStageAfterShop;
            }
        }

        private static int[] ResolveWeaponSlotsRange(CultivoEquipPreferenceSettings eq)
        {
            if (eq == null)
                return null;

            switch ((eq.WeaponSpecificType ?? string.Empty).Trim())
            {
                case "Espadas duplas": return NpcShopSlots.Weapon_DualSwords;
                case "Lâminas duplas": return NpcShopSlots.Weapon_DualBlades;
                case "Lâmina": return NpcShopSlots.Weapon_SingleBlade;
                case "Espada": return NpcShopSlots.Weapon_SingleSword;
                case "Lança justa": return NpcShopSlots.Weapon_JustaLance;
                case "Lança": return NpcShopSlots.Weapon_Lance;
                case "Estaca": return NpcShopSlots.Weapon_Stake;
                case "Machado longo": return NpcShopSlots.Weapon_LongAxe;
                case "Marreta": return NpcShopSlots.Weapon_Sledgehammer;
                case "Machados duplos": return NpcShopSlots.Weapon_DualAxes;
                case "Marretas duplas": return NpcShopSlots.Weapon_DualHammers;
                case "Punho de ferro": return NpcShopSlots.Weapon_IronFist;
                case "Garra": return NpcShopSlots.Weapon_Claw;
                case "Arco": return NpcShopSlots.Weapon_Bow;
                case "Besta": return NpcShopSlots.Weapon_Crossbow;
                case "Funda": return NpcShopSlots.Weapon_Sling;
                case "Cetro": return NpcShopSlots.Weapon_Scepter;
                case "Espada mágica": return NpcShopSlots.Weapon_MagicSword;
                case "Cajado": return NpcShopSlots.Weapon_Staff;
                case "Roda": return NpcShopSlots.Weapon_Wheel;
                default: return null;
            }
        }

        private static int BuyBetterEquipmentsByPreferences(PlayerCore player, CharBotConfig cfg, CultivoEquipPreferenceSettings eq)
        {
            if (player == null || eq == null)
                return 0;

            CharBuildType defaultBuild = CultivoQuestCycleHelpers.ResolveBuildTypeFromClass(player, cfg);
            bool custom = eq.PreferenceMode == CultivoEquipPreferenceMode.Customize;

            CharBuildType armorBuild = custom ? eq.ArmorBuildType : defaultBuild;
            CharBuildType helmetBuild = custom ? eq.HelmetBuildType : (defaultBuild == CharBuildType.Magic ? CharBuildType.Magic : CharBuildType.Heavy);
            CharBuildType neckBuild = custom ? eq.NecklaceBuildType : defaultBuild;
            CharBuildType beltBuild = custom ? eq.BeltBuildType : defaultBuild;
            CharBuildType ringBuild = custom ? eq.RingBuildType : (defaultBuild == CharBuildType.Magic ? CharBuildType.Magic : CharBuildType.Heavy);
            uint weaponMajor = custom ? eq.WeaponCategoryMajor : (uint)NpcItemMajor.Any;
            int[] weaponSlots = custom ? ResolveWeaponSlotsRange(eq) : null;

            int upgraded = 0;
            if (player.BuyAndEquipUpgrade((int)EquippedSlotType.Armor, (int)NpcItemType.Armor, (uint)NpcItemMajor.ArmorBody, (int)armorBuild, closeDialogAfter: false)) upgraded++;
            if (player.BuyAndEquipUpgrade((int)EquippedSlotType.Cap, (int)NpcItemType.Armor, (uint)NpcItemMajor.Helmet, (int)helmetBuild, closeDialogAfter: false)) upgraded++;
            if (player.BuyAndEquipUpgrade((int)EquippedSlotType.Colar, (int)NpcItemType.Jewelry, (uint)NpcItemMajor.Necklace, (int)neckBuild, closeDialogAfter: false)) upgraded++;
            if (player.BuyAndEquipUpgrade((int)EquippedSlotType.Cinto, (int)NpcItemType.Jewelry, (uint)NpcItemMajor.BeltOrnament, (int)beltBuild, closeDialogAfter: false)) upgraded++;
            if (player.BuyAndEquipUpgrade((int)EquippedSlotType.Ring1, (int)NpcItemType.Jewelry, (uint)NpcItemMajor.Ring, (int)ringBuild, closeDialogAfter: false)) upgraded++;
            if (player.BuyAndEquipUpgrade((int)EquippedSlotType.Ring2, (int)NpcItemType.Jewelry, (uint)NpcItemMajor.Ring, (int)ringBuild, closeDialogAfter: false)) upgraded++;
            if (player.BuyAndEquipUpgrade((int)EquippedSlotType.Weapon, (int)NpcItemType.Weapon, weaponMajor, (int)defaultBuild, slots_range: weaponSlots, closeDialogAfter: false)) upgraded++;
            return upgraded;
        }

        private static bool HandleBuySkills(PlayerCore player, CharBotConfig cfg, QuestCycleSession session)
        {
            var sk = cfg?.CultivoSkills;
            int currentLevel = player != null ? (int)player.Level : 0;
            var matchedNpc = FindNearestMatchingSkillNpc(player);
            NavigationTarget target = null;

            ShopPurchaseStep step;
            if (sk == null || !sk.Enabled || currentLevel < 1 ||
                session.LastSkillPurchaseLevel == currentLevel ||
                !IsLevelEligibleForPurchase(currentLevel, sk.StartLevel, sk.EveryXLevels) ||
                matchedNpc == null)
            {
                step = ShopPurchaseStep.SkipAndReturn;
            }
            else
            {
                target = ChooseNearestShopTarget(player, matchedNpc, sk.AllowedSkillLocations, "SkillNpc", "SkillArea");
                step = (target != null && target.Distance > 2.8) ? ShopPurchaseStep.MoveToTarget : ShopPurchaseStep.ExecuteShopRoutine;
            }

            switch (step)
            {
                case ShopPurchaseStep.MoveToTarget:
                    CultivoMovementModule.NavigateWithFlightSupport(player, cfg, session, session.ShopNavState, target, "[QuestCycle:CompraSkillNav]", arrivalRadius: 2.8, passQuestAndNpcIds: true);
                    return true;

                case ShopPurchaseStep.ExecuteShopRoutine:
                    if (!CultivoMovementModule.EnsureGrounded(player, session, DateTime.UtcNow, "[QuestCycle:CompraSkill]"))
                        return true;

                    if (!TargetAndOpenNpcDialog(player, matchedNpc, "[QuestCycle:CompraSkill]"))
                    {
                        FinishShopStage(player, session, currentLevel, isSkillStage: true);
                        return true;
                    }

                    uint serviceId = player.CharSkillService;
                    int bought = 0;
                    if (serviceId != 0u)
                    {
                        switch (sk.BuyChoice)
                        {
                            case CultivoSkillBuyChoice.UpgradesFromList:
                                {
                                    var ids = (sk.UpgradeOnlySkillIds?.Count > 0) ? sk.UpgradeOnlySkillIds : sk.PreferredSkillIds;
                                    if (ids != null)
                                        foreach (uint id in ids)
                                            if (id != 0u && player.CanBuyPreferredSkill(serviceId, id) && player.BuySkill(id)) bought++;
                                    break;
                                }
                            case CultivoSkillBuyChoice.NewFromList:
                                {
                                    var ids = (sk.NewFromListSkillIds?.Count > 0) ? sk.NewFromListSkillIds : sk.PreferredSkillIds;
                                    if (ids != null)
                                        foreach (uint id in ids)
                                            if (id != 0u && player.CanBuyPreferredSkill(serviceId, id) && player.BuySkill(id)) bought++;
                                    break;
                                }
                            case CultivoSkillBuyChoice.UpgradesOnly:
                                bought = player.BuySkills(serviceId, SkillBuyFilter.OnlyUpdates, delayAfterBuyMs: 250);
                                break;
                            case CultivoSkillBuyChoice.NewOnly:
                                bought = player.BuySkills(serviceId, SkillBuyFilter.OnlyNew, delayAfterBuyMs: 250);
                                break;
                            default:
                                bought = player.BuySkills(serviceId, SkillBuyFilter.AllAvailable, delayAfterBuyMs: 250);
                                break;
                        }
                    }

                    CultivoNavigationBase.Log($"[QuestCycle:CompraSkill] Lv={currentLevel} | Npc={matchedNpc.ServerId} | Compradas={bought}");
                    FinishShopStage(player, session, currentLevel, isSkillStage: true);
                    return true;

                case ShopPurchaseStep.SkipAndReturn:
                default:
                    session.ResetNavigationStates();
                    session.Stage = QuestCycleStage.BuyItems;
                    return true;
            }
        }

        private static bool HandleBuyItems(PlayerCore player, CharBotConfig cfg, QuestCycleSession session)
        {
            var eq = cfg?.CultivoSolo?.EquipPreferences;
            int currentLevel = player != null ? (int)player.Level : 0;
            var matchedNpc = FindNearestMatchingBuyNpc(player);
            NavigationTarget target = null;

            ShopPurchaseStep step;
            if (eq == null || !eq.AutoBuyEquipEnabled || currentLevel < 1 ||
                session.LastItemPurchaseLevel == currentLevel ||
                !IsLevelEligibleForPurchase(currentLevel, eq.BuyBaseStartLevel, eq.BuyEveryXLevels) ||
                matchedNpc == null)
            {
                step = ShopPurchaseStep.SkipAndReturn;
            }
            else
            {
                target = ChooseNearestShopTarget(player, matchedNpc, eq.AllowedItemLocations, "BuyNpc", "ItemArea");
                step = (target != null && target.Distance > 2.8) ? ShopPurchaseStep.MoveToTarget : ShopPurchaseStep.ExecuteShopRoutine;
            }

            switch (step)
            {
                case ShopPurchaseStep.MoveToTarget:
                    CultivoMovementModule.NavigateWithFlightSupport(player, cfg, session, session.ShopNavState, target, "[QuestCycle:CompraItemNav]", arrivalRadius: 2.8, passQuestAndNpcIds: true);
                    return true;

                case ShopPurchaseStep.ExecuteShopRoutine:
                    if (!CultivoMovementModule.EnsureGrounded(player, session, DateTime.UtcNow, "[QuestCycle:CompraItem]"))
                        return true;

                    if (!TargetAndOpenNpcDialog(player, matchedNpc, "[QuestCycle:CompraItem]"))
                    {
                        FinishShopStage(player, session, currentLevel, isSkillStage: false);
                        return true;
                    }

                    int upgraded = BuyBetterEquipmentsByPreferences(player, cfg, eq);
                    CultivoNavigationBase.Log($"[QuestCycle:CompraItem] Lv={currentLevel} | Npc={matchedNpc.ServerId} | Upgrades={upgraded}");
                    FinishShopStage(player, session, currentLevel, isSkillStage: false);
                    return true;

                case ShopPurchaseStep.SkipAndReturn:
                default:
                    session.ResetNavigationStates();
                    session.Stage = session.ReturnStageAfterShop;
                    return true;
            }
        }
    }
}