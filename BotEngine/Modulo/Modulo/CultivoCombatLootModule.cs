using System;
using System.Collections.Generic;
using System.Linq;

namespace Full_Bot
{
    internal static class CultivoCombatLootModule
    {
        internal enum CombatPriorityStep
        {
            EngageAggressor,
            CollectNearbyKillLoot,
            EngageQuestMob,
            NavigateToMobZone
        }

        internal static CombatPriorityStep ResolveCombatPriority(
            PlayerCore player,
            CharBotConfig cfg,
            QuestCycleSession session,
            List<WorldEntityInfo> aliveNearbyMobs,
            List<uint> effectiveMobIds,
            DateTime now,
            out WorldEntityInfo selectedMob)
        {
            selectedMob = null;

            WorldEntityInfo currentTargetAliveMob = (player != null && player.TargetId != 0u && aliveNearbyMobs != null)
                ? aliveNearbyMobs.FirstOrDefault(m => m.ServerId == player.TargetId)
                : null;

            if (player != null && player.TargetId != 0u && currentTargetAliveMob == null)
                player.TargetId = 0u;

            bool hasActiveKillSpot = session != null &&
                (session.HasKillSpot || session.PostKillLootWaitUntilUtc != DateTime.MinValue);

            if (currentTargetAliveMob != null)
            {
                selectedMob = currentTargetAliveMob;
                return CombatPriorityStep.EngageAggressor;
            }

            if (hasActiveKillSpot &&
                CultivoQuestCycleHelpers.TryCollectCultivoLootNearKill(player, cfg, session, now))
            {
                return CombatPriorityStep.CollectNearbyKillLoot;
            }

            bool hasValidMobFilter = effectiveMobIds != null && effectiveMobIds.Count > 0;
            var questMob = hasValidMobFilter
                ? (aliveNearbyMobs ?? Enumerable.Empty<WorldEntityInfo>())
                    .FirstOrDefault(m => effectiveMobIds.Contains(m.TemplateId))
                : null;

            if (questMob != null)
            {
                bool isFlying = player != null && player.MoveMode == CultivoQuestCycleHelpers.MoveModeFlying;
                double distToQuestMob = CultivoMovementModule.Dist2D(player.X, player.Z, questMob.X, questMob.Z);

                if (isFlying)
                {
                    if (distToQuestMob <= 50.0 && session != null && now >= session.NextFlyControlUtc)
                    {
                        player.ToggleFlyState();
                        session.AppliedAltitudeForCurrentFlight = false;
                        session.NextFlyControlUtc = now.AddMilliseconds(2500);
                    }
                    return CombatPriorityStep.NavigateToMobZone;
                }

                if (session != null)
                {
                    session.EnteredMobHuntZone = true;
                    session.IdleInMobZoneSinceUtc = DateTime.MinValue;
                }
                selectedMob = questMob;
                return CombatPriorityStep.EngageQuestMob;
            }

            return CombatPriorityStep.NavigateToMobZone;
        }

        internal static uint CountItemInInventories(PlayerCore player, uint itemId, object inventoryFlag)
        {
            if (player == null || itemId == 0u)
                return 0u;

            string flagText = inventoryFlag?.ToString().ToLowerInvariant() ?? string.Empty;
            bool questOnly = flagText.Contains("quest") && !flagText.Contains("bag") && !flagText.Contains("normal");
            bool bagOnly = (flagText.Contains("bag") || flagText.Contains("normal")) && !flagText.Contains("quest");

            long total = 0;
            if (!bagOnly && player.GetQuestItems() != null)
                total += player.GetQuestItems().Where(it => it != null && it.ItemId == itemId).Sum(it => (long)it.Amount);

            if (!questOnly && player.GetBagItems() != null)
                total += player.GetBagItems().Where(it => it != null && it.ItemId == itemId).Sum(it => (long)it.Amount);

            return total > uint.MaxValue ? uint.MaxValue : (uint)Math.Max(0L, total);
        }
    }
}