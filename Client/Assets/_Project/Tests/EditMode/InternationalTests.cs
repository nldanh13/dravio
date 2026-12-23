using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Procedural;
using Dravio.Core.Text;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>INTERNATIONAL-MARKETS-V1: hồ sơ locale, định dạng tách khỏi bộ chữ, RTL và trợ năng không phụ thuộc màu.</summary>
    public class InternationalTests
    {
        [Test]
        public void Catalog_has_the_eighteen_l10n_locales_and_only_vi_en_are_released()
        {
            Assert.AreEqual(18, Locales.All.Count);
            Assert.AreEqual(18, Locales.All.Select(l => l.Tag).Distinct().Count());
            CollectionAssert.AreEquivalent(new[] { "vi-VN", "en-US" }, Locales.All.Where(l => l.IsReleased).Select(l => l.Tag));
            Assert.AreEqual(new[] { "ar" }, Locales.All.Where(l => l.IsRtl).Select(l => l.Tag).ToArray());
            Assert.AreEqual(Lang.Vi, Locales.ViVN.UiLang);
            Assert.AreEqual(Lang.En, Locales.Find("ja-JP").UiLang, "locale chưa có gói dùng bộ chữ tiếng Anh");
        }

        [TestCase("vi", "vi-VN")]
        [TestCase("vi_VN", "vi-VN")]
        [TestCase("EN-gb", "en-US")]
        [TestCase("pt-BR", "pt-BR")]
        [TestCase("pt-PT", null)]
        [TestCase("es-MX", "es-419")]
        [TestCase("es-419", "es-419")]
        [TestCase("es-ES", "es-ES")]
        [TestCase("zh-CN", "zh-Hans")]
        [TestCase("zh-SG", "zh-Hans")]
        [TestCase("zh-TW", "zh-Hant")]
        [TestCase("zh-HK", "zh-Hant")]
        [TestCase("zh-Hant-CN", "zh-Hant")]
        [TestCase("zh", null)]
        [TestCase("ja-JP", "ja-JP")]
        [TestCase("ko", "ko-KR")]
        [TestCase("ar-SA", "ar")]
        [TestCase("ar-AE", "ar")]
        [TestCase("in-ID", "id-ID")]
        [TestCase("tl", "fil-PH")]
        [TestCase("xx-YY", null)]
        [TestCase("", null)]
        public void Os_tags_canonicalize_per_l10n_section_5(string os, string expected)
        {
            Assert.AreEqual(expected, Locales.Canonicalize(os));
        }

        [Test]
        public void Startup_resolves_only_released_locales_else_english()
        {
            Assert.AreEqual("vi-VN", Locales.Resolve("vi-VN").Tag);
            Assert.AreEqual("en-US", Locales.Resolve("en-AU").Tag);
            Assert.AreEqual("en-US", Locales.Resolve("ja-JP").Tag, "ứng viên chưa phát hành không được chọn");
            Assert.AreEqual("en-US", Locales.Resolve("ar-SA").Tag);
            Assert.AreEqual("en-US", Locales.Resolve(null).Tag);
        }

        [Test]
        public void Lang_overloads_keep_existing_vi_en_output()
        {
            foreach (var v in new long[] { 0, 9_850, 12_499, 999_999, 1_240_000, -15_300 })
            foreach (var style in new[] { NumberStyle.Hud, NumberStyle.Full, NumberStyle.Quantity })
            {
                Assert.AreEqual(Fmt.Number(v, style, Lang.Vi), Fmt.Number(v, style, Locales.ViVN));
                Assert.AreEqual(Fmt.Number(v, style, Lang.En), Fmt.Number(v, style, Locales.EnUS));
            }
        }

        [Test]
        public void Number_format_follows_locale_profile_not_ui_language()
        {
            Assert.AreEqual("1.234.567", Fmt.Number(1_234_567, NumberStyle.Full, Locales.Find("de-DE")));
            Assert.AreEqual("1\u202F234\u202F567", Fmt.Number(1_234_567, NumberStyle.Full, Locales.Find("fr-FR")));
            Assert.AreEqual("12,34,567", Fmt.Number(1_234_567, NumberStyle.Full, Locales.Find("hi-IN")));
            Assert.AreEqual("1,234,567", Fmt.Number(1_234_567, NumberStyle.Full, Locales.Find("ja-JP")));
            Assert.AreEqual("١٬٢٣٤٬٥٦٧", Fmt.Number(1_234_567, NumberStyle.Full, Locales.Find("ar")));
            Assert.AreEqual("١٢٫٤K", Fmt.Number(12_450, NumberStyle.Hud, Locales.Find("ar")), "K/M giữ quy ước chung");
            Assert.AreEqual("×12,4K", Fmt.Number(12_450, NumberStyle.Quantity, Locales.Find("pt-BR")));
        }

        [Test]
        public void Number_format_preserves_int64_extremes_and_existing_units()
        {
            Assert.AreEqual("-9,223,372,036,854.7M", Fmt.Number(long.MinValue, NumberStyle.Hud, Lang.En));
            Assert.AreEqual("×-9.223.372.036.854,7M", Fmt.Number(long.MinValue, NumberStyle.Quantity, Lang.Vi));
            Assert.AreEqual("9,223,372,036,854.7M", Fmt.Number(long.MaxValue, NumberStyle.Hud, Lang.En));
            Assert.AreEqual("9,223,372,036,854,775,807", Fmt.Number(long.MaxValue, NumberStyle.Full, Lang.En));
            Assert.AreEqual("-9,999", Fmt.Number(-9_999, NumberStyle.Hud, Lang.En));
            Assert.AreEqual("-10K", Fmt.Number(-10_000, NumberStyle.Hud, Lang.En));
        }

        [Test]
        public void Store_price_is_the_platform_string_isolated_never_recomputed()
        {
            Assert.AreEqual("\u2068US$4.99\u2069", Fmt.StorePrice(" US$4.99 "));
            Assert.AreEqual("\u2068٤٫٩٩ ر.س.\u2069", Fmt.StorePrice("٤٫٩٩ ر.س."));
            Assert.IsNull(Fmt.StorePrice(""), "thiếu giá nền tảng thì không đoán giá");
            Assert.IsNull(Fmt.StorePrice(null));
        }

        [Test]
        public void Bidi_isolates_player_text_and_maps_logical_edges()
        {
            Assert.AreEqual("\u2068محمد\u2069", Bidi.Isolate("محمد"));
            Assert.AreEqual("\u2068Rồng\u2069", Bidi.Isolate(Bidi.Isolate("Rồng")), "không bọc hai lần");
            Assert.AreEqual("\u2066UID-42\u2069", Bidi.IsolateLtr("UID-42"));
            Assert.IsTrue(Bidi.ContainsRtl("Hello مرحبا"));
            Assert.IsFalse(Bidi.ContainsRtl("Xin chào 日本"));
            Assert.AreEqual(PhysicalEdge.Left, Bidi.Resolve(LogicalEdge.Start, TextDirection.Ltr));
            Assert.AreEqual(PhysicalEdge.Right, Bidi.Resolve(LogicalEdge.Start, TextDirection.Rtl));
            Assert.AreEqual(PhysicalEdge.Left, Bidi.Resolve(LogicalEdge.End, TextDirection.Rtl));
            Assert.IsTrue(Bidi.Mirrors(MirrorRole.Navigation, TextDirection.Rtl));
            Assert.IsTrue(Bidi.Mirrors(MirrorRole.ReadingOrder, TextDirection.Rtl));
            Assert.IsFalse(Bidi.Mirrors(MirrorRole.WorldSpace, TextDirection.Rtl), "bản đồ và cảnh 3D không lật");
            Assert.IsFalse(Bidi.Mirrors(MirrorRole.GameplayDirection, TextDirection.Rtl));
            Assert.IsFalse(Bidi.Mirrors(MirrorRole.Numeric, TextDirection.Rtl));
            Assert.IsFalse(Bidi.Mirrors(MirrorRole.Navigation, TextDirection.Ltr));
        }

        [Test]
        public void Every_localized_element_has_a_distinct_in_bounds_glyph()
        {
            var elements = Loc.Keys.Where(k => k.StartsWith("element.", StringComparison.Ordinal) && k.Count(c => c == '.') == 1)
                .Select(k => k.Substring("element.".Length)).ToList();
            Assert.That(elements, Has.Count.GreaterThanOrEqualTo(6));
            CollectionAssert.AreEquivalent(elements, ElementGlyphs.Ids);
            var signatures = new HashSet<string>();
            foreach (var id in ElementGlyphs.Ids)
            {
                var paths = ElementGlyphs.Paths(id);
                Assert.IsNotNull(paths, id);
                Assert.IsNotEmpty(paths, id);
                foreach (var p in paths)
                {
                    Assert.That(p.Length, Is.GreaterThanOrEqualTo(4).And.Matches<int>(n => n % 2 == 0), id);
                    Assert.IsTrue(p.All(v => !float.IsNaN(v) && v >= 0 && v <= ElementGlyphs.Grid), id + " ngoài lưới 24");
                }
                Assert.IsTrue(signatures.Add(Signature(paths)), id + " trùng hình với nguyên tố khác");
            }
            Assert.IsNull(ElementGlyphs.Paths("plasma"));
        }

        [Test]
        public void Territory_borders_differ_by_stroke_not_only_colour()
        {
            var own = TerritoryStroke.For(TerritoryRelation.Own);
            var ally = TerritoryStroke.For(TerritoryRelation.Ally);
            var neutral = TerritoryStroke.For(TerritoryRelation.Neutral);
            var enemy = TerritoryStroke.For(TerritoryRelation.Enemy);
            Assert.IsTrue(own.Solid && ally.Solid, "ta và đồng minh nét liền");
            Assert.IsFalse(enemy.Solid, "đối địch nét đứt");
            Assert.IsFalse(neutral.Solid);
            Assert.Greater(enemy.DashDp, neutral.DashDp, "nét đứt địch dài hơn chấm trung lập");
            Assert.Greater(own.WidthDp, ally.WidthDp);
        }

        static string Signature(float[][] paths)
            => string.Join("|", paths.Select(p => string.Join(",", p.Select(v => Math.Round(v, 1)))));
    }
}
