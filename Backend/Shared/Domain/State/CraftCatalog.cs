// Sinh từ GameData/GCD-1.0/recipes.json (công thức P1). Không sửa tay.
// Gói bản địa hóa chưa có tên công thức: màn hiện tên vật phẩm/trang bị đầu ra.
using System;
using System.Collections.Generic;

namespace WingsToLight.Domain.State
{
    public sealed class RecipeDef
    {
        public string Id;
        /// <summary>Công trình trạm (BLD_001 Nhà chính, BLD_003 Tổ rồng).</summary>
        public string Station;
        public (string id, int qty)[] Inputs;
        public long Gold;
        /// <summary>Đầu ra: vật phẩm hoặc trang bị (một trong hai).</summary>
        public string OutItem, OutGear;
        public int OutQty;
        public int BatchMax;
        public int RequiredHq;
        public bool RandomSubstats;
        /// <summary>P2: cần bản vẽ chế tạo nâng cao (CRAFT_ADVANCED).</summary>
        public bool NeedsBlueprint;
    }

    /// <summary>Công thức chế tạo P1: tức thời, xem trước bắt buộc, gộp tối đa batch_max lần (S28 §1).</summary>
    public sealed class CraftCatalog
    {
        public readonly List<RecipeDef> All = new List<RecipeDef>();
        readonly Dictionary<string, RecipeDef> _byId = new Dictionary<string, RecipeDef>(StringComparer.Ordinal);

        public static readonly CraftCatalog P1 = Create();

        public RecipeDef Get(string id) => id != null && _byId.TryGetValue(id, out var d) ? d : null;

        void Add(string id, string station, (string, int)[] inputs, long gold, string outItem, string outGear, int outQty, int batchMax, int hq, bool random)
        {
            var d = new RecipeDef { Id = id, Station = station, Inputs = inputs, Gold = gold, OutItem = outItem, OutGear = outGear, OutQty = outQty, BatchMax = batchMax, RequiredHq = hq, RandomSubstats = random };
            All.Add(d);
            _byId[id] = d;
        }

        static CraftCatalog Create()
        {
            var c = new CraftCatalog();
            c.Add("REC_001", "BLD_003", new (string, int)[] { ("ITM_006", 10) }, 0, "ITM_007", null, 1, 10, 1, false);
            c.Add("REC_002", "BLD_001", new (string, int)[] { ("ITM_010", 2), ("ITM_011", 1) }, 100, null, "GEA_001", 1, 10, 1, false);
            c.Add("REC_003", "BLD_001", new (string, int)[] { ("ITM_011", 2), ("ITM_012", 1) }, 100, null, "GEA_002", 1, 10, 1, false);
            c.Add("REC_004", "BLD_001", new (string, int)[] { ("ITM_012", 2), ("ITM_013", 1) }, 100, null, "GEA_003", 1, 10, 1, false);
            c.Add("REC_005", "BLD_001", new (string, int)[] { ("ITM_013", 2), ("ITM_010", 1) }, 100, null, "GEA_004", 1, 10, 1, false);
            c.Add("REC_006", "BLD_001", new (string, int)[] { ("ITM_010", 2), ("ITM_012", 1) }, 100, null, "GEA_005", 1, 10, 1, false);
            c.Add("REC_007", "BLD_001", new (string, int)[] { ("ITM_011", 2), ("ITM_013", 1) }, 100, null, "GEA_006", 1, 10, 1, false);
            c.Add("REC_008", "BLD_001", new (string, int)[] { ("ITM_012", 2), ("ITM_010", 1) }, 100, null, "GEA_007", 1, 10, 1, false);
            c.Add("REC_009", "BLD_001", new (string, int)[] { ("ITM_013", 2), ("ITM_011", 1) }, 100, null, "GEA_008", 1, 10, 1, false);
            c.Add("REC_010", "BLD_001", new (string, int)[] { ("ITM_010", 2), ("ITM_013", 1) }, 100, null, "GEA_009", 1, 10, 1, false);
            c.Add("REC_011", "BLD_001", new (string, int)[] { ("ITM_011", 2), ("ITM_010", 1) }, 100, null, "GEA_010", 1, 10, 1, false);
            return c;
        }
    }
}
