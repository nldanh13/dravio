using System.Collections.Generic;

namespace WingsToLight.Domain.State
{
    public sealed class WorldPoi
    {
        public string Id;
        /// <summary>Tên chỉ có tiếng Việt trong dữ liệu (world_pois.name_vi).</summary>
        public string NameVi;
        /// <summary>resource · home_anchor · npc · ruin · scout · community_resource · meeting.</summary>
        public string Type;
        public string Resource;
        public int Tier;
        public int X, Y;
        public int MinHq;
        public long Stock;
        /// <summary>Quà khi rồng tới đây lần đầu (first_discovery_reward), null nếu không có.</summary>
        public string GiftId;
        public int Gift;
    }

    public sealed class WorldRoute
    {
        public string Id, From, To;
        public double Tiles;
        public bool Sea;
    }

    /// <summary>
    /// Quần đảo Quần đảo Mầm Xanh (P2, S72): sinh từ <c>world_regions.json</c>, <c>world_pois.json</c>, <c>world_routes.json</c>.
    /// Chỉ dùng cho bản xem trước trong bản dev; cổng P2 trong manifest vẫn tắt nên bản phát hành không mở màn này.
    /// </summary>
    public sealed class WorldCatalog
    {
        public const string RegionId = "REG_001";
        public const string RegionNameVi = "Quần đảo Mầm Xanh";
        public const int HqMin = 3;
        public const int Width = 32, Height = 24;

        /// <summary>Chỉ test bật cờ này; máy chủ không bao giờ bật.</summary>
        public static bool PreviewEnabled;

        public readonly List<WorldPoi> Pois = new List<WorldPoi>();
        public readonly List<WorldRoute> Routes = new List<WorldRoute>();
        readonly Dictionary<string, WorldPoi> _byId = new Dictionary<string, WorldPoi>();

        public static readonly WorldCatalog P2Preview = Create();

        public WorldPoi Get(string id) => id != null && _byId.TryGetValue(id, out var p) ? p : null;

        static WorldCatalog Create()
        {
            var c = new WorldCatalog();
            c.Fill();
            return c;
        }

        void Poi(string id, string name, string type, string resource, int tier, int x, int y, int minHq, long stock, string giftId = null, int gift = 0)
        {
            var p = new WorldPoi { Id = id, NameVi = name, Type = type, Resource = resource, Tier = tier, X = x, Y = y, MinHq = minHq, Stock = stock, GiftId = giftId, Gift = gift };
            Pois.Add(p);
            _byId[id] = p;
        }

        void Route(string id, string from, string to, double tiles, bool sea) =>
            Routes.Add(new WorldRoute { Id = id, From = from, To = to, Tiles = tiles, Sea = sea });

        // Sinh bằng script từ GameData/GCD-1.0/world_*.json. Không sửa tay.
        void Fill()
        {
            Poi("POI_001", "Bãi quả Lộc", "resource", "food", 1, 3, 4, 3, 1200);
            Poi("POI_002", "Rừng Cành Non", "resource", "wood", 1, 5, 2, 3, 1200);
            Poi("POI_003", "Mỏ đá Vân", "resource", "stone", 1, 5, 6, 3, 1200);
            Poi("POI_004", "Bãi vàng Cát", "resource", "gold", 1, 7, 4, 3, 1200);
            Poi("POI_005", "Rừng Gió Nhẹ", "resource", "wood", 2, 9, 2, 4, 2400);
            Poi("POI_006", "Bờ đá Nâu", "resource", "stone", 2, 9, 6, 4, 2400);
            Poi("POI_007", "Vườn quả Mây", "resource", "food", 3, 12, 2, 7, 4800);
            Poi("POI_008", "Lòng suối Vàng", "resource", "gold", 3, 12, 6, 7, 4800);
            Poi("POI_009", "Mỏ tinh thể Lam", "resource", "crystal", 4, 15, 3, 10, 400);
            Poi("POI_010", "Rừng Cổ Vân", "resource", "wood", 4, 15, 7, 10, 8000);
            Poi("POI_011", "Cánh đồng Mộc", "resource", "food", 5, 18, 2, 13, 14000);
            Poi("POI_012", "Vách đá Ngọc", "resource", "stone", 5, 18, 6, 13, 14000);
            Poi("POI_013", "Mỏ vàng Bình Minh", "resource", "gold", 6, 21, 2, 16, 24000);
            Poi("POI_014", "Mỏ tinh thể Sương", "resource", "crystal", 6, 21, 6, 16, 1200);
            Poi("POI_015", "Rừng Bóng Núi", "resource", "wood", 7, 25, 3, 19, 40000);
            Poi("POI_016", "Vách đá Vực", "resource", "stone", 7, 25, 7, 19, 40000);
            Poi("POI_017", "Vườn quả Cổ", "resource", "food", 8, 28, 2, 22, 64000);
            Poi("POI_018", "Mỏ tinh thể Vực Sâu", "resource", "crystal", 8, 28, 6, 22, 3200);
            Poi("POI_019", "Bến Khởi Hành", "home_anchor", null, 0, 1, 4, 3, 0);
            Poi("POI_020", "Đảo Đá Trắng", "npc", null, 0, 8, 4, 3, 0, "gold", 200);
            Poi("POI_021", "Di tích Cổng Lam", "ruin", null, 0, 16, 4, 10, 0, "gold", 1000);
            Poi("POI_022", "Đài Quan Sát Cổ", "scout", null, 0, 24, 4, 18, 0, "diamond", 5);
            Poi("POI_023", "Bãi Góp Sức", "community_resource", "wood", 5, 20, 4, 13, 14000);
            Poi("POI_024", "Đảo Hội Ngộ", "meeting", null, 0, 30, 4, 22, 0);
            Route("RTE_001", "POI_019", "POI_001", 2, true);
            Route("RTE_002", "POI_019", "POI_002", 4.472, true);
            Route("RTE_003", "POI_019", "POI_003", 4.472, true);
            Route("RTE_004", "POI_019", "POI_004", 6, true);
            Route("RTE_005", "POI_004", "POI_020", 1, true);
            Route("RTE_006", "POI_020", "POI_005", 2.236, true);
            Route("RTE_007", "POI_020", "POI_006", 2.236, true);
            Route("RTE_008", "POI_005", "POI_007", 3, false);
            Route("RTE_009", "POI_006", "POI_008", 3, false);
            Route("RTE_010", "POI_007", "POI_009", 3.162, false);
            Route("RTE_011", "POI_008", "POI_010", 3.162, false);
            Route("RTE_012", "POI_009", "POI_021", 1.414, true);
            Route("RTE_013", "POI_010", "POI_021", 3.162, true);
            Route("RTE_014", "POI_021", "POI_011", 2.828, true);
            Route("RTE_015", "POI_021", "POI_012", 2.828, true);
            Route("RTE_016", "POI_011", "POI_013", 3, false);
            Route("RTE_017", "POI_012", "POI_014", 3, false);
            Route("RTE_018", "POI_013", "POI_023", 2.236, false);
            Route("RTE_019", "POI_014", "POI_023", 2.236, false);
            Route("RTE_020", "POI_023", "POI_022", 4, true);
            Route("RTE_021", "POI_022", "POI_015", 1.414, true);
            Route("RTE_022", "POI_022", "POI_016", 3.162, true);
            Route("RTE_023", "POI_015", "POI_017", 3.162, false);
            Route("RTE_024", "POI_016", "POI_018", 3.162, false);
            Route("RTE_025", "POI_017", "POI_024", 2.828, true);
            Route("RTE_026", "POI_018", "POI_024", 2.828, true);
        }
    }
}
