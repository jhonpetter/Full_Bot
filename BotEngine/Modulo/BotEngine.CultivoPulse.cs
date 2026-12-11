namespace Full_Bot
{
    public partial class BotEngine
    {
        partial void PulseAutoCultivoSolo(PlayerSession session)
        {
            if (session?.Player == null || CharConfig == null) return;
            CultivoQuestCycle.ExecutarCicloQuest(session.Player, CharConfig);
        }

        partial void PulseAutoCultivoGrupo(PlayerSession session)
        {
            if (session?.Player == null || CharConfig == null) return;
            // CultivoQuestCycleTest.ExecutarCicloQuest(session.Player, CharConfig);
        }
    }
}