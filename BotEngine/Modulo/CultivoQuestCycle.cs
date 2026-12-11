using System;
using System.Collections.Generic;
using System.Linq;

namespace Full_Bot
{
    public static partial class CultivoQuestCycle
    {
        private static QuestCycleStage _lastLoggedStage = (QuestCycleStage)(-1);
        private static uint _lastLoggedQuestId = 0u;

        private static void LogStageOnce(QuestCycleStage stage, uint questId, string message)
        {
            if (_lastLoggedStage == stage && _lastLoggedQuestId == questId)
                return;

            _lastLoggedStage = stage;
            _lastLoggedQuestId = questId;
            CultivoNavigationBase.Log(message);
        }

        public static bool ExecutarCicloQuest(PlayerCore player, CharBotConfig cfg)
        {
            if (player == null || player.Base == 0u)
            {
                CultivoNavigationBase.Log("[QuestCycle] Player inválido ou Base == 0.");
                return false;
            }

            if (cfg != null)
                cfg.NormalizeCultivoSettings(player.CharClass);

            var session = CultivoQuestCycleHelpers.GetSession(player);
            DateTime now = DateTime.UtcNow;

            if (cfg?.CultivoPoints != null &&
                cfg.CultivoPoints.Enabled &&
                player.AvailablePoints > 0u &&
                session.LastPointsDistributedLevel != (int)player.Level &&
                session.Stage != QuestCycleStage.BuySkills &&
                session.Stage != QuestCycleStage.BuyItems &&
                session.Stage != QuestCycleStage.TurnInQuest &&
                session.Stage != QuestCycleStage.AcceptQuestAndCloseDialog)
            {
                session.Stage = QuestCycleStage.DistributePoints;
            }

            var allActiveQuests = player.GetAllActiveQuestsFlat() ?? new List<ActiveQuestInfo>();
            var activeQuests = allActiveQuests
                .Where(q => q != null && q.normalquest)
                .ToList();

            CultivoNavigationBase.Log(string.Format(
                "[QuestCycle:Filtro] AtivasTotal={0} | AtivasNormais={1}",
                allActiveQuests.Count,
                activeQuests.Count));

            var pendingQuestEntries = new List<(ActiveQuestInfo Root, List<uint> PendingMobs, List<uint> PendingItems)>();
            ActiveQuestInfo readyRootQuest = null;
            ActiveQuestInfo readyTurnInNode = null;

            foreach (var q in activeQuests)
            {
                if (q == null)
                    continue;

                var qChain = CultivoQuestCycleHelpers.GetQuestChain(player, q.QuestId);
                var chainToCheck = qChain.Count > 0 ? qChain : new List<ActiveQuestInfo> { q };

                bool done = CultivoQuestCycleHelpers.AreQuestChainObjectivesCompleted(
                    player,
                    chainToCheck,
                    out var pMobs,
                    out var pItems);

                if (!done)
                {
                    pendingQuestEntries.Add((q, pMobs, pItems));
                    continue;
                }

                if (readyTurnInNode == null)
                {
                    var candidateNode = CultivoQuestCycleHelpers.FindReadyTurnInNode(player, chainToCheck, q);
                    if (candidateNode != null && candidateNode.ToNpcId != 0u)
                    {
                        readyRootQuest = q;
                        readyTurnInNode = candidateNode;
                    }
                }
            }

            if (session.TurnInQuestId != 0u &&
                !CultivoQuestCycleHelpers.IsQuestStillActive(player, activeQuests, session.TurnInQuestId) &&
                (session.Stage == QuestCycleStage.ReturnToTurnInNpc || session.Stage == QuestCycleStage.TurnInQuest))
            {
                CultivoQuestCycleHelpers.ClearStaleTurnInState(session, "[QuestCycle:FallbackQuestAusente]");
                session.Stage = pendingQuestEntries.Count > 0
                    ? QuestCycleStage.CompleteActiveQuests
                    : (readyTurnInNode != null ? QuestCycleStage.ReturnToTurnInNpc : QuestCycleStage.GoToPickupNpc);
            }

            bool hasPendingKillLoot = cfg != null &&
                player.NpcDialogIsOpen == 0 &&
                (session.HasKillSpot || session.PostKillLootWaitUntilUtc != DateTime.MinValue) &&
                CultivoQuestCycleHelpers.HasEligibleKillLootNearby(player, cfg, session, now);

            bool inShopSequence = session.Stage == QuestCycleStage.BuySkills || session.Stage == QuestCycleStage.BuyItems;

            if (!hasPendingKillLoot &&
                !inShopSequence &&
                session.Stage != QuestCycleStage.DistributePoints &&
                pendingQuestEntries.Count > 0 &&
                player.NpcDialogIsOpen == 0 &&
                session.Stage == QuestCycleStage.ReturnToTurnInNpc)
            {
                var allOtherPendingMobs = pendingQuestEntries
                    .SelectMany(x => ResolveEffectiveMobIds(player, x.Root, x.PendingMobs, x.PendingItems))
                    .Distinct()
                    .ToList();

                var aliveNearbyMobs = (player.GetNearbyMobs() ?? new List<WorldEntityInfo>())
                    .Where(m => m != null && m.ServerId != 0u && !CultivoQuestCycleHelpers.IsMobDead(m))
                    .ToList();

                bool hasPendingMobNearby = allOtherPendingMobs.Count > 0 &&
                    aliveNearbyMobs.Any(m => allOtherPendingMobs.Contains(m.TemplateId));

                if (hasPendingMobNearby || allOtherPendingMobs.Count > 0)
                {
                    var nextPending = pendingQuestEntries[0];
                    session.ActiveQuestId = nextPending.Root.QuestId;
                    session.TurnInQuestId = 0u;
                    session.TurnInNpcId = 0u;
                    session.Stage = QuestCycleStage.CompleteActiveQuests;
                    session.ResetDialogSequence();
                    session.ResetNavigationStates();
                }
            }

            bool shouldForceBuySkillsBeforePickup =
                cfg?.CultivoSkills != null &&
                cfg.CultivoSkills.Enabled &&
                player.Level >= 1u &&
                session.LastSkillPurchaseLevel != (int)player.Level &&
                IsLevelEligibleForPurchase((int)player.Level, cfg.CultivoSkills.StartLevel, cfg.CultivoSkills.EveryXLevels) &&
                session.Stage != QuestCycleStage.AcceptQuestAndCloseDialog;

            if (!hasPendingKillLoot && !inShopSequence && session.Stage != QuestCycleStage.DistributePoints)
            {
                if (pendingQuestEntries.Count > 0 &&
                    session.Stage != QuestCycleStage.CompleteActiveQuests &&
                    session.Stage != QuestCycleStage.ReturnToTurnInNpc &&
                    session.Stage != QuestCycleStage.TurnInQuest)
                {
                    var nextPending = pendingQuestEntries[0];
                    session.ActiveQuestId = nextPending.Root.QuestId;
                    session.Stage = QuestCycleStage.CompleteActiveQuests;
                    session.ResetDialogSequence();
                    session.ResetNavigationStates();
                }
                else if (pendingQuestEntries.Count == 0 &&
                         readyTurnInNode != null &&
                         session.Stage != QuestCycleStage.ReturnToTurnInNpc &&
                         session.Stage != QuestCycleStage.TurnInQuest)
                {
                    session.ActiveQuestId = readyRootQuest != null ? readyRootQuest.QuestId : readyTurnInNode.QuestId;
                    session.TurnInQuestId = readyTurnInNode.QuestId;
                    session.TurnInNpcId = readyTurnInNode.ToNpcId;
                    session.Stage = QuestCycleStage.ReturnToTurnInNpc;
                    session.ResetDialogSequence();
                    session.ResetNavigationStates();
                }
                else if (pendingQuestEntries.Count == 0 &&
                         readyTurnInNode == null &&
                         shouldForceBuySkillsBeforePickup &&
                         session.Stage != QuestCycleStage.GoToPickupNpc)
                {
                    session.ActiveQuestId = 0u;
                    session.TurnInQuestId = 0u;
                    session.TurnInNpcId = 0u;
                    session.ReturnStageAfterShop = QuestCycleStage.GoToPickupNpc;
                    session.Stage = QuestCycleStage.BuySkills;
                    session.ResetDialogSequence();
                    session.ResetNavigationStates();
                }
                else if (pendingQuestEntries.Count == 0 &&
                         readyTurnInNode == null &&
                         (session.Stage == QuestCycleStage.CompleteActiveQuests || session.Stage == QuestCycleStage.ReturnToTurnInNpc))
                {
                    session.ActiveQuestId = 0u;
                    session.TurnInQuestId = 0u;
                    session.TurnInNpcId = 0u;
                    session.Stage = QuestCycleStage.GoToPickupNpc;
                    session.ResetDialogSequence();
                    session.ResetNavigationStates();
                }
            }

            uint debugQuestId = pendingQuestEntries.Count > 0
                ? pendingQuestEntries[0].Root.QuestId
                : (readyTurnInNode != null ? readyTurnInNode.QuestId : 0u);

            string pMobsStr = pendingQuestEntries.Count > 0 ? string.Join(",", pendingQuestEntries[0].PendingMobs) : "";
            string pItemsStr = pendingQuestEntries.Count > 0 ? string.Join(",", pendingQuestEntries[0].PendingItems) : "";
            string effMobsStr = pendingQuestEntries.Count > 0
                ? string.Join(",", ResolveEffectiveMobIds(player, pendingQuestEntries[0].Root, pendingQuestEntries[0].PendingMobs, pendingQuestEntries[0].PendingItems))
                : "";

            LogStageOnce(
                session.Stage,
                debugQuestId,
                string.Format(
                    "[QuestCycle:Stage] Stage={0} | Quest={1} | Pendentes={2} | Mobs=[{3}] | EffMobs=[{4}] | Itens=[{5}] | ReadyNpc={6}",
                    session.Stage,
                    debugQuestId,
                    pendingQuestEntries.Count,
                    pMobsStr,
                    effMobsStr,
                    pItemsStr,
                    readyTurnInNode != null ? readyTurnInNode.ToNpcId : 0u));

            switch (session.Stage)
            {
                case QuestCycleStage.DistributePoints:
                    return HandleDistributePoints(player, cfg, session);

                case QuestCycleStage.CompleteActiveQuests:
                    return HandleCompleteActiveQuests(player, cfg, session, pendingQuestEntries);

                case QuestCycleStage.ReturnToTurnInNpc:
                    return HandleReturnToTurnInNpc(player, cfg, session, activeQuests, pendingQuestEntries, readyTurnInNode);

                case QuestCycleStage.TurnInQuest:
                    return HandleTurnInQuest(player, cfg, session, activeQuests, readyTurnInNode);

                case QuestCycleStage.BuySkills:
                    return HandleBuySkills(player, cfg, session);

                case QuestCycleStage.BuyItems:
                    return HandleBuyItems(player, cfg, session);

                case QuestCycleStage.GoToPickupNpc:
                    return HandleGoToPickupNpc(player, cfg, session);

                case QuestCycleStage.AcceptQuestAndCloseDialog:
                    return HandleAcceptQuestAndCloseDialog(player, session);

                default:
                    return false;
            }
        }
    }
}