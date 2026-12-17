using System;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    // Pick one bystander from the freshly projected island. Distances use the
    // current walking positions, not the resting spots or server coordinates.
    public struct LocalHarvestObserver
    {
        const float Radius = 16f; // Scene metres. Cosmetic only.
        public string DragonId { get; private set; }
        float _best;

        public void Consider(SceneDragonVM dragon, float dx, float dz)
        {
            if (dragon == null || string.IsNullOrWhiteSpace(dragon.DragonId) || dragon.Working ||
                dragon.Badge != DragonBadge.None || dragon.IdleStyle != DragonIdleStyle.Playful) return;
            float distance = dx * dx + dz * dz;
            if (!(distance > .01f && distance <= Radius * Radius)) return;
            if (DragonId != null && (distance > _best ||
                (distance == _best && string.CompareOrdinal(dragon.DragonId, DragonId) >= 0))) return;
            DragonId = dragon.DragonId;
            _best = distance;
        }
    }
}
