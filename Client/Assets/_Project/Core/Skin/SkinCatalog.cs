using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Dravio.Core.Skin
{
    /// <summary>Loại slot: khung 9-slice co giãn, icon vuông, chân dung, minh họa, nền màn, model 3D (FBX) trên đảo.</summary>
    public enum SlotKind { Frame9, Icon, Portrait, Illustration, Background, Model }

    /// <summary>
    /// Một chỗ trong giao diện có thể thay art. Mã slot cố định; màn không biết ảnh nào đang dùng.
    /// Kích thước tính bằng px ở 1× (dp); ảnh được phép 1×, 2× hoặc 3×. Border là lề 9-slice (px ở 1×).
    /// </summary>
    public sealed class SkinSlot
    {
        public string Id;
        public SlotKind Kind;
        public int Width, Height;
        public int Border;
        public string Purpose;
        /// <summary>Slot model: số tam giác tối đa của LOD0 (game từ chối model vượt mức).</summary>
        public int MaxTris;
        /// <summary>Slot model: cỡ hiển thị trên đảo (m): chiều dài thân rồng, chiều cao người; 0 = vừa chân công trình.</summary>
        public float SizeM;
    }

    /// <summary>
    /// Danh mục slot skin và khóa bảng màu: nguồn duy nhất cho loader Unity, tài liệu cho người làm art (SKINS.md)
    /// và bộ kiểm tra CI (slots.json). Thêm slot mới ở đây rồi chạy test sinh tài liệu.
    /// </summary>
    public static class SkinCatalog
    {
        public const string Placeholder = "placeholder";

        public static readonly string[] Resources = { "gold", "food", "wood", "stone", "crystal", "diamond" };
        public static readonly string[] Elements = { "fire", "wood", "earth", "lightning", "water", "ice", "wind", "light", "dark" };
        public static readonly string[] QuestKinds = { "collect", "build", "dragon", "pve", "other" };
        public static readonly string[] ItemKinds = { "skill", "evolution", "material", "speedup", "other" };
        public static readonly string[] Buildings = { "BLD_001", "BLD_003", "BLD_004", "BLD_005", "BLD_006", "BLD_007", "BLD_008",
            "BLD_002", "BLD_009", "BLD_010", "BLD_011", "BLD_012", "BLD_013", "BLD_014", "BLD_015", "BLD_016", "BLD_017", "other" };
        /// <summary>Cảnh đảo 3D: biển, cát, cỏ, ánh sáng, vòng chọn, ô đặt hợp lệ/không, bụi trứng.</summary>
        public static readonly string[] World = { "sea", "shallow", "sand", "ground", "lawn", "sun", "ambient", "sky", "place_ok", "place_bad", "glow", "leaves", "egg", "select", "pole",
            // Ngày đêm: trăng, ánh sáng nền và trời ban đêm, cửa sổ sáng đèn.
            "moon", "ambient_night", "sky_night", "window_glow", "foam",
            // Tim bay lên khi rồng được cho ăn (Game Feel §3 Feed).
            "heart", "smoke", "harvest_glow", "harvest_spark",
            "core.basalt", "core.gold", "core.frost", "core.alert", "core.protected", "core.jade",
            // Casual lighting and environment detail palette (skin-overridable).
            "ambient_sky", "ambient_equator", "ambient_equator_night", "ambient_ground", "ambient_ground_night", "fog", "fog_night",
            "detail_grass", "detail_grass_light", "detail_flower", "detail_petal", "detail_pebble",
            // Vật liệu mô hình 3D dựng bằng code (nhà, rồng, người).
            "mat.trim", "mat.door", "mat.window", "mat.stone", "mat.wood", "mat.straw", "mat.crop", "mat.leaf", "mat.gold",
            "mat.flag", "mat.metal", "mat.crystal", "mat.trunk", "mat.leaf2", "mat.bush", "mat.rock", "mat.flower", "mat.flower2", "drg.horn", "drg.eye",
            "hum.skin", "hum.hair", "hum.leader", "hum.leader_cape", "hum.builder", "hum.builder_pants", "hum.hat", "hum.tool", "hum.dark" };
        public static readonly string[] Rarities = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Primordial" };
        public static readonly string[] HudIcons = { "todo", "dragons", "pve", "build", "quest", "mail", "bag", "settings", "codex", "leader", "world" };
        public static readonly string[] ButtonKinds = { "primary", "secondary", "flat", "icon", "round", "danger" };
        public static readonly string[] Screens =
        {
            "dragon_list", "dragon_profile", "build_catalog", "quest", "mail", "bag", "settings", "pve", "pve_prep", "hatch", "breed",
            "skills", "gear", "genetics_view", "craft", "story", "leader_profile", "account_view", "leader_create", "battle_replay",
            "codex", "progress", "world_map", "dragon_growth", "campaign", "battle_history", "island_core", "account_delete", "legal",
        };
        public static readonly string[] SystemScreens = { "force_update", "maintenance", "session_replaced", "offline_full", "takeover_required" };

        /// <summary>Họ rồng có model riêng trên đảo (một rig mỗi họ, AN01).</summary>
        public static readonly string[] DragonFamilies = { "FAM_001", "FAM_002", "FAM_003", "FAM_004", "FAM_005", "FAM_006" };
        static readonly string[] DragonFamilyNames = { "Lâm long (QWL)", "Dực long (QWG)", "Thạch long (HQD)", "Xà long (SRP)", "Vũ long (FBP)", "Hải long (AQD)" };
        /// <summary>Tỷ lệ hiển thị trên đảo theo họ (ART_BIBLE §9, ứng viên), nhân với 1,40 m của Lâm long trưởng thành.</summary>
        static readonly float[] DragonIslandRatio = { 1f, 1.25f, 1.65f, 1.40f, 1.05f, 1.30f };
        public const float DragonBaseLengthM = 1.4f;

        /// <summary>Mẫu slot theo loài: <c>portrait.species.{species_id}</c> (DRG_001…); kiểm bằng tiền tố.</summary>
        public const string SpeciesPortraitPrefix = "portrait.species.";

        /// <summary>Công trình có ảnh trong màn Xây và bảng công trình (<c>portrait.building.{type_id}</c>).</summary>
        public static readonly string[] BuildingPortraits = { "BLD_001", "BLD_002", "BLD_003", "BLD_004", "BLD_005", "BLD_006", "BLD_007", "BLD_008",
            "BLD_009", "BLD_010", "BLD_011", "BLD_012", "BLD_013", "BLD_014", "BLD_015", "BLD_016", "BLD_017" };
        public const string BuildingPortraitPrefix = "portrait.building.";

        static List<SkinSlot> _all;
        static Dictionary<string, SkinSlot> _byId;

        public static IReadOnlyList<SkinSlot> All
        {
            get
            {
                if (_all == null) Build();
                return _all;
            }
        }

        static void Add(string id, SlotKind kind, int w, int h, int border, string purpose)
        {
            var s = new SkinSlot { Id = id, Kind = kind, Width = w, Height = h, Border = border, Purpose = purpose };
            _all.Add(s);
            _byId[id] = s;
        }

        static void Build()
        {
            _all = new List<SkinSlot>();
            _byId = new Dictionary<string, SkinSlot>(StringComparer.Ordinal);
            Add("frame.panel", SlotKind.Frame9, 64, 64, 20, "Nền panel, hộp thoại, thẻ lớn (#1E2A33 α 0,92 khi chưa có art)");
            Add("frame.raised", SlotKind.Frame9, 48, 48, 12, "Thẻ/dòng nổi trên panel");
            Add("frame.chip", SlotKind.Frame9, 48, 24, 12, "Chip nhỏ (nguyên tố, trạng thái)");
            Add("frame.badge", SlotKind.Frame9, 20, 20, 10, "Huy hiệu số đỏ");
            Add("bar.track", SlotKind.Frame9, 32, 12, 6, "Rãnh thanh tiến độ");
            Add("bar.fill", SlotKind.Frame9, 32, 12, 6, "Phần đầy của thanh (nên trắng, game tô màu theo trạng thái)");
            foreach (var k in ButtonKinds)
                Add("button." + k, k == "round" || k == "icon" ? SlotKind.Icon : SlotKind.Frame9,
                    k == "round" ? 64 : k == "icon" ? 48 : 96, k == "round" ? 64 : k == "primary" ? 64 : 48,
                    k == "round" || k == "icon" ? 0 : 12, "Nền nút " + k);
            foreach (var r in Resources) Add("icon.res." + r, SlotKind.Icon, 32, 32, 0, "Icon tài nguyên " + r);
            foreach (var e in Elements) Add("icon.element." + e, SlotKind.Icon, 24, 24, 0, "Icon nguyên tố " + e);
            foreach (var h in HudIcons) Add("icon.hud." + h, SlotKind.Icon, 32, 32, 0, "Icon nút HUD " + h);
            Add("icon.tut.hand", SlotKind.Icon, 72, 72, 0, "Bàn tay chỉ trong hướng dẫn, đầu ngón ở góc trên trái");
            foreach (var r in Rarities) Add("frame.rarity." + r, SlotKind.Frame9, 48, 48, 12, "Viền thẻ độ hiếm " + r);
            Add("bg.screen", SlotKind.Background, 768, 432, 0, "Nền chung màn L3");
            foreach (var s in Screens) Add("bg.screen." + s, SlotKind.Background, 768, 432, 0, "Nền riêng màn " + s);
            foreach (var s in SystemScreens) Add("illus.sys." + s, SlotKind.Illustration, 120, 120, 0, "Minh họa màn hệ thống " + s);
            Add("bg.boot", SlotKind.Background, 768, 432, 0, "Nền tĩnh màn khởi động (boot)");
            Add("logo.dravio", SlotKind.Illustration, 320, 160, 0, "Logo Dravio cao 160 trên màn khởi động");
            Add("portrait.leader.m", SlotKind.Portrait, 248, 312, 0, "Thủ lĩnh mẫu nam");
            Add("portrait.leader.f", SlotKind.Portrait, 248, 312, 0, "Thủ lĩnh mẫu nữ");
            foreach (var b in BuildingPortraits)
                Add(BuildingPortraitPrefix + b, SlotKind.Portrait, 112, 112, 0, "Ảnh công trình " + b + " ở màn Xây và bảng công trình, nền trong suốt");
            // Model 3D trên đảo (FBX); thiếu thì game dùng mô hình dựng bằng code. Hướng dẫn: Docs/… và SKINS.md.
            foreach (var b in Buildings)
                if (b != "other") AddModel("model.building." + b, b == "BLD_001" ? 5000 : 3000, 0, "Công trình " + b + ", vừa chân công trình");
            for (int i = 0; i < DragonFamilies.Length; i++)
                AddModel("model.dragon." + DragonFamilies[i], 4500, DragonBaseLengthM * DragonIslandRatio[i], "Rồng họ " + DragonFamilyNames[i] + ", tuổi trưởng thành");
            AddModel("model.hum.leader.m", 2500, 0.9f, "Thủ lĩnh nam (rig HUM)");
            AddModel("model.hum.leader.f", 2500, 0.9f, "Thủ lĩnh nữ (rig HUM)");
            AddModel("model.hum.builder", 2000, 0.9f, "Thợ xây (rig HUM)");
        }

        static void AddModel(string id, int maxTris, float sizeM, string purpose)
        {
            Add(id, SlotKind.Model, 0, 0, 0, purpose);
            _byId[id].MaxTris = maxTris;
            _byId[id].SizeM = sizeM;
        }

        /// <summary>Slot cố định hoặc mẫu theo loài (cỡ 256 × 256, chân dung).</summary>
        public static SkinSlot Get(string id)
        {
            if (id == null) return null;
            if (_byId == null) Build();
            if (_byId.TryGetValue(id, out var s)) return s;
            if (id.StartsWith(SpeciesPortraitPrefix, StringComparison.Ordinal) && id.Length > SpeciesPortraitPrefix.Length)
                return new SkinSlot { Id = id, Kind = SlotKind.Portrait, Width = 256, Height = 256, Purpose = "Chân dung loài" };
            return null;
        }

        public static IEnumerable<string> PaletteKeys()
        {
            foreach (var k in new[]
            {
                "bg.panel", "bg.raised", "bg.scrim", "text.primary", "text.secondary", "text.tertiary", "text.on_brand", "text.on_scene", "brand",
                "success.bg", "success.text", "danger.bg", "danger.text", "warning", "info",
                // Màu phụ của hình tạm (chip, ô chọn, khung xương, cảnh trận, sắc đêm…)
                "placeholder", "selected", "reward", "waiting", "skeleton", "unknown", "npc", "night", "down",
                "battle.bg", "battle.enemy", "boot.bg",
                // Cửa sổ game nổi: khung gỗ, viền kem, bảng tiêu đề, chân nút, nền thay ảnh đảo
                "frame.wood", "frame.wood_dark", "frame.plank", "frame.lip", "frame.paper_warm", "button.edge", "backdrop.sea", "hatch.light",
            }) yield return "color." + k;
            foreach (var k in QuestKinds) yield return "color.quest." + k;
            foreach (var k in ItemKinds) yield return "color.item." + k;
            foreach (var k in Resources) yield return "color.res." + k;
            foreach (var k in Buildings) yield return "color.building." + k;
            foreach (var k in World) yield return "color.world." + k;
            foreach (var k in Buildings) yield return "color.world.wall." + k;
            foreach (var e in Elements) yield return "color.element." + e;
            foreach (var r in Rarities) yield return "color.rarity." + r;
        }

        public static bool IsPaletteKey(string key)
        {
            if (key.StartsWith("tint.", StringComparison.Ordinal)) return Get(key.Substring(5)) != null;
            foreach (var k in PaletteKeys()) if (k == key) return true;
            return false;
        }

        /// <summary>Font của skin (tệp trong Resources/Fonts, không kèm đuôi): tiêu đề/nút/số, chữ thường, chữ nhỏ đậm.</summary>
        public static readonly string[] FontKeys = { "font.heading", "font.body", "font.body_bold" };
        /// <summary>Cỡ chữ (sp) skin được đổi; thiếu thì dùng token UX05.</summary>
        public static readonly string[] SizeKeys = { "size.title", "size.caption", "size.button", "size.card_name" };
        public const int MinTextSp = 12, MaxTextSp = 40;

        /// <summary>Tài liệu cho người làm art (Client/SKINS.md). Sinh từ danh mục, test kiểm lệch.</summary>
        public static string Markdown()
        {
            var sb = new StringBuilder();
            sb.Append("# Skin giao diện: slot, bảng màu và kiểm duyệt art\n\n");
            sb.Append("Tệp này sinh từ `Core/Skin/SkinCatalog.cs`, đừng sửa tay. Chạy `DRAVIO_WRITE_SKIN_DOC=1 dotnet test` trong `Client/DotnetTests` để sinh lại.\n\n");
            sb.Append("## Cách hoạt động\n\n");
            sb.Append("- Màn chỉ gọi slot (ví dụ `button.primary`), không biết ảnh cụ thể. Thiếu art thì game vẽ hình tạm bằng code.\n");
            sb.Append("- Một skin là thư mục `Client/Assets/_Project/Resources/Skins/<id>/` gồm `skin.txt` và các PNG đặt tên đúng mã slot (`icon.res.gold.png`).\n");
            sb.Append("- Thêm id skin vào `Resources/Skins/index.txt` để hiện trong nút Skin của thanh Dev.\n");
            sb.Append("- **Kiểm duyệt:** game chỉ dùng ảnh có dòng `approve` (người duyệt, ngày, kích thước khớp); ảnh chưa duyệt hoặc sai cỡ thì dùng hình tạm. `node Client/tools/check-skins.mjs` (chạy trong CI) còn so SHA-256: ảnh sửa sau khi duyệt hoặc chưa duyệt làm CI đỏ, nên art chưa duyệt không vào được main.\n");
            sb.Append("- Quy trình duyệt: người làm art thêm PNG → người duyệt xem ảnh trong game (nút Skin) → chạy `node Client/tools/check-skins.mjs --suggest <tên>` để lấy dòng `approve` → dán vào `skin.txt` trong cùng PR.\n");
            sb.Append("- Ảnh được phép ở 1×, 2× hoặc 3× kích thước slot. Khung 9-slice đặt border trong Sprite Editor đúng `border × hệ số`.\n");
            sb.Append("- Thanh Dev có nút \"Slot\" hiện tên slot trên mọi chỗ thay được, và nút \"Skin\" đổi skin rồi dựng lại giao diện.\n");
            sb.Append("- **Model 3D** (slot `model.*`): tệp `<slot>.fbx` cùng thư mục skin. Dòng duyệt ghi số tam giác LOD0 thay cho kích thước: `approve model.dragon.FAM_001 = sha256:<64 hex> tris:4210 by:<người duyệt> on:2026-12-11`. Game đếm tam giác lúc nạp; chưa duyệt, đổi số tam giác hoặc vượt ngân sách thì dùng mô hình dựng bằng code, và log ghi số tam giác đếm được để điền dòng duyệt. Game tự co giãn đều model theo cỡ ở bảng dưới; clip có tên kết thúc bằng `idle`, `work` (rồng) hoặc `hammer` (thợ xây) được phát trên đảo.\n\n");
            sb.Append("## skin.txt\n\n```\nname = Tên skin\ncolor.brand = #F2C94C\ntint.button.primary = #FFFFFF\napprove icon.res.gold = sha256:<64 hex> 64x64 by:<người duyệt> on:2026-12-09\n```\n\n");
            sb.Append("## Bảng màu\n\n");
            foreach (var k in PaletteKeys()) sb.Append("- `").Append(k).Append("`\n");
            sb.Append("- `tint.<slot>`: màu nhân lên ảnh của slot (mặc định trắng)\n\n");
            sb.Append("## Font và cỡ chữ\n\n");
            sb.Append("Không bắt buộc; skin không khai báo thì giữ font tạm và cỡ chữ mặc định. Font để ở `Client/Assets/_Project/Resources/Fonts/` kèm giấy phép `OFL-<họ font>.txt`, phải đủ dấu tiếng Việt.\n\n");
            foreach (var k in FontKeys) sb.Append("- `").Append(k).Append("`: tên tệp font, không kèm đuôi\n");
            foreach (var k in SizeKeys) sb.Append("- `").Append(k).Append("`: cỡ chữ sp, từ ").Append(MinTextSp).Append(" đến ").Append(MaxTextSp).Append("\n");
            sb.Append("\n## Slot\n\n| Slot | Loại | Cỡ 1× (px) | Border 9-slice | Dùng cho |\n|---|---|---|---|---|\n");
            foreach (var s in All)
                if (s.Kind == SlotKind.Model)
                    sb.Append("| `").Append(s.Id).Append("` | Model | ≤ ").Append(s.MaxTris.ToString(CultureInfo.InvariantCulture)).Append(" tam giác")
                        .Append(s.SizeM > 0 ? ", " + s.SizeM.ToString("0.00", CultureInfo.InvariantCulture) + " m" : ", vừa chân").Append(" | — | ").Append(s.Purpose).Append(" |\n");
                else sb.Append("| `").Append(s.Id).Append("` | ").Append(s.Kind).Append(" | ").Append(s.Width).Append(" × ").Append(s.Height)
                    .Append(" | ").Append(s.Border > 0 ? s.Border.ToString(CultureInfo.InvariantCulture) : "—").Append(" | ").Append(s.Purpose).Append(" |\n");
            sb.Append("| `").Append(SpeciesPortraitPrefix).Append("{species_id}` | Portrait | 256 × 256 | — | Chân dung loài rồng (DRG_001…) |\n");
            return sb.ToString();
        }

        /// <summary>Danh mục máy đọc cho bộ kiểm tra node (Client/tools/skin-slots.json).</summary>
        public static string Json()
        {
            var sb = new StringBuilder("{\n  \"species_prefix\": \"").Append(SpeciesPortraitPrefix).Append("\",\n  \"species_size\": [256, 256],\n  \"palette\": [");
            bool first = true;
            foreach (var k in PaletteKeys())
            {
                sb.Append(first ? "" : ", ").Append('"').Append(k).Append('"');
                first = false;
            }
            sb.Append("],\n  \"fonts\": [\"").Append(string.Join("\", \"", FontKeys)).Append("\"],\n  \"sizes\": [\"").Append(string.Join("\", \"", SizeKeys))
                .Append("\"],\n  \"size_range\": [").Append(MinTextSp).Append(", ").Append(MaxTextSp).Append("],\n  \"slots\": [\n");
            for (int i = 0; i < All.Count; i++)
            {
                var s = All[i];
                sb.Append("    {\"id\": \"").Append(s.Id).Append("\", \"kind\": \"").Append(s.Kind).Append("\", \"size\": [")
                    .Append(s.Width).Append(", ").Append(s.Height).Append("], \"border\": ").Append(s.Border);
                if (s.Kind == SlotKind.Model) sb.Append(", \"max_tris\": ").Append(s.MaxTris);
                sb.Append('}').Append(i + 1 < All.Count ? ",\n" : "\n");
            }
            sb.Append("  ]\n}\n");
            return sb.ToString();
        }
    }
}
