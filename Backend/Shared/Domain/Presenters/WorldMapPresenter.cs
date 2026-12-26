using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>Shared map geometry for the read-only Editor preview and persistent expeditions.</summary>
    public static class WorldMapPresenter
    {
        public const string HomeId = "POI_019";

        public static bool Available(IslandState state) => state.World.Enabled &&
            state.Account.TutorialDone && state.Account.HqLevel >= WorldCatalog.HqMin;

        public static bool Unknown(IslandState state, WorldPoi poi) =>
            Available(state) && poi.Id != HomeId && !state.World.Discovered.Contains(poi.Id);

        public static string MissionType(IslandState state, WorldPoi poi)
        {
            if (!Available(state) || poi == null || poi.MinHq > state.Account.HqLevel || poi.Id == HomeId) return null;
            if (Unknown(state, poi)) return "scout";
            if (Expeditions.CanGather(poi)) return Expeditions.IsOpen(state, poi) ? "gather" : null;
            return Expeditions.Encounter(poi.Id) != null ? "combat" : null;
        }

        static string Name(IslandState state, WorldPoi poi) =>
            Unknown(state, poi) ? $"({poi.X}, {poi.Y})" : poi.NameVi;

        /// <summary>Khung vẽ: hàng/cột có điểm + 1 ô đệm (dữ liệu mới dùng y 2–7 của lưới 32 × 24).</summary>
        public static (int minX, int minY, int maxX, int maxY) Bounds(WorldCatalog w)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var p in w.Pois)
            {
                if (p.X < minX) minX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.X > maxX) maxX = p.X;
                if (p.Y > maxY) maxY = p.Y;
            }
            return (System.Math.Max(0, minX - 1), System.Math.Max(0, minY - 1),
                System.Math.Min(WorldCatalog.Width - 1, maxX + 1), System.Math.Min(WorldCatalog.Height - 1, maxY + 1));
        }

        public static WorldMapVM Screen(IslandState s, WorldCatalog w, string selectedId, Lang lang, long now = 0)
        {
            int hq = s.Account.HqLevel;
            var b = Bounds(w);
            var vm = new WorldMapVM
            {
                TitleText = Loc.Get("ui.world.title", lang),
                NoteText = Available(s) ? new Text2("Đã mở", "Charted").Get(lang) +
                    $"  {s.World.Discovered.Count}/{w.Pois.Count}" : Loc.Get("ui.world.preview_note", lang),
                Columns = b.maxX - b.minX + 1,
                Rows = b.maxY - b.minY + 1,
                OriginX = b.minX,
                OriginY = b.minY,
            };
            if (w.Get(selectedId) == null) selectedId = HomeId;
            foreach (var p in w.Pois)
            {
                bool locked = hq < p.MinHq;
                vm.Nodes.Add(new WorldNodeVM
                {
                    Id = p.Id,
                    UxId = "world.poi." + p.Id,
                    NameText = Name(s, p),
                    X = p.X - b.minX,
                    Y = p.Y - b.minY,
                    Kind = Unknown(s, p) ? "fog" : p.Type == "resource" || p.Type == "community_resource" ? "res." + p.Resource : p.Type,
                    Glyph = Unknown(s, p) ? "?" : Glyph(p),
                    Home = p.Id == HomeId,
                    Locked = locked,
                    LockText = locked ? Loc.Format("ui.world.hq_short", lang, ("n", p.MinHq.ToString())) : null,
                    Selected = p.Id == selectedId,
                });
            }
            foreach (var r in w.Routes)
            {
                var a = w.Get(r.From);
                var c = w.Get(r.To);
                if (a == null || c == null) continue;
                vm.Routes.Add(new WorldRouteVM { Id = r.Id, FromX = a.X - b.minX, FromY = a.Y - b.minY, ToX = c.X - b.minX, ToY = c.Y - b.minY, Sea = r.Sea });
            }
            vm.Detail = Detail(s, w.Get(selectedId), w, hq, lang, now);
            return vm;
        }

        static string Glyph(WorldPoi p)
        {
            switch (p.Type)
            {
                case "home_anchor": return "⚓";
                case "npc": return "N";
                case "ruin": return "R";
                case "scout": return "◎";
                case "meeting": return "♦";
                default: return p.Tier > 0 ? p.Tier.ToString() : "•";
            }
        }

        static WorldPoiDetailVM Detail(IslandState s, WorldPoi p, WorldCatalog w, int hq, Lang lang, long now)
        {
            var d = new WorldPoiDetailVM { Id = p.Id, NameText = Name(s, p) };
            bool resource = p.Type == "resource" || p.Type == "community_resource";
            d.KindText = Unknown(s, p) ? new Text2("Vùng chưa khám phá", "Uncharted waters").Get(lang) : resource
                ? Loc.Format("ui.world.kind." + p.Type, lang, ("res", Loc.Get("res." + p.Resource, lang)), ("tier", p.Tier.ToString()))
                : Loc.Get("ui.world.kind." + p.Type, lang);
            if (resource && p.Stock > 0 && !Unknown(s, p))
            {
                long stock = Available(s) && Expeditions.CanGather(p) ? s.World.Stock(p.Id, now) : p.Stock;
                d.Lines.Add(Loc.Format("ui.world.stock", lang, ("n", Fmt.Number(stock, NumberStyle.Full, lang))));
            }
            double tiles = DistanceFromHome(w, p.Id);
            if (tiles > 0)
                d.Lines.Add(Loc.Format("ui.world.distance", lang, ("n", Decimal1(tiles, lang))));
            d.Lines.Add(hq >= p.MinHq
                ? Loc.Format("ui.world.hq_ok", lang, ("n", p.MinHq.ToString()))
                : Loc.Format("ui.world.hq_need", lang, ("n", p.MinHq.ToString())));
            // The campaign uses a two-step command. Never enable the preview's one-step action.
            d.Send = new ActionVM
            {
                UxId = "world.send", LabelText = Loc.Get("ui.world.send", lang), Enabled = false,
                DisabledReasonText = Loc.Get("ui.world.send_locked", lang),
            };
            return d;
        }

        static string Decimal1(double v, Lang lang)
        {
            string s = System.Math.Round(v, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            return lang == Lang.Vi ? s.Replace('.', ',') : s;
        }

        /// <summary>Số ô ngắn nhất từ Bến Khởi Hành theo tuyến (hai chiều); 0 với chính bến, -1 nếu không tới được.</summary>
        public static double DistanceFromHome(WorldCatalog w, string target)
        {
            Route(w, target, out double tiles);
            return tiles;
        }

        internal static string[] Route(WorldCatalog map, string dest, out double tiles)
        {
            const string home = HomeId;
            var open = new List<string> { home };
            var distance = new Dictionary<string, double> { [home] = 0 };
            var parent = new Dictionary<string, string>();
            tiles = -1;
            while (open.Count > 0)
            {
                int i = 0;
                for (int j = 1; j < open.Count; j++)
                    if (distance[open[j]] < distance[open[i]]) i = j;
                string here = open[i];
                open.RemoveAt(i);
                if (here == dest)
                {
                    var path = new List<string> { here };
                    while (here != home) path.Add(here = parent[here]);
                    path.Reverse();
                    tiles = distance[dest];
                    return path.ToArray();
                }
                foreach (var edge in map.Routes)
                {
                    string next = edge.From == here ? edge.To : edge.To == here ? edge.From : null;
                    if (next == null) continue;
                    double candidate = distance[here] + edge.Tiles;
                    if (distance.TryGetValue(next, out double best) && candidate >= best) continue;
                    parent[next] = here;
                    distance[next] = candidate;
                    if (!open.Contains(next)) open.Add(next);
                }
            }
            return null;
        }
    }
}
