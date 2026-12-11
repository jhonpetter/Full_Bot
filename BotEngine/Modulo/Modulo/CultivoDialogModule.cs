using System;
using System.Threading;

namespace Full_Bot
{
    internal static class CultivoDialogModule
    {
        internal static bool StepSelectOrOpenNpcDialog(
            PlayerCore player,
            QuestCycleSession session,
            uint npcServerId,
            DateTime now)
        {
            if (player == null || session == null)
                return false;

            if (player.NpcDialogIsOpen != 0)
                return true;

            if (npcServerId != 0u && now >= session.NextActionUtc)
            {
                if (player.TargetId != npcServerId)
                    player.TargetId = npcServerId;

                player.OpenDialogWithNpcId(npcServerId);
                session.NextActionUtc = now.AddMilliseconds(CultivoQuestCycleHelpers.StepDelayMs);
            }

            return player.NpcDialogIsOpen != 0;
        }

        internal static int CloseDialogCleanly(PlayerCore player, string logTag, int maxAttempts = 30, int sleepMs = 100)
        {
            if (player == null)
                return 0;

            int attempts = 0;
            while (player.NpcDialogIsOpen != 0 && attempts < maxAttempts)
            {
                player.CloseNpcDialogWindow();
                attempts++;
                Thread.Sleep(sleepMs);
            }

            CultivoNavigationBase.Log($"{logTag} Janela fechada? {player.NpcDialogIsOpen == 0} (tentativas={attempts}).");
            return attempts;
        }
    }
}
