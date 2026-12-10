using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    /// <summary>
    /// Bản xem trước Quần đảo (S72 `world_map`, P2) cho bản dev: đảo và tuyến theo tọa độ GameData, chạm một điểm
    /// xem thẻ chi tiết. Chưa gửi đoàn: nút Gửi đoàn khóa kèm lý do vì cổng P2 và thao tác viễn chinh chưa bật.
    /// </summary>
    public static class WorldMapPresenter
    {
        public const string HomeId = "POI_019";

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

        public static WorldMapVM Screen(IslandState s, WorldCatalog w, string selectedId, Lang lang)
        {
            int hq = s.Account.HqLevel;
            var b = Bounds(w);
            var vm = new WorldMapVM
            {
                TitleText = Loc.Get("ui.world.title", lang),
                NoteText = Loc.Get("ui.world.preview_note", lang),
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
                    NameText = p.NameVi,
                    X = p.X - b.minX,
                    Y = p.Y - b.minY,
                    Kind = p.Type == "resource" || p.Type == "community_resource" ? "res." + p.Resource : p.Type,
                    Glyph = Glyph(p),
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
            vm.Detail = Detail(w.Get(selectedId), w, hq, lang);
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

        static WorldPoiDetailVM Detail(WorldPoi p, WorldCatalog w, int hq, Lang lang)
        {
            var d = new WorldPoiDetailVM { Id = p.Id, NameText = p.NameVi };
            bool resource = p.Type == "resource" || p.Type == "community_resource";
            d.KindText = resource
                ? Loc.Format("ui.world.kind." + p.Type, lang, ("res", Loc.Get("res." + p.Resource, lang)), ("tier", p.Tier.ToString()))
                : Loc.Get("ui.world.kind." + p.Type, lang);
            if (resource && p.Stock > 0)
                d.Lines.Add(Loc.Format("ui.world.stock", lang, ("n", Fmt.Number(p.Stock, NumberStyle.Full, lang))));
            double tiles = DistanceFromHome(w, p.Id);
            if (tiles > 0)
                d.Lines.Add(Loc.Format("ui.world.distance", lang, ("n", Decimal1(tiles, lang))));
            d.Lines.Add(hq >= p.MinHq
                ? Loc.Format("ui.world.hq_ok", lang, ("n", p.MinHq.ToString()))
                : Loc.Format("ui.world.hq_need", lang, ("n", p.MinHq.ToString())));
            d.Send = new ActionVM
            {
                UxId = "world.send", LabelText = Loc.Get("ui.world.send", lang), Enabled = false,
                DisabledReasonText = Loc.Get("ui.world.send_locked", lang),
            };
            return d;
        }

        /// <summary>Số ô ngắn nhất từ Bến Khởi Hành theo tuyến (hai chiều); 0 với chính bến, -1 nếu không tới được.</summary>
        static string Decimal1(double v, Lang lang)
        {
            string s = System.Math.Round(v, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            return lang == Lang.Vi ? s.Replace('.', ',') : s;
        }

        public static double DistanceFromHome(WorldCatalog w, string target)
        {
            var dist = new Dictionary<string, double> { { HomeId, 0 } };
            var open = new List<string> { HomeId };
            while (open.Count > 0)
            {
                open.Sort((x, y) => dist[x].CompareTo(dist[y]));
                var cur = open[0];
                open.RemoveAt(0);
                if (cur == target) return dist[cur];
                foreach (var r in w.Routes)
                {
                    string next = r.From == cur ? r.To : r.To == cur ? r.From : null;
                    if (next == null) continue;
                    double nd = dist[cur] + r.Tiles;
                    if (dist.TryGetValue(next, out var old) && old <= nd) continue;
                    dist[next] = nd;
                    if (!open.Contains(next)) open.Add(next);
                }
            }
            return -1;
        }
    }
}
