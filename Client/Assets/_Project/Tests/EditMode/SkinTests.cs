using System.Linq;
using System;
using System.IO;
using System.Text.RegularExpressions;
using Dravio.Core.Skin;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Lớp skin: danh mục slot, skin.txt, luật duyệt art, tài liệu sinh tự động không lệch.</summary>
    public class SkinTests
    {
        /// <summary>Thư mục Client (chứa Assets/_Project), tìm ngược từ thư mục chạy test; null nếu không thấy.</summary>
        static string ClientDir()
        {
            var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (d != null)
            {
                if (Directory.Exists(Path.Combine(d.FullName, "Assets", "_Project")) && Directory.Exists(Path.Combine(d.FullName, "tools")))
                    return d.FullName;
                if (Directory.Exists(Path.Combine(d.FullName, "Client", "Assets", "_Project"))) return Path.Combine(d.FullName, "Client");
                d = d.Parent;
            }
            return null;
        }

        /// <summary>Màn không gõ mã màu: mọi màu đi qua Tokens; mọi khoá Tokens.Pal("…") có trong bảng màu skin.</summary>
        [Test]
        public void Screens_use_palette_keys_not_raw_hex()
        {
            var client = ClientDir();
            if (client == null) Assert.Ignore("không thấy thư mục Client");
            var ui = Path.Combine(client, "Assets", "_Project", "UI");
            var bad = new System.Collections.Generic.List<string>();
            foreach (var f in Directory.GetFiles(ui, "*.cs", SearchOption.AllDirectories))
            {
                if (f.Replace('\\', '/').Contains("/Theme/")) continue;
                var src = File.ReadAllText(f);
                if (src.Contains("Tokens.Hex(")) bad.Add(Path.GetFileName(f) + ": Tokens.Hex");
                if (src.Contains("WorldKit.Hex(")) bad.Add(Path.GetFileName(f) + ": WorldKit.Hex");
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(src, "WorldKit\\.Pal\\(\"([a-z._]+)\"(?!\\s*\\+)"))
                    if (!SkinCatalog.IsPaletteKey("color.world." + m.Groups[1].Value)) bad.Add(Path.GetFileName(f) + ": world." + m.Groups[1].Value);
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(src, "Tokens\\.Pal\\(\"([a-z._]+)\"(?!\\s*\\+)"))
                    if (!SkinCatalog.IsPaletteKey("color." + m.Groups[1].Value)) bad.Add(Path.GetFileName(f) + ": " + m.Groups[1].Value);
            }
            foreach (var k in SkinCatalog.QuestKinds) Assert.IsTrue(SkinCatalog.IsPaletteKey("color.quest." + k));
            CollectionAssert.IsEmpty(bad);
        }

        [Test]
        public void Catalog_covers_every_resource_element_rarity_species_and_screen()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var s in SkinCatalog.All) Assert.IsTrue(seen.Add(s.Id), "trùng slot " + s.Id);
            foreach (var r in SkinCatalog.Resources) Assert.IsNotNull(SkinCatalog.Get("icon.res." + r));
            foreach (var e in SkinCatalog.Elements) Assert.IsNotNull(SkinCatalog.Get("icon.element." + e));
            foreach (var r in SkinCatalog.Rarities) Assert.IsNotNull(SkinCatalog.Get("frame.rarity." + r));
            foreach (var sp in SpeciesCatalog.P1.All)
                Assert.AreEqual(SlotKind.Portrait, SkinCatalog.Get(SkinCatalog.SpeciesPortraitPrefix + sp.Id).Kind);
            Assert.IsNull(SkinCatalog.Get("icon.res.unknown"));
            Assert.IsNull(SkinCatalog.Get(SkinCatalog.SpeciesPortraitPrefix));

            // Mọi màn L3 đăng ký trong UiRoot phải có slot nền riêng.
            var client = ClientDir();
            if (client == null) Assert.Ignore("không thấy thư mục Client");
            var src = File.ReadAllText(Path.Combine(client, "Assets", "_Project", "UI", "Navigation", "UiRoot.cs"));
            int start = src.IndexOf("Screens = new", StringComparison.Ordinal), end = src.IndexOf("};", start, StringComparison.Ordinal);
            foreach (Match m in Regex.Matches(src.Substring(start, end - start), "\\{ \"([a-z_]+)\", typeof"))
            {
                string id = m.Groups[1].Value;
                if (id == "gear_view") continue; // cùng màn với gear
                CollectionAssert.Contains(SkinCatalog.Screens, id, "màn " + id + " thiếu slot bg.screen");
            }
        }

        [Test]
        public void Manifest_parses_palette_tint_and_approvals()
        {
            string sha = new string('a', 64);
            var m = SkinManifest.Parse(
                "# chú thích\nname = Thử\ncolor.brand = #FF9F43\ntint.button.primary = #FFFFFFCC\ncolor.nope = #000000\ncolor.info = red\n" +
                "approve icon.res.gold = sha256:" + sha + " 64x64 by:duyanh on:2026-12-09\n" +
                "approve icon.res.food = sha256:" + sha + " 32x32 on:2026-12-09\n" +
                "approve icon.res.zzz = sha256:" + sha + " 32x32 by:x on:2026-12-09\n");
            Assert.AreEqual("Thử", m.Name);
            Assert.AreEqual("#FF9F43", m.Palette["color.brand"]);
            Assert.AreEqual("#FFFFFFCC", m.Palette["tint.button.primary"]);
            Assert.IsFalse(m.Palette.ContainsKey("color.nope"));
            Assert.IsFalse(m.Palette.ContainsKey("color.info"));
            Assert.AreEqual(1, m.Approvals.Count, "thiếu người duyệt hoặc slot lạ thì không tính");
            Assert.AreEqual("duyanh", m.Approvals["icon.res.gold"].Reviewer);
            Assert.AreEqual(4, m.Errors.Count, string.Join(" | ", m.Errors));
        }

        [Test]
        public void Manifest_parses_fonts_and_bounded_text_sizes()
        {
            var m = SkinManifest.Parse("font.heading = Baloo2-Bold\nsize.caption = 14\nsize.title = 90\nsize.button = to\nfont.body =\nfont.nope = X\n");
            Assert.AreEqual("Baloo2-Bold", m.Fonts["font.heading"]);
            Assert.AreEqual(14, m.Sizes["size.caption"]);
            Assert.AreEqual(1, m.Fonts.Count);
            Assert.AreEqual(1, m.Sizes.Count);
            Assert.AreEqual(4, m.Errors.Count, string.Join(" | ", m.Errors));
        }

        [Test]
        public void Only_approved_art_of_matching_size_is_used()
        {
            string sha = new string('b', 64);
            var m = SkinManifest.Parse(
                "approve icon.res.gold = sha256:" + sha + " 64x64 by:duyanh on:2026-12-09\n" +
                "approve icon.res.wood = sha256:" + sha + " 40x40 by:duyanh on:2026-12-09\n" +
                "approve frame.panel = sha256:" + sha + " 128x128 by:duyanh on:2026-12-09\n");
            Assert.IsNull(m.Review("icon.res.gold", 64, 64), "icon 2× đã duyệt");
            Assert.AreEqual("changed_since_approval", m.Review("icon.res.gold", 96, 96));
            Assert.AreEqual("not_approved", m.Review("icon.res.food", 32, 32));
            Assert.AreEqual("wrong_size", m.Review("icon.res.wood", 40, 40), "icon phải đúng 1×/2×/3×");
            Assert.IsNull(m.Review("frame.panel", 128, 128), "khung 9-slice co giãn được");
            Assert.AreEqual("unknown_slot", m.Review("icon.res.zzz", 32, 32));
        }

        [Test]
        public void Model_slots_cover_buildings_families_and_people()
        {
            foreach (var b in SkinCatalog.Buildings)
                if (b != "other") Assert.AreEqual(SlotKind.Model, SkinCatalog.Get("model.building." + b).Kind, b);
            foreach (var f in SkinCatalog.DragonFamilies)
            {
                var s = SkinCatalog.Get("model.dragon." + f);
                Assert.AreEqual(4500, s.MaxTris, "ART_BIBLE §6: LOD0 4.500 tam giác");
                Assert.Greater(s.SizeM, 1f);
            }
            Assert.AreEqual(1.4f * 1.65f, SkinCatalog.Get("model.dragon.FAM_003").SizeM, 1e-4f, "Thạch long to nhất (ART_BIBLE §9)");
            foreach (var h in new[] { "model.hum.leader.m", "model.hum.leader.f", "model.hum.builder" })
                Assert.AreEqual(0.9f, SkinCatalog.Get(h).SizeM, 1e-4f);
            Assert.AreEqual(26, SkinCatalog.All.Count(x => x.Kind == SlotKind.Model), "17 công trình, 6 họ rồng, 3 người");
        }

        [Test]
        public void Only_approved_models_within_budget_are_used()
        {
            var sha = new string('a', 64);
            var m = SkinManifest.Parse(
                "approve model.dragon.FAM_001 = sha256:" + sha + " tris:4210 by:duy on:2026-12-11\n" +
                "approve model.hum.builder = sha256:" + sha + " 64x64 by:duy on:2026-12-11\n");
            Assert.AreEqual(1, m.Errors.Count, "model thiếu tris: bị bỏ");
            StringAssert.Contains("tris", m.Errors[0]);
            Assert.IsNull(m.ReviewModel("model.dragon.FAM_001", 4210));
            Assert.AreEqual("changed_since_approval", m.ReviewModel("model.dragon.FAM_001", 4300));
            Assert.AreEqual("over_budget", m.ReviewModel("model.dragon.FAM_001", 4600));
            Assert.AreEqual("not_approved", m.ReviewModel("model.dragon.FAM_002", 3000));
            Assert.AreEqual("empty_model", m.ReviewModel("model.dragon.FAM_001", 0));
            Assert.AreEqual("unknown_slot", m.ReviewModel("icon.res.gold", 10));
            Assert.AreEqual("model_slot", m.Review("model.dragon.FAM_001", 64, 64), "ảnh PNG không thay được slot model");
        }

        [Test]
        public void Sample_skins_parse_without_errors()
        {
            var client = ClientDir();
            if (client == null) Assert.Ignore("không thấy thư mục Client");
            var dir = Path.Combine(client, "Assets", "_Project", "Resources", "Skins");
            foreach (var id in File.ReadAllLines(Path.Combine(dir, "index.txt")))
            {
                if (id.Trim().Length == 0 || id.StartsWith("#")) continue;
                var m = SkinManifest.Parse(File.ReadAllText(Path.Combine(dir, id.Trim(), "skin.txt")));
                Assert.IsEmpty(m.Errors, id + ": " + string.Join(" | ", m.Errors));
                Assert.IsNotNull(m.Name);
            }
        }

        [Test]
        public void Generated_docs_match_catalog()
        {
            var client = ClientDir();
            if (client == null) Assert.Ignore("không thấy thư mục Client");
            string doc = Path.Combine(client, "SKINS.md"), json = Path.Combine(client, "tools", "skin-slots.json");
            if (Environment.GetEnvironmentVariable("DRAVIO_WRITE_SKIN_DOC") == "1")
            {
                File.WriteAllText(doc, SkinCatalog.Markdown());
                File.WriteAllText(json, SkinCatalog.Json());
            }
            Assert.AreEqual(SkinCatalog.Markdown(), File.ReadAllText(doc).Replace("\r\n", "\n"), "SKINS.md lệch: chạy DRAVIO_WRITE_SKIN_DOC=1 dotnet test");
            Assert.AreEqual(SkinCatalog.Json(), File.ReadAllText(json).Replace("\r\n", "\n"), "skin-slots.json lệch");
        }
    }
}
