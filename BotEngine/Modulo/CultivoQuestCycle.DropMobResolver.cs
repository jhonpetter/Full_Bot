using System.Collections.Generic;
using System.Linq;

namespace Full_Bot
{
    public static partial class CultivoQuestCycle
    {
        private static List<uint> GetPendingMobIdsForItemsLocal(
            ActiveQuestInfo quest,
            IEnumerable<uint> pendingItemIds)
        {
            var result = new List<uint>();
            if (quest == null || pendingItemIds == null)
                return result;

            var wantedItems = new HashSet<uint>(pendingItemIds.Where(id => id > 0u));
            if (wantedItems.Count == 0)
                return result;

            void CollectFromNode(ActiveQuestInfo node)
            {
                if (node == null) return;

                if (node.Targets != null)
                {
                    foreach (var t in node.Targets)
                    {
                        if (t == null || t.MobId == 0u || t.ItemId == 0u)
                            continue;

                        bool itemStillNeeded = wantedItems.Contains(t.ItemId) &&
                            (t.ItemsRequired == 0u || t.ItemsCollected < t.ItemsRequired);

                        if (itemStillNeeded && !result.Contains(t.MobId))
                            result.Add(t.MobId);
                    }
                }

                if (node.Children != null)
                {
                    foreach (var child in node.Children)
                        CollectFromNode(child);
                }
            }

            CollectFromNode(quest);
            return result;
        }

        private static List<uint> ResolveEffectiveMobIds(
            PlayerCore player,
            ActiveQuestInfo rootQuest,
            List<uint> pendingMobs,
            List<uint> pendingItems)
        {
            var ids = new List<uint>();
            if (pendingMobs != null)
                ids.AddRange(pendingMobs.Where(id => id > 0u));

            if (pendingItems != null && pendingItems.Count > 0 && rootQuest != null)
            {
                ids.AddRange(GetPendingMobIdsForItemsLocal(rootQuest, pendingItems));

                var chain = CultivoQuestCycleHelpers.GetQuestChain(player, rootQuest.QuestId);
                if (chain != null)
                {
                    foreach (var node in chain)
                        ids.AddRange(GetPendingMobIdsForItemsLocal(node, pendingItems));
                }
            }

            return ids.Distinct().ToList();
        }
    }
}