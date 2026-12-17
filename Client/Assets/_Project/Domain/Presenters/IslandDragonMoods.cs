using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    public enum IslandDragonMood { None, Sick, Hungry, Tired, Resting, Sleeping, Eating, Happy, Playing }

    // A single caption for the local island. Needs come from H04's verified
    // projection. Gestures may decorate an idle dragon but never clear a need.
    public static class IslandDragonMoods
    {
        public static IslandDragonMood Resolve(SceneDragonVM actor, bool night, bool eating,
            bool happy, bool playing, bool reducedMotion)
        {
            if (actor == null || actor.Working || actor.IdleStyle == DragonIdleStyle.Default)
                return IslandDragonMood.None;
            switch (actor.Badge)
            {
                case DragonBadge.Sick: return IslandDragonMood.Sick;
                case DragonBadge.Hungry: return IslandDragonMood.Hungry;
                case DragonBadge.Tired: return IslandDragonMood.Tired;
            }
            if (night) return IslandDragonMood.Sleeping;
            if (!reducedMotion)
            {
                if (eating) return IslandDragonMood.Eating;
                if (happy) return IslandDragonMood.Happy;
                if (playing && actor.IdleStyle == DragonIdleStyle.Playful) return IslandDragonMood.Playing;
            }
            return actor.IdleStyle == DragonIdleStyle.Rest ? IslandDragonMood.Resting : IslandDragonMood.None;
        }

        public static string LabelKey(IslandDragonMood mood) => mood switch
        {
            IslandDragonMood.Sick => DragonPresenter.BadgeKey(DragonBadge.Sick),
            IslandDragonMood.Hungry => DragonPresenter.BadgeKey(DragonBadge.Hungry),
            IslandDragonMood.Tired => DragonPresenter.BadgeKey(DragonBadge.Tired),
            IslandDragonMood.Resting => "ui.task.resting",
            IslandDragonMood.Sleeping => "ui.auth_island.mood_sleeping",
            IslandDragonMood.Eating => "ui.auth_island.mood_eating",
            IslandDragonMood.Happy => "ui.auth_island.mood_happy",
            IslandDragonMood.Playing => "ui.auth_island.mood_playing",
            _ => null
        };
    }
}
