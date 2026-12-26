using System;
using System.Collections.Generic;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// PVE_DAILY_SCALE (reward_tables.json): the first rewarded repeat win of a day on stage 15 or later adds one Ancient Scale.
    /// Only the third evolution uses it, so it comes with that switch.
    /// </summary>
    internal static class DailyScale
    {
        const string Item = "ITM_008", Counter = "pve_daily_scale";
        const int FromStage = 15;

        internal static QuestReward[] With(IslandState s, PveStageDef stage) =>
            !s.Evolution.ThirdEnabled || s.Quests.Daily.ContainsKey(Counter) || int.Parse(stage.Id.Substring(4)) < FromStage ? stage.RepeatWin
                : new List<QuestReward>(stage.RepeatWin) { new QuestReward { Type = QuestReward.Kind.Item, Id = Item, Qty = 1 } }.ToArray();

        internal static void Note(IslandState s, BattleOutcome won)
        {
            if (Array.Exists(won.Rewards, r => r.Type == QuestReward.Kind.Item && r.Id == Item)) s.Quests.Daily[Counter] = 1;
        }
    }
}
