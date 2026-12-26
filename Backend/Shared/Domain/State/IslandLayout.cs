using System;
using System.Globalization;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    /// <summary>Moves and turns a building that already stands (S24 §2.1, §4): free, no builder, and a running upgrade keeps its time.</summary>
    public static class IslandLayout
    {
        public const string MoveEndpoint = "building.move";

        internal static string Move(IslandState s, string target, string payload)
        {
            if (!s.Account.TutorialDone) return "FEATURE_LOCKED";
            var b = s.Building(target);
            var def = b == null ? null : BuildingCatalog.P1.Get(b.TypeId);
            if (def == null) return "NOT_OWNED";
            if (!Spot(payload, b.Rotation, out int x, out int y, out int turn)) return "TARGET_INVALID";
            if (CatalogPresenter.PlaceBlock(s, BuildingCatalog.P1, def.Footprint, x, y, Core.Text.Lang.Vi, b.Id) != null)
                return "CELL_OCCUPIED";
            (b.X, b.Y, b.Rotation) = (x, y, turn);
            return null;
        }

        /// <summary>"x=20&amp;y=30", then "&amp;rot=90" when it also turns; without it the piece keeps facing <paramref name="facing"/>.</summary>
        internal static bool Spot(string payload, int facing, out int x, out int y, out int turn)
        {
            x = y = 0;
            turn = facing;
            string[] parts = (payload ?? "").Split('&');
            return parts.Length is 2 or 3 && Number(parts[0], "x=", out x) && Number(parts[1], "y=", out y) &&
                x < BuildingCatalog.IslandSize && y < BuildingCatalog.IslandSize &&
                (parts.Length == 2 || Number(parts[2], "rot=", out turn) && turn is 0 or 90 or 180 or 270);
        }

        static bool Number(string part, string key, out int n)
        {
            n = 0;
            return part.StartsWith(key, StringComparison.Ordinal) &&
                int.TryParse(part.Substring(key.Length), NumberStyles.None, CultureInfo.InvariantCulture, out n);
        }

        internal static bool IsTurn(int angle) => angle is 90 or 180 or 270;
    }
}
