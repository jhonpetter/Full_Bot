using System;

namespace Full_Bot
{
    public static partial class CultivoQuestCycle
    {
        private enum PointDistributeStep
        {
            Skip,
            DistributeNow
        }

        private static bool HandleDistributePoints(
            PlayerCore player,
            CharBotConfig cfg,
            QuestCycleSession session)
        {
            var pts = cfg != null ? cfg.CultivoPoints : null;
            int currentLevel = player != null ? (int)player.Level : 0;
            uint available = player != null ? player.AvailablePoints : 0u;

            PointDistributeStep step;
            CultivoStatBlock block = null;

            if (pts == null || !pts.Enabled || currentLevel < 1 || available == 0u)
            {
                step = PointDistributeStep.Skip;
            }
            else if (session.LastPointsDistributedLevel == currentLevel)
            {
                step = PointDistributeStep.Skip;
            }
            else
            {
                block = pts.ResolveStatBlockForLevel(currentLevel);
                step = (block != null && block.Total > 0u)
                    ? PointDistributeStep.DistributeNow
                    : PointDistributeStep.Skip;
            }

            switch (step)
            {
                case PointDistributeStep.DistributeNow:
                    {
                        uint rem = available;
                        uint con = Math.Min(block.Con, rem);
                        rem -= con;

                        uint intPts = Math.Min(block.Int, rem);
                        rem -= intPts;

                        uint str = Math.Min(block.Str, rem);
                        rem -= str;

                        uint dex = Math.Min(block.Dex, rem);

                        if ((con + intPts + str + dex) > 0u)
                        {
                            bool ok = player.DistributeStatusPoints(con, intPts, str, dex);
                            CultivoNavigationBase.Log(string.Format(
                                "[QuestCycle:Pontos] Lv={0} | Disponiveis={1} | CON={2}, INT={3}, STR={4}, DES={5} -> Ok={6}",
                                currentLevel,
                                available,
                                con,
                                intPts,
                                str,
                                dex,
                                ok));
                        }

                        session.LastPointsDistributedLevel = currentLevel;
                        session.Stage = QuestCycleStage.CompleteActiveQuests;
                        return true;
                    }

                case PointDistributeStep.Skip:
                default:
                    {
                        session.Stage = QuestCycleStage.CompleteActiveQuests;
                        return true;
                    }
            }
        }
    }
}