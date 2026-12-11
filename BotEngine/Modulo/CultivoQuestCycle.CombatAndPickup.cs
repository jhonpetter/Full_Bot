using System;
using System.Collections.Generic;
using System.Linq;

namespace Full_Bot
{
    public static partial class CultivoQuestCycle
    {
        private enum CombatStep
        {
            CheckObjectives,
            WaitAfterKill,
            LootAtKillSpot,
            CombatEngage,
            MoveToArea
        }

        private enum PickupNavStep
        {
            FindCandidate,
            MoveToNpc
        }

        private static string _lastNoCoordKey = string.Empty;

        private static CombatStep ResolveCombatStep(
            PlayerCore player,
            CharBotConfig cfg,
            QuestCycleSession session,
            List<WorldEntityInfo> aliveNearbyMobs,
            List<uint> effectiveMobIds,
            DateTime now,
            out WorldEntityInfo targetMob)
        {
            targetMob = null;

            if (session.PostKillLootWaitUntilUtc != DateTime.MinValue)
            {
                if (player.TargetId != 0u)
                    player.TargetId = 0u;

                if (now < session.PostKillLootWaitUntilUtc)
                    return CombatStep.WaitAfterKill;

                session.PostKillLootWaitUntilUtc = DateTime.MinValue;
            }

            if (session.HasKillSpot)
            {
                if (CultivoQuestCycleHelpers.HasEligibleKillLootNearby(player, cfg, session, now))
                {
                    if (player.TargetId != 0u)
                        player.TargetId = 0u;

                    return CombatStep.LootAtKillSpot;
                }

                CultivoQuestCycleHelpers.ClearKillLootState(session);
            }

            var priority = CultivoCombatLootModule.ResolveCombatPriority(
                player,
                cfg,
                session,
                aliveNearbyMobs,
                effectiveMobIds,
                now,
                out targetMob);

            switch (priority)
            {
                case CultivoCombatLootModule.CombatPriorityStep.EngageAggressor:
                case CultivoCombatLootModule.CombatPriorityStep.EngageQuestMob:
                    return CombatStep.CombatEngage;

                case CultivoCombatLootModule.CombatPriorityStep.CollectNearbyKillLoot:
                    if (player.TargetId != 0u)
                        player.TargetId = 0u;
                    return CombatStep.LootAtKillSpot;

                default:
                    return CombatStep.MoveToArea;
            }
        }

        private static bool HandleCompleteActiveQuests(
            PlayerCore player,
            CharBotConfig cfg,
            QuestCycleSession session,
            List<(ActiveQuestInfo Root, List<uint> PendingMobs, List<uint> PendingItems)> pendingQuestEntries)
        {
            DateTime now = DateTime.UtcNow;

            if (pendingQuestEntries == null || pendingQuestEntries.Count == 0)
            {
                _lastNoCoordKey = string.Empty;
                CultivoQuestCycleHelpers.ClearKillLootState(session);
                session.ActiveQuestId = 0u;
                session.Stage = QuestCycleStage.ReturnToTurnInNpc;
                session.ResetDialogSequence();
                session.ResetNavigationStates();
                return true;
            }

            if (player.MoveMode != CultivoQuestCycleHelpers.MoveModeFlying && player.Idle == 0u)
                return true;

            var currentEntry = pendingQuestEntries.FirstOrDefault(x => x.Root.QuestId == session.ActiveQuestId);
            if (currentEntry.Root == null)
            {
                currentEntry = pendingQuestEntries[0];
                session.ActiveQuestId = currentEntry.Root.QuestId;
                session.LastEngagedMobServerId = 0u;
                player.TargetId = 0u;
                session.ResetNavigationStates();
            }

            var effectiveMobIds = ResolveEffectiveMobIds(
                player,
                currentEntry.Root,
                currentEntry.PendingMobs,
                currentEntry.PendingItems);

            var rawNearbyMobs = player.GetNearbyMobs() ?? new List<WorldEntityInfo>();
            var aliveNearbyMobs = rawNearbyMobs
                .Where(m => m != null && m.ServerId != 0u && !CultivoQuestCycleHelpers.IsMobDead(m))
                .OrderBy(m => CultivoNavigationBase.Dist3D(player.X, player.Y, player.Z, m.X, m.Y, m.Z))
                .ToList();

            if (session.LastEngagedMobServerId != 0u)
            {
                var tracked = rawNearbyMobs.FirstOrDefault(m => m != null && m.ServerId == session.LastEngagedMobServerId);
                bool deadByStatus = tracked != null && CultivoQuestCycleHelpers.IsMobDead(tracked);
                bool deadByHpWhenTargeted = tracked != null && player.TargetId == tracked.ServerId && tracked.HP == 0u;
                bool disappearedNearKillSpot = tracked == null &&
                    CultivoMovementModule.Dist2D(player.X, player.Z, session.LastEngagedMobX, session.LastEngagedMobZ) <= 18.0;

                if (deadByStatus || deadByHpWhenTargeted || disappearedNearKillSpot)
                {
                    if (player.TargetId != 0u)
                        player.TargetId = 0u;

                    CultivoQuestCycleHelpers.RecordMobKillSpot(player, session, tracked, now);
                }
            }

            WorldEntityInfo targetMob;
            CombatStep step = ResolveCombatStep(
                player,
                cfg,
                session,
                aliveNearbyMobs,
                effectiveMobIds,
                now,
                out targetMob);

            switch (step)
            {
                case CombatStep.WaitAfterKill:
                    if (player.TargetId != 0u)
                        player.TargetId = 0u;
                    return true;

                case CombatStep.LootAtKillSpot:
                    _lastNoCoordKey = string.Empty;
                    if (player.TargetId != 0u)
                        player.TargetId = 0u;

                    if (!CultivoQuestCycleHelpers.TryCollectCultivoLootNearKill(player, cfg, session, now))
                        CultivoQuestCycleHelpers.ClearKillLootState(session);
                    return true;

                case CombatStep.CombatEngage:
                    _lastNoCoordKey = string.Empty;
                    if (session.LastEngagedMobServerId == 0u &&
                        CultivoQuestCycleHelpers.TryRunCultivoBuffs(player, cfg, session, now))
                        return true;

                    CultivoQuestCycleHelpers.SelectAndAttackMobByProfile(
                        player,
                        cfg,
                        session,
                        targetMob,
                        "[QuestCycle:ObjetivoMob]",
                        currentEntry.Root.QuestId);
                    return true;

                case CombatStep.MoveToArea:
                default:
                    if (CultivoQuestCycleHelpers.TryRunCultivoBuffs(player, cfg, session, now))
                        return true;

                    var areaCoords = new List<NavigationTarget>();
                    foreach (uint mobId in effectiveMobIds ?? new List<uint>())
                        CultivoNavigationBase.ResolveQuestTargets(player, currentEntry.Root.QuestId, mobId, false, areaCoords);

                    if (areaCoords.Count == 0)
                    {
                        foreach (uint itemId in currentEntry.PendingItems)
                            CultivoNavigationBase.ResolveQuestTargets(player, currentEntry.Root.QuestId, itemId, false, areaCoords);
                    }

                    var orderedAreas = areaCoords.OrderBy(t => t.Distance).ToList();
                    if (orderedAreas.Count > 0)
                    {
                        _lastNoCoordKey = string.Empty;
                        int idx = session.MobSpawnSpotIndex % orderedAreas.Count;
                        var targetArea = orderedAreas[idx];

                        CultivoMovementModule.NavigateWithFlightSupport(
                            player,
                            cfg,
                            session,
                            session.MobNavState,
                            targetArea,
                            "[QuestCycle:MobNav]",
                            arrivalRadius: 8.0,
                            passQuestAndNpcIds: true);
                        return true;
                    }

                    string noCoordKey = $"{currentEntry.Root.QuestId}|M:{string.Join(",", effectiveMobIds ?? new List<uint>())}|I:{string.Join(",", currentEntry.PendingItems)}";
                    if (_lastNoCoordKey != noCoordKey)
                    {
                        _lastNoCoordKey = noCoordKey;
                        CultivoNavigationBase.Log($"[QuestCycle:SemCoord] Quest={currentEntry.Root.QuestId} sem coordenada.");
                    }
                    return true;
            }
        }

        private static bool HandleGoToPickupNpc(PlayerCore player, CharBotConfig cfg, QuestCycleSession session)
        {
            DateTime now = DateTime.UtcNow;
            if (now < session.NextActionUtc)
                return true;

            var candidates = new List<NavigationTarget>();
            var news = player.GetNewsQuests() ?? new List<AvailableQuestInfo>();

            foreach (var q in news.Where(q => q != null && q.normalquest && q.FromNpcId != 0u && !player.QuestFinished(q.QuestId)))
            {
                uint pickId = q.requireoption ? q.optionid : q.QuestId;
                CultivoNavigationBase.ResolveQuestTargets(player, pickId, q.FromNpcId, false, candidates);
            }

            var best = candidates
                .Where(c => !session.NavState.CompletedKeys.Contains(c.BuildKey()))
                .OrderBy(c => c.Distance)
                .FirstOrDefault();

            switch (best == null ? PickupNavStep.FindCandidate : PickupNavStep.MoveToNpc)
            {
                case PickupNavStep.FindCandidate:
                    session.NavState.CompletedKeys.Clear();
                    session.ResetNavigationStates();
                    session.NextActionUtc = now.AddMilliseconds(CultivoQuestCycleHelpers.StepDelayMs);
                    session.Stage = QuestCycleStage.GoToPickupNpc;
                    return true;

                case PickupNavStep.MoveToNpc:
                default:
                    if (CultivoMovementModule.NavigateWithFlightSupport(
                        player, cfg, session, session.NavState, best, "[QuestCycle:Pegar]", arrivalRadius: 5.0, passQuestAndNpcIds: true))
                    {
                        var matchedQuest = news.FirstOrDefault(q =>
                            q != null &&
                            q.normalquest &&
                            q.FromNpcId != 0u &&
                            ((q.requireoption && q.optionid == best.QuestId) || q.QuestId == best.QuestId));

                        uint parentId = matchedQuest != null ? matchedQuest.QuestId : best.QuestId;
                        uint optionId = (matchedQuest != null && matchedQuest.requireoption && matchedQuest.optionid != 0u)
                            ? matchedQuest.optionid
                            : 0u;

                        session.NavState.CompletedKeys.Add(best.BuildKey());
                        session.ActiveQuestId = parentId;
                        session.TurnInQuestId = best.QuestId;
                        session.TurnInNpcId = best.LookupId;
                        session.Stage = QuestCycleStage.AcceptQuestAndCloseDialog;
                        session.ResetDialogSequence();
                        session.OptionQuestId = optionId;
                        session.NextActionUtc = DateTime.MinValue;
                    }
                    return true;
            }
        }

        private static bool HandleAcceptQuestAndCloseDialog(PlayerCore player, QuestCycleSession session)
        {
            DateTime now = DateTime.UtcNow;

            var npc = CultivoQuestCycleHelpers.FindNearbyNpcByLookupId(player, session.TurnInNpcId);
            uint npcServerId = npc != null ? npc.ServerId : 0u;

            if (npcServerId == 0u && player.NpcDialogIsOpen == 0)
            {
                session.ResetDialogSequence();
                session.NavState.ResetCurrentTarget();
                session.Stage = QuestCycleStage.GoToPickupNpc;
                return true;
            }

            if (npc != null && CultivoMovementModule.ApproachNpcIfNeeded(player, session, now, npc.X, npc.Y, npc.Z, useAutoPath: false, maxDist: 4.5))
                return true;

            if (npcServerId != 0u && player.NpcDialogIsOpen == 0)
            {
                if (player.TargetId != npcServerId)
                    player.SelectTargetById(npcServerId);

                if (now >= session.NextActionUtc)
                {
                    player.OpenDialogWithNpcId(npcServerId);
                    session.NextActionUtc = now.AddMilliseconds(500);
                }
                return true;
            }

            if (now < session.NextActionUtc)
                return true;

            if (session.ActiveQuestId != 0u)
            {
                if (session.OptionQuestId != 0u)
                {
                    player.PickupNewQuest(session.ActiveQuestId);
                    System.Threading.Thread.Sleep(1000);
                    player.PickupNewQuest(session.OptionQuestId);
                }
                else
                {
                    if (!player.PickupNewQuest(session.ActiveQuestId))
                    {
                        session.NextActionUtc = now.AddMilliseconds(CultivoQuestCycleHelpers.StepDelayMs);
                        return true;
                    }
                }
            }

            CultivoDialogModule.CloseDialogCleanly(player, "[QuestCycle:Dialogo]");
            session.ActiveQuestId = 0u;
            session.TurnInQuestId = 0u;
            session.TurnInNpcId = 0u;
            session.ResetDialogSequence();
            session.ResetNavigationStates();
            session.NextActionUtc = now.AddMilliseconds(CultivoQuestCycleHelpers.StepDelayMs);
            session.Stage = QuestCycleStage.CompleteActiveQuests;
            return true;
        }
    }
}