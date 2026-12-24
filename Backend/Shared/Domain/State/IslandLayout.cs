using System;
using System.Globalization;
using Dravio.Domain.Presenters;

namespace Dravio.Domain.State
{
    /// <summary>Moves a building that already stands (S24 §4): free, no builder, and a running upgrade keeps its time.</summary>
    public static class IslandLayout
    {
        public const string MoveEndpoint = "building.move";

        internal static string Move(IslandState s, string target, string payload)
        {
            if (!s.Account.TutorialDone) return "FEATURE_LOCKED";
            var b = s.Building(target);
            var def = b == null ? null : BuildingCatalog.P1.Get(b.TypeId);
            if (def == null) return "NOT_OWNED";
            int[] cell = new int[2];
            string[] parts = (payload ?? "").Split('&');
            if (parts.Length != 2) return "TARGET_INVALID";
            for (int i = 0; i < 2; i++)
            {
                string key = i == 0 ? "x=" : "y=";
                if (!parts[i].StartsWith(key, StringComparison.Ordinal) ||
                    !int.TryParse(parts[i].Substring(2), NumberStyles.None, CultureInfo.InvariantCulture, out cell[i]) ||
                    cell[i] > BuildingCatalog.IslandSize) return "TARGET_INVALID";
            }
            if (CatalogPresenter.PlaceBlock(s, BuildingCatalog.P1, def.Footprint, cell[0], cell[1], Core.Text.Lang.Vi, b.Id) != null)
                return "CELL_OCCUPIED";
            (b.X, b.Y) = (cell[0], cell[1]);
            return null;
        }
    }
}
