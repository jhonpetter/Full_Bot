using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Full_Bot
{
    public enum QuestCycleStage
    {
        DistributePoints,
        CompleteActiveQuests,
        ReturnToTurnInNpc,
        TurnInQuest,
        BuySkills,
        BuyItems,
        GoToPickupNpc,
        AcceptQuestAndCloseDialog
    }

    public enum PickupDialogStep
    {
        SelectTarget,
        OpenDialog,
        PickupQuest,
        CloseDialog
    }

    public sealed class QuestCycleSession
    {
        public uint ActiveQuestId { get; set; }
        public uint TurnInQuestId { get; set; }
        public uint TurnInNpcId { get; set; }
        public uint OptionQuestId { get; set; }
        public QuestCycleStage Stage { get; set; } = QuestCycleStage.DistributePoints;
        public PickupDialogStep DialogStep { get; set; } = PickupDialogStep.SelectTarget;
        public DateTime NextActionUtc { get; set; } = DateTime.MinValue;
        public DateTime NextAttackUtc { get; set; } = DateTime.MinValue;
        public DateTime NextSkillCastUtc { get; set; } = DateTime.MinValue;
        public DateTime NextLootAtUtc { get; set; } = DateTime.MinValue;
        public DateTime NextNavCommandUtc { get; set; } = DateTime.MinValue;
        public DateTime NextFlyControlUtc { get; set; } = DateTime.MinValue;
        public DateTime PostKillLootWaitUntilUtc { get; set; } = DateTime.MinValue;
        public DateTime IdleInMobZoneSinceUtc { get; set; } = DateTime.MinValue;

        public readonly NavMovementState NavState = new NavMovementState();
        public readonly NavMovementState MobNavState = new NavMovementState();
        public readonly NavMovementState ShopNavState = new NavMovementState();
        public readonly HashSet<uint> AttemptedLootServerIds = new HashSet<uint>();

        public int LastPointsDistributedLevel { get; set; } = -1;
        public int LastSkillPurchaseLevel { get; set; } = -1;
        public int LastItemPurchaseLevel { get; set; } = -1;
        public int BattleMacroIndex { get; set; } = 0;
        public int BuffMacroIndex { get; set; } = 0;
        public bool SelfTargetedForBuff { get; set; } = false;

        public uint LastEngagedMobServerId { get; set; } = 0u;
        public float LastEngagedMobX { get; set; } = 0f;
        public float LastEngagedMobZ { get; set; } = 0f;

        public bool EnteredMobHuntZone { get; set; } = false;
        public int MobSpawnSpotIndex { get; set; } = 0;

        public bool HasKillSpot { get; set; } = false;
        public float LastKillX { get; set; } = 0f;
        public float LastKillZ { get; set; } = 0f;
        public float LastNavTargetX { get; set; } = 0f;
        public float LastNavTargetZ { get; set; } = 0f;
        public bool HasLastNavTarget { get; set; } = false;
        public bool AppliedAltitudeForCurrentFlight { get; set; } = false;
        public QuestCycleStage ReturnStageAfterShop { get; set; } = QuestCycleStage.GoToPickupNpc;

        public void ResetDialogSequence()
        {
            DialogStep = PickupDialogStep.SelectTarget;
            NextActionUtc = DateTime.MinValue;
            OptionQuestId = 0u;
        }

        public void ResetNavigationStates()
        {
            NavState.ResetCurrentTarget();
            MobNavState.ResetCurrentTarget();
            ShopNavState.ResetCurrentTarget();
            HasLastNavTarget = false;
            AppliedAltitudeForCurrentFlight = false;
            EnteredMobHuntZone = false;
            IdleInMobZoneSinceUtc = DateTime.MinValue;
        }
    }

    internal static class CultivoQuestCycleHelpers
    {
        internal const int StepDelayMs = 1000;
        internal const int AttackCooldownMs = 600;
        internal const int SkillCooldownMs = 300;
        internal const int LootCooldownMs = 350;
        internal const int PostTargetDelayMs = 200;
        internal const int BagItemWaitMaxMs = 3000;

        internal const float DefaultMeleeRangeMeters = 4.5f;
        internal const float MaxLootDistanceMeters = 7.5f;
        internal const double PostKillLootWaitSeconds = 1.0;
        internal const double MobZoneEnterRadiusMeters = 100.0;
        internal const double IdleRepositionSeconds = 60.0;

        internal const float LongTravelFlightThresholdMeters = 200f;
        internal const int DefaultFlyAltitude = 50;
        internal const uint MoveModeFlying = 2u;

        private const uint WorldDropTypeDropAlt = 1u;
        private const uint WorldDropTypeMatt = 2u;
        private const uint WorldDropTypeCoins = 3u;

        private static readonly Dictionary<uint, QuestCycleSession> _sessions = new Dictionary<uint, QuestCycleSession>();

        internal static bool IsEquipSlotEmpty(PlayerCore player, int equipSlot)
        {
            if (player == null || equipSlot < 0)
                return true;

            var equippedList = player.GetEquippedItemsDetailed() ?? new List<EquippedItemInfo>();
            return !equippedList.Any(e => e != null && e.SlotIndex == equipSlot && e.ItemId != 0u);
        }

        internal static bool HasEligibleKillLootNearby(PlayerCore player, CharBotConfig cfg, QuestCycleSession session, DateTime now)
        {
            if (player == null || cfg == null || session == null || !session.HasKillSpot)
                return false;

            var drops = player.GetNearbyMatts();
            if (drops == null || drops.Count == 0)
                return false;

            var allowedSet = new HashSet<uint>(cfg.AllowedItemIds ?? new List<uint>());
            bool itemFilterEmpty = allowedSet.Count == 0;

            return drops.Any(d =>
                d != null &&
                d.ServerId != 0u &&
                CultivoMovementModule.Dist2D(d.X, d.Z, session.LastKillX, session.LastKillZ) <= MaxLootDistanceMeters &&
                IsDropAllowed(d, cfg, allowedSet, itemFilterEmpty));
        }

        internal static bool CanUseRewardForProfile(PlayerCore player, ItemSpecInfo spec, uint itemId, CharBuildType buildType)
        {
            if (player == null || spec == null || !spec.IsValid || spec.ItemType == NpcItemType.Munition || spec.BuildType != buildType)
                return false;

            EquippedSlotType? mappedSlot = ItemHelper.GetSlotForItemMajor(spec.ItemMajor);
            int equipSlot = mappedSlot.HasValue ? (int)mappedSlot.Value : -1;

            if (mappedSlot == EquippedSlotType.Ring1)
            {
                var eqList = player.GetEquippedItemsDetailed() ?? new List<EquippedItemInfo>();
                if (eqList.Any(e => e != null && e.SlotIndex == (int)EquippedSlotType.Ring1 && e.ItemId != 0u) &&
                    !eqList.Any(e => e != null && e.SlotIndex == (int)EquippedSlotType.Ring2 && e.ItemId != 0u))
                {
                    equipSlot = (int)EquippedSlotType.Ring2;
                }
            }

            uint currentEssence = 0u;
            if (equipSlot >= 0)
            {
                var currentEquipped = (player.GetEquippedItemsDetailed() ?? new List<EquippedItemInfo>())
                    .FirstOrDefault(e => e != null && e.SlotIndex == equipSlot && e.ItemId != 0u);

                if (currentEquipped != null)
                {
                    currentEssence = MemoryProcess.IsValidPointer(currentEquipped.EssencePtr)
                        ? currentEquipped.EssencePtr
                        : player.GetItemEssenceAddress(currentEquipped.ItemId);
                }
            }

            uint targetEssence = MemoryProcess.IsValidPointer(spec.EssencePtr) ? spec.EssencePtr : itemId;
            int compType = spec.RawDataType != 0 ? spec.RawDataType : (int)spec.ItemType;
            return player.CompareRewardWithEquipped(currentEssence, targetEssence, compType, (int)buildType);
        }

        internal static QuestCycleSession GetSession(PlayerCore player)
        {
            uint key = player != null && player.Id != 0u ? player.Id : (player != null ? player.Base : 0u);
            if (!_sessions.TryGetValue(key, out var session))
            {
                session = new QuestCycleSession();
                _sessions[key] = session;
            }
            return session;
        }

        internal static bool IsQuestStillActive(PlayerCore player, IEnumerable<ActiveQuestInfo> activeQuests, uint questId)
        {
            if (questId == 0u || activeQuests == null)
                return false;

            if (activeQuests.Any(q => q != null && q.QuestId == questId))
                return true;

            if (player == null)
                return false;

            return activeQuests.Any(root => root != null && GetQuestChain(player, root.QuestId).Any(n => n != null && n.QuestId == questId));
        }

        internal static void ClearStaleTurnInState(QuestCycleSession session, string reasonTag)
        {
            if (session == null)
                return;

            CultivoNavigationBase.Log($"{reasonTag} Limpando estado residual (Quest={session.ActiveQuestId}, TurnInQuest={session.TurnInQuestId}, Npc={session.TurnInNpcId}).");
            session.ActiveQuestId = 0u;
            session.TurnInQuestId = 0u;
            session.TurnInNpcId = 0u;
            session.ResetDialogSequence();
            session.ResetNavigationStates();
        }

        internal static CharBuildType ResolveBuildTypeFromClass(PlayerCore player, CharBotConfig cfg = null)
        {
            if (cfg != null && cfg.CultivoSolo != null)
                return cfg.CultivoSolo.CharBuild;

            if (player == null)
                return CharBuildType.Magic;

            switch (player.CharClass)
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

        private static ActiveQuestInfo FindQuestInHierarchy(IEnumerable<ActiveQuestInfo> nodes, ushort questId)
        {
            if (nodes == null || questId == 0)
                return null;

            foreach (var node in nodes)
            {
                if (node == null)
                    continue;
                if (node.QuestId == questId)
                    return node;
                var child = FindQuestInHierarchy(node.Children, questId);
                if (child != null)
                    return child;
            }
            return null;
        }

        private static void CollectChainNodes(ActiveQuestInfo root, List<ActiveQuestInfo> output, HashSet<ActiveQuestInfo> visited)
        {
            if (root == null || !visited.Add(root))
                return;

            output.Add(root);
            if (root.Children == null)
                return;

            foreach (var child in root.Children)
                CollectChainNodes(child, output, visited);
        }

        internal static List<ActiveQuestInfo> GetQuestChain(PlayerCore player, uint activeQuestId)
        {
            var chain = new List<ActiveQuestInfo>();
            if (player == null || activeQuestId == 0u)
                return chain;

            ushort id = unchecked((ushort)activeQuestId);
            var match = FindQuestInHierarchy(player.GetActiveQuests() ?? new List<ActiveQuestInfo>(), id)
                ?? FindQuestInHierarchy(player.GetAllActiveQuestsFlat() ?? new List<ActiveQuestInfo>(), id);

            if (match != null)
                CollectChainNodes(match, chain, new HashSet<ActiveQuestInfo>());

            return chain;
        }

        internal static bool AreQuestChainObjectivesCompleted(
            PlayerCore player,
            IEnumerable<ActiveQuestInfo> chain,
            out List<uint> pendingMobs,
            out List<uint> pendingItems)
        {
            pendingMobs = new List<uint>();
            pendingItems = new List<uint>();

            if (player == null || chain == null)
                return true;

            foreach (var q in chain)
            {
                if (q == null || q.IsReadyToTurnIn || q.Status == 3)
                    continue;

                if (q.RequiredItems != null)
                {
                    foreach (var req in q.RequiredItems)
                    {
                        if (req != null && req.ItemId != 0u && !req.IsCompleted)
                        {
                            uint need = req.RequiredCount > 0u ? req.RequiredCount : 1u;
                            if (CultivoCombatLootModule.CountItemInInventories(player, req.ItemId, req.InventoryFlag) < need)
                                pendingItems.Add(req.ItemId);
                        }
                    }
                }

                if (q.Targets != null)
                {
                    foreach (var t in q.Targets)
                    {
                        if (t == null)
                            continue;
                        if (t.ItemId != 0u)
                        {
                            uint need = t.ItemsRequired > 0u ? t.ItemsRequired : 1u;
                            if (CultivoCombatLootModule.CountItemInInventories(player, t.ItemId, null) < need)
                                pendingItems.Add(t.ItemId);
                        }
                        if (t.MobId != 0u && t.MobsRequired > 0u && t.MobsKilled < t.MobsRequired)
                            pendingMobs.Add(t.MobId);
                    }
                }
            }

            pendingMobs = pendingMobs.Distinct().ToList();
            pendingItems = pendingItems.Distinct().ToList();
            return pendingMobs.Count == 0 && pendingItems.Count == 0;
        }

        internal static ActiveQuestInfo FindReadyTurnInNode(PlayerCore player, List<ActiveQuestInfo> chain, ActiveQuestInfo fallbackQuest)
        {
            if (player == null)
                return null;

            var nodes = (chain != null && chain.Count > 0)
                ? chain
                : (fallbackQuest != null ? new List<ActiveQuestInfo> { fallbackQuest } : new List<ActiveQuestInfo>());

            for (int i = nodes.Count - 1; i >= 0; i--)
            {
                var node = nodes[i];
                if (node == null || node.ToNpcId == 0u)
                    continue;

                if (!AreQuestChainObjectivesCompleted(player, new[] { node }, out var mobs, out var items) || mobs.Count > 0 || items.Count > 0)
                    continue;

                if (node.IsReadyToTurnIn || node.Status == 3 || node.Targets == null || node.Targets.Count == 0)
                    return node;
            }
            return null;
        }

        internal static WorldEntityInfo FindNearbyNpcByLookupId(PlayerCore player, uint lookupId)
        {
            if (player == null || lookupId == 0u)
                return null;

            var npcs = player.GetNearbyNpcs() ?? new List<WorldEntityInfo>();
            return npcs.FirstOrDefault(n => n != null && n.ServerId == lookupId)
                ?? npcs.FirstOrDefault(n => n != null && n.TemplateId == lookupId);
        }

        internal static void RecordMobKillSpot(PlayerCore player, QuestCycleSession session, WorldEntityInfo deadMob, DateTime now)
        {
            if (player == null || session == null)
                return;

            float x = deadMob != null ? deadMob.X : (session.LastEngagedMobX != 0f ? session.LastEngagedMobX : player.X);
            float z = deadMob != null ? deadMob.Z : (session.LastEngagedMobZ != 0f ? session.LastEngagedMobZ : player.Z);

            if (!session.HasKillSpot || CultivoMovementModule.Dist2D(session.LastKillX, session.LastKillZ, x, z) > 1.0)
                session.AttemptedLootServerIds.Clear();

            session.HasKillSpot = true;
            session.LastKillX = x;
            session.LastKillZ = z;
            session.LastEngagedMobServerId = 0u;
            session.PostKillLootWaitUntilUtc = now.AddSeconds(PostKillLootWaitSeconds);
        }

        internal static void ClearKillLootState(QuestCycleSession session)
        {
            if (session == null)
                return;

            session.HasKillSpot = false;
            session.PostKillLootWaitUntilUtc = DateTime.MinValue;
            session.AttemptedLootServerIds.Clear();
        }

        internal static bool IsMobDead(WorldEntityInfo mob)
        {
            return mob == null || mob.Status == 4u;
        }

        internal static bool TryCollectCultivoLootNearKill(PlayerCore player, CharBotConfig cfg, QuestCycleSession session, DateTime now)
        {
            if (player == null || cfg == null || session == null || !session.HasKillSpot)
                return false;

            if (session.PostKillLootWaitUntilUtc != DateTime.MinValue && now < session.PostKillLootWaitUntilUtc)
                return true;

            var drops = player.GetNearbyMatts();
            if (drops == null || drops.Count == 0)
            {
                ClearKillLootState(session);
                return false;
            }

            var allowedSet = new HashSet<uint>(cfg.AllowedItemIds ?? new List<uint>());
            bool itemFilterEmpty = allowedSet.Count == 0;

            var eligible = drops
                .Where(d => d != null && d.ServerId != 0u)
                .Where(d => CultivoMovementModule.Dist2D(d.X, d.Z, session.LastKillX, session.LastKillZ) <= MaxLootDistanceMeters)
                .Where(d => IsDropAllowed(d, cfg, allowedSet, itemFilterEmpty))
                .OrderBy(d => CultivoMovementModule.Dist2D(d.X, d.Z, session.LastKillX, session.LastKillZ))
                .ToList();

            if (eligible.Count == 0)
            {
                ClearKillLootState(session);
                return false;
            }

            if (now < session.NextLootAtUtc)
                return true;

            var drop = eligible.FirstOrDefault(d => !session.AttemptedLootServerIds.Contains(d.ServerId));
            if (drop == null)
            {
                session.AttemptedLootServerIds.Clear();
                drop = eligible[0];
            }

            player.CollectGroundItem(drop.ServerId, PickupItem.TypeDrop);
            session.AttemptedLootServerIds.Add(drop.ServerId);
            session.NextLootAtUtc = now.AddMilliseconds(LootCooldownMs);
            return true;
        }

        private static bool IsDropAllowed(DropItemInfo drop, CharBotConfig cfg, HashSet<uint> allowedSet, bool itemFilterEmpty)
        {
            if (drop == null)
                return false;

            if (drop.ItemId != 0u && allowedSet.Contains(drop.ItemId))
                return true;

            if (drop.Type == WorldDropTypeMatt)
                return false;

            if (drop.Type == WorldDropTypeCoins)
                return cfg.LootMode != LootPickupMode.AllowedListOnly && cfg.PickupCoins;

            if ((drop.Type == 0u || drop.Type == WorldDropTypeDropAlt) && cfg.LootMode == LootPickupMode.AllExceptUnlistedMatts)
                return itemFilterEmpty;

            return false;
        }

        internal static bool TryRunCultivoBuffs(PlayerCore player, CharBotConfig cfg, QuestCycleSession session, DateTime now)
        {
            var solo = cfg?.CultivoSolo;
            if (player == null || solo == null || !solo.AutoBuffByIconEnabled)
            {
                ClearSelfBuffTargetIfNeeded(player, session);
                return false;
            }

            string macroName = !string.IsNullOrWhiteSpace(solo.SoloBuffMacroName) ? solo.SoloBuffMacroName : cfg.BuffMacroName;
            var buffMacro = cfg.SkillMacros?.FirstOrDefault(m => m != null && string.Equals(m.Name, macroName, StringComparison.OrdinalIgnoreCase));
            if (buffMacro == null || buffMacro.SkillIds == null || buffMacro.SkillIds.Count == 0)
            {
                ClearSelfBuffTargetIfNeeded(player, session);
                return false;
            }

            var activeIcons = new HashSet<ushort>((player.GetBuffs() ?? new List<BuffInfo>()).Where(b => b != null && b.IconId != 0).Select(b => b.IconId));
            var assocBySkill = (cfg.BuffIconAssociations ?? new List<BuffIconAssociation>())
                .Where(a => a != null && a.SkillId != 0u && a.IconId != 0)
                .ToDictionary(a => a.SkillId, a => a.IconId);

            int total = buffMacro.SkillIds.Count;
            for (int offset = 0; offset < total; offset++)
            {
                int idx = (session.BuffMacroIndex + offset) % total;
                uint skillId = buffMacro.SkillIds[idx];
                if (skillId == 0u || !player.CanUseSkill(skillId))
                    continue;

                if (assocBySkill.TryGetValue(skillId, out ushort iconId) && activeIcons.Contains(iconId))
                    continue;

                if (player.Id != 0u && player.TargetId != player.Id)
                {
                    player.SelectTargetById(player.Id);
                    session.SelfTargetedForBuff = true;
                    return true;
                }

                if (now >= session.NextSkillCastUtc)
                {
                    player.UseSkillOrBuff(skillId);
                    session.NextSkillCastUtc = now.AddMilliseconds(SkillCooldownMs);
                    session.BuffMacroIndex = (idx + 1) % total;
                    ClearSelfBuffTargetIfNeeded(player, session);
                    return true;
                }
                return true;
            }

            ClearSelfBuffTargetIfNeeded(player, session);
            return false;
        }

        internal static void ClearSelfBuffTargetIfNeeded(PlayerCore player, QuestCycleSession session)
        {
            if (session == null || !session.SelfTargetedForBuff)
                return;

            session.SelfTargetedForBuff = false;
            if (player != null && player.Id != 0u && player.TargetId == player.Id)
                player.SelectTargetById(0u);
        }

        private static SkillMacroConfig ResolveAttackMacro(CharBotConfig cfg)
        {
            if (cfg?.SkillMacros == null)
                return null;

            string soloName = cfg.CultivoSolo?.SoloAttackMacroName;
            if (!string.IsNullOrWhiteSpace(soloName))
            {
                var found = cfg.SkillMacros.FirstOrDefault(m => m != null && string.Equals(m.Name, soloName, StringComparison.OrdinalIgnoreCase));
                if (found?.SkillIds != null && found.SkillIds.Count > 0)
                    return found;
            }

            if (!string.IsNullOrWhiteSpace(cfg.BattleMacroName))
            {
                var found = cfg.SkillMacros.FirstOrDefault(m => m != null && string.Equals(m.Name, cfg.BattleMacroName, StringComparison.OrdinalIgnoreCase));
                if (found?.SkillIds != null && found.SkillIds.Count > 0)
                    return found;
            }

            return null;
        }

        internal static void SelectAndAttackMobByProfile(
            PlayerCore player,
            CharBotConfig cfg,
            QuestCycleSession session,
            WorldEntityInfo mob,
            string contextTag,
            uint questId)
        {
            if (player == null || session == null || mob == null || mob.ServerId == 0u)
                return;

            DateTime now = DateTime.UtcNow;

            var freshMob = (player.GetNearbyMobs() ?? new List<WorldEntityInfo>())
                .FirstOrDefault(m => m != null && m.ServerId == mob.ServerId);

            bool isTargeted = player.TargetId == mob.ServerId;
            bool deadByHpWhenTargeted = isTargeted && freshMob != null && freshMob.HP == 0u;

            if (freshMob == null || IsMobDead(freshMob) || deadByHpWhenTargeted)
            {
                if (player.TargetId != 0u)
                    player.TargetId = 0u;

                session.NextAttackUtc = now.AddMilliseconds(150);
                RecordMobKillSpot(player, session, freshMob ?? mob, now);
                return;
            }

            mob = freshMob;

            if (mob.MoveMode == 2 && player.MoveMode != MoveModeFlying)
            {
                if (now >= session.NextFlyControlUtc)
                {
                    player.ToggleFlyState();
                    session.AppliedAltitudeForCurrentFlight = false;
                    session.NextFlyControlUtc = now.AddMilliseconds(2500);
                }
                return;
            }

            session.LastEngagedMobServerId = mob.ServerId;
            session.LastEngagedMobX = mob.X;
            session.LastEngagedMobZ = mob.Z;
            session.SelfTargetedForBuff = false;

            if (player.TargetId != mob.ServerId)
            {
                player.SelectTargetById(mob.ServerId);
                session.NextAttackUtc = now.AddMilliseconds(PostTargetDelayMs);
                return;
            }

            CharBuildType buildType = ResolveBuildTypeFromClass(player, cfg);
            bool isMagic = buildType == CharBuildType.Magic;
            bool skillsAllowed = cfg?.CultivoSolo == null || cfg.CultivoSolo.AutoSkillAttackEnabled;

            uint chosenSkillId = 0u;
            int chosenIndex = -1;

            var macro = skillsAllowed ? ResolveAttackMacro(cfg) : null;
            if (macro?.SkillIds != null && macro.SkillIds.Count > 0)
            {
                int count = macro.SkillIds.Count;
                for (int offset = 0; offset < count; offset++)
                {
                    int idx = (session.BattleMacroIndex + offset) % count;
                    uint sId = macro.SkillIds[idx];
                    if (sId == 0u || !player.CanUseSkill(sId))
                        continue;

                    chosenSkillId = sId;
                    chosenIndex = idx;
                    break;
                }
            }

            if (chosenSkillId != 0u)
            {
                if (now >= session.NextSkillCastUtc)
                {
                    bool castOk = player.UseSkillOrBuff(chosenSkillId);
                    session.NextSkillCastUtc = now.AddMilliseconds(SkillCooldownMs);
                    if (castOk && macro != null && macro.SkillIds.Count > 0 && chosenIndex >= 0)
                        session.BattleMacroIndex = (chosenIndex + 1) % macro.SkillIds.Count;
                }
                return;
            }

            bool autoAttackAllowed = !isMagic &&
                (cfg == null || (cfg.AutoAttackEnabled &&
                (cfg.CultivoSolo == null || cfg.CultivoSolo.AttackStyle == CultivoAttackStyle.BothSkillsAndAutoAttack)));

            if (autoAttackAllowed && now >= session.NextAttackUtc)
            {
                player.AttackCurrentTarget();
                session.NextAttackUtc = now.AddMilliseconds(AttackCooldownMs);
            }
        }

        internal static void EvaluateAndEquipRewardFromBag(
            PlayerCore player,
            QuestRewardItemInfo chosenReward,
            CharBuildType buildType,
            HashSet<int> occupiedSlotsBefore,
            CharBotConfig cfg = null)
        {
            if (player == null || chosenReward == null || chosenReward.ItemId == 0u)
                return;

            ItemSpecInfo spec = player.GetItemSpecInfo(chosenReward.ItemId);
            if (!spec.IsValid || spec.ItemType == NpcItemType.Munition || spec.BuildType != buildType)
                return;

            EquippedSlotType? mappedSlot = ItemHelper.GetSlotForItemMajor(spec.ItemMajor);
            if (!mappedSlot.HasValue)
                return;

            int equipSlot = (int)mappedSlot.Value;
            if (mappedSlot.Value == EquippedSlotType.Ring1)
            {
                var eqList = player.GetEquippedItemsDetailed() ?? new List<EquippedItemInfo>();
                if (eqList.Any(e => e != null && e.SlotIndex == (int)EquippedSlotType.Ring1 && e.ItemId != 0u) &&
                    !eqList.Any(e => e != null && e.SlotIndex == (int)EquippedSlotType.Ring2 && e.ItemId != 0u))
                {
                    equipSlot = (int)EquippedSlotType.Ring2;
                }
            }

            int bagSlot = -1;
            int waited = 0;
            while (waited <= BagItemWaitMaxMs)
            {
                var bag = player.GetBagItems() ?? new List<InventoryItemInfo>();
                var entry = bag.FirstOrDefault(i => i != null && i.ItemId == chosenReward.ItemId && (occupiedSlotsBefore == null || !occupiedSlotsBefore.Contains(i.Slot)))
                    ?? bag.FirstOrDefault(i => i != null && i.ItemId == chosenReward.ItemId);
                if (entry != null)
                {
                    bagSlot = entry.Slot;
                    break;
                }
                Thread.Sleep(150);
                waited += 150;
            }

            if (bagSlot < 0)
                return;

            var currentEquipped = (player.GetEquippedItemsDetailed() ?? new List<EquippedItemInfo>())
                .FirstOrDefault(e => e != null && e.SlotIndex == equipSlot);

            uint currentEssence = 0u;
            if (currentEquipped != null && currentEquipped.ItemId != 0u)
            {
                currentEssence = MemoryProcess.IsValidPointer(currentEquipped.EssencePtr)
                    ? currentEquipped.EssencePtr
                    : player.GetItemEssenceAddress(currentEquipped.ItemId);
            }

            uint targetEssence = MemoryProcess.IsValidPointer(spec.EssencePtr) ? spec.EssencePtr : chosenReward.ItemId;
            int compType = spec.RawDataType != 0 ? spec.RawDataType : (int)spec.ItemType;

            if (player.CompareRewardWithEquipped(currentEssence, targetEssence, compType, (int)buildType))
                player.EquipeItem((uint)bagSlot, (uint)equipSlot);
        }
    }
}