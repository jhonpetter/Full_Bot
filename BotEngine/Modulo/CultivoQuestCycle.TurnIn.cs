using System;
using System.Collections.Generic;
using System.Linq;

namespace Full_Bot
{
    public static partial class CultivoQuestCycle
    {
        private enum ReturnStep
        {
            InvalidTarget,
            MoveToTurnIn
        }

        private static bool HandleReturnToTurnInNpc(
            PlayerCore player,
            CharBotConfig cfg,
            QuestCycleSession session,
            List<ActiveQuestInfo> activeQuests,
            List<(ActiveQuestInfo Root, List<uint> PendingMobs, List<uint> PendingItems)> pendingQuestEntries,
            ActiveQuestInfo readyTurnInNode)
        {
            uint turnInId = session.TurnInNpcId != 0u
                ? session.TurnInNpcId
                : (readyTurnInNode != null ? readyTurnInNode.ToNpcId : 0u);

            uint lookupQuestId = session.TurnInQuestId != 0u
                ? session.TurnInQuestId
                : (readyTurnInNode != null ? readyTurnInNode.QuestId : session.ActiveQuestId);

            var allActive = player.GetAllActiveQuestsFlat() ?? activeQuests ?? new List<ActiveQuestInfo>();
            if (lookupQuestId != 0u && !CultivoQuestCycleHelpers.IsQuestStillActive(player, allActive, lookupQuestId))
            {
                CultivoQuestCycleHelpers.ClearStaleTurnInState(session, "[QuestCycle:VoltarFallback]");
                session.Stage = pendingQuestEntries.Count > 0
                    ? QuestCycleStage.CompleteActiveQuests
                    : QuestCycleStage.GoToPickupNpc;
                return true;
            }

            var turnInTargets = new List<NavigationTarget>();
            if (turnInId != 0u)
                CultivoNavigationBase.ResolveQuestTargets(player, lookupQuestId, turnInId, true, turnInTargets);

            var bestReturn = turnInTargets.OrderBy(t => t.Distance).FirstOrDefault();
            ReturnStep step = (turnInId == 0u || bestReturn == null) ? ReturnStep.InvalidTarget : ReturnStep.MoveToTurnIn;

            switch (step)
            {
                case ReturnStep.InvalidTarget:
                    if (turnInId == 0u)
                    {
                        session.Stage = QuestCycleStage.GoToPickupNpc;
                        session.ResetDialogSequence();
                        session.ResetNavigationStates();
                        return true;
                    }
                    CultivoNavigationBase.Log($"[QuestCycle:Voltar] NPC de entrega ID={turnInId} (Quest={lookupQuestId}) sem coordenada.");
                    return false;

                case ReturnStep.MoveToTurnIn:
                default:
                    if (CultivoMovementModule.NavigateWithFlightSupport(
                        player, cfg, session, session.NavState, bestReturn, "[QuestCycle:Voltar]", arrivalRadius: 2.8, passQuestAndNpcIds: true))
                    {
                        var npc = CultivoQuestCycleHelpers.FindNearbyNpcByLookupId(player, turnInId);
                        float x = npc != null ? npc.X : bestReturn.X;
                        float y = npc != null ? npc.Y : bestReturn.Y;
                        float z = npc != null ? npc.Z : bestReturn.Z;

                        if (CultivoMovementModule.ApproachNpcIfNeeded(player, session, DateTime.UtcNow, x, y, z, useAutoPath: true, maxDist: 2.8))
                            return true;

                        session.ActiveQuestId = lookupQuestId;
                        session.TurnInQuestId = lookupQuestId;
                        session.TurnInNpcId = turnInId;
                        session.Stage = QuestCycleStage.TurnInQuest;
                        session.ResetDialogSequence();
                        session.NextActionUtc = DateTime.UtcNow.AddMilliseconds(CultivoQuestCycleHelpers.StepDelayMs);
                    }
                    return true;
            }
        }

        private static bool HandleTurnInQuest(
            PlayerCore player,
            CharBotConfig cfg,
            QuestCycleSession session,
            List<ActiveQuestInfo> activeQuests,
            ActiveQuestInfo readyTurnInNode)
        {
            DateTime now = DateTime.UtcNow;
            if (now < session.NextActionUtc)
                return true;

            if (!CultivoMovementModule.EnsureGrounded(player, session, now, "[QuestCycle:Entregar]"))
                return true;

            var allActive = player.GetAllActiveQuestsFlat() ?? activeQuests ?? new List<ActiveQuestInfo>();
            uint refQuestId = session.TurnInQuestId != 0u
                ? session.TurnInQuestId
                : (readyTurnInNode != null ? readyTurnInNode.QuestId : session.ActiveQuestId);

            var chain = CultivoQuestCycleHelpers.GetQuestChain(player, refQuestId);
            var currentActive = chain.FirstOrDefault(q => q != null && q.QuestId == refQuestId)
                ?? allActive.FirstOrDefault(q => q != null && q.QuestId == refQuestId);

            var targetQuest = CultivoQuestCycleHelpers.FindReadyTurnInNode(player, chain, readyTurnInNode ?? currentActive)
                ?? readyTurnInNode
                ?? currentActive;

            uint finishQuestId = targetQuest != null && targetQuest.QuestId != 0
                ? targetQuest.QuestId
                : refQuestId;

            if (finishQuestId != 0u && !CultivoQuestCycleHelpers.IsQuestStillActive(player, allActive, finishQuestId))
            {
                if (player.NpcDialogIsOpen != 0)
                    CultivoDialogModule.CloseDialogCleanly(player, "[QuestCycle:Entregar]");

                session.ActiveQuestId = 0u;
                session.TurnInQuestId = 0u;
                session.TurnInNpcId = 0u;
                session.ResetDialogSequence();
                session.ResetNavigationStates();
                session.NextActionUtc = now.AddMilliseconds(CultivoQuestCycleHelpers.StepDelayMs);
                session.ReturnStageAfterShop = QuestCycleStage.GoToPickupNpc;
                session.Stage = QuestCycleStage.BuySkills;
                return true;
            }

            uint npcLookupId = session.TurnInNpcId != 0u
                ? session.TurnInNpcId
                : (targetQuest != null ? targetQuest.ToNpcId : 0u);

            var npc = CultivoQuestCycleHelpers.FindNearbyNpcByLookupId(player, npcLookupId);
            uint npcServerId = npc != null ? npc.ServerId : 0u;

            if (npcServerId == 0u && player.NpcDialogIsOpen == 0)
            {
                session.TurnInNpcId = npcLookupId;
                session.ResetDialogSequence();
                session.ResetNavigationStates();
                session.Stage = QuestCycleStage.ReturnToTurnInNpc;
                return true;
            }

            if (npc != null && CultivoMovementModule.ApproachNpcIfNeeded(player, session, now, npc.X, npc.Y, npc.Z, useAutoPath: true, maxDist: 2.8))
                return true;

            if (npcServerId != 0u && player.TargetId != npcServerId)
            {
                player.SelectTargetById(npcServerId);
                session.NextActionUtc = now.AddMilliseconds(CultivoQuestCycleHelpers.StepDelayMs);
                return true;
            }

            if (npcServerId != 0u && player.NpcDialogIsOpen == 0)
            {
                player.OpenDialogWithNpcId(npcServerId);
                session.NextActionUtc = now.AddMilliseconds(CultivoQuestCycleHelpers.StepDelayMs);
                return true;
            }

            CharBuildType buildType = CultivoQuestCycleHelpers.ResolveBuildTypeFromClass(player, cfg);
            QuestRewardItemInfo chosenReward = CultivoQuestRewardSelector.EscolherRecompensa(
                player, targetQuest, buildType, logDetails: true, cfg: cfg);

            int? rewardIdx = chosenReward != null ? (int?)chosenReward.Index : null;
            HashSet<int> occupiedBefore = null;
            if (chosenReward != null && chosenReward.ItemId != 0u)
            {
                occupiedBefore = new HashSet<int>(
                    (player.GetBagItems() ?? new List<InventoryItemInfo>())
                        .Where(i => i != null && i.ItemId == chosenReward.ItemId)
                        .Select(i => i.Slot));
            }

            if (!player.FinishQuestAtNpc(finishQuestId, rewardIdx))
            {
                session.NextActionUtc = now.AddMilliseconds(CultivoQuestCycleHelpers.StepDelayMs);
                return true;
            }

            if (chosenReward != null && chosenReward.ItemId != 0u)
                CultivoQuestCycleHelpers.EvaluateAndEquipRewardFromBag(player, chosenReward, buildType, occupiedBefore, cfg);

            CultivoDialogModule.CloseDialogCleanly(player, "[QuestCycle:Entregar]");
            session.ActiveQuestId = 0u;
            session.TurnInQuestId = 0u;
            session.TurnInNpcId = 0u;
            session.ResetDialogSequence();
            session.ResetNavigationStates();
            session.NextActionUtc = now.AddMilliseconds(CultivoQuestCycleHelpers.StepDelayMs);
            session.ReturnStageAfterShop = QuestCycleStage.GoToPickupNpc;
            session.Stage = QuestCycleStage.BuySkills;
            return true;
        }
    }
}