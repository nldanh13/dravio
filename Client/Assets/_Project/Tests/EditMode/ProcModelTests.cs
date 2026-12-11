using System;
using System.IO;
using System.Linq;
using Dravio.Core.Procedural;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class ProcModelTests
    {
        static int Tris(ProcMesh m) => m.Parts.Values.Sum(l => l.Count) / 3;

        static void AssertSane(ProcMesh m, string what, int maxTris)
        {
            Assert.IsTrue(m.Parts.Values.All(l => l.Count % 3 == 0), what + ": mỗi khóa phải là bội 3 đỉnh");
            int t = Tris(m);
            Assert.Greater(t, 10, what + ": mô hình rỗng");
            Assert.LessOrEqual(t, maxTris, what + ": vượt ngân sách tam giác low-poly");
            Assert.IsTrue(m.Parts.Values.SelectMany(l => l).All(p => !float.IsNaN(p.X + p.Y + p.Z)), what + ": đỉnh NaN");
        }

        [Test]
        public void Box_faces_point_outward()
        {
            var m = new ProcMesh();
            m.Box("k", new V3(1, 2, 3), new V3(2, 1, 4), 30);
            var c = new V3(1, 2, 3);
            var l = m.Parts["k"];
            Assert.AreEqual(36, l.Count);
            for (int i = 0; i < l.Count; i += 3)
            {
                var n = V3.Cross(l[i + 1] - l[i], l[i + 2] - l[i]);
                var mid = (l[i] + l[i + 1] + l[i + 2]) * (1f / 3);
                Assert.Greater(V3.Dot(n, mid - c), 0, "mặt " + i / 3 + " quay vào trong");
            }
        }

        [Test]
        public void Buildings_sit_in_footprint_and_grow_with_level()
        {
            foreach (var type in BuildingShapes.Types)
            foreach (var fp in new[] { 2, 3 })
            {
                var m1 = BuildingShapes.Build(type, fp, 1);
                AssertSane(m1, type, 1500);
                var (min, max) = m1.Bounds();
                float lim = fp / 2f + 0.35f;
                Assert.IsTrue(min.X >= -lim && max.X <= lim && min.Z >= -lim && max.Z <= lim, type + " tràn ô nền: " + min + " " + max);
                Assert.GreaterOrEqual(min.Y, -0.2f, type + " chìm dưới đất (đá được vùi một phần)");
                var m9 = BuildingShapes.Build(type, fp, 9);
                Assert.GreaterOrEqual(Tris(m9), Tris(m1), type + ": cấp cao phải có thêm chi tiết");
            }
            Assert.NotNull(BuildingShapes.Build("BLD_999", 2, 1), "loại lạ → nhà mặc định");
        }

        [Test]
        public void Starter_building_details_stay_inside_grid_and_low_poly_budget()
        {
            foreach (var entry in new[] { (id: "BLD_001", size: 5), (id: "BLD_003", size: 3), (id: "BLD_004", size: 3) })
            foreach (int level in new[] { 1, 3, 6, 12 })
            {
                var mesh = BuildingShapes.Build(entry.id, entry.size, level);
                AssertSane(mesh, entry.id, 1500);
                var bounds = mesh.Bounds();
                float limit = entry.size / 2f + 0.35f;
                Assert.That(bounds.min.X, Is.GreaterThanOrEqualTo(-limit));
                Assert.That(bounds.max.X, Is.LessThanOrEqualTo(limit));
                Assert.That(bounds.min.Z, Is.GreaterThanOrEqualTo(-limit));
                Assert.That(bounds.max.Z, Is.LessThanOrEqualTo(limit));
                Assert.That(bounds.min.Y, Is.GreaterThanOrEqualTo(-0.2f));
                if (entry.id == "BLD_003")
                    Assert.IsTrue(mesh.Parts.ContainsKey("straw") && mesh.Parts.ContainsKey("crystal"));
                else
                    Assert.IsTrue(mesh.Parts.ContainsKey("trim") && mesh.Parts.ContainsKey("window"));
            }
        }

        [Test]
        public void Entry_paving_stays_inside_building_and_leaves_gate_clear()
        {
            foreach (var entry in new[] { (id: "BLD_001", size: 5), (id: "BLD_004", size: 3) })
            foreach (int level in new[] { 1, 4, 8, 12 })
            {
                var mesh = BuildingShapes.Build(entry.id, entry.size, level);
                AssertSane(mesh, entry.id, 1500);
                Assert.IsTrue(mesh.Parts.TryGetValue("paving", out var paving));
                Assert.IsNotEmpty(paving);
                float hs = (entry.size - 0.5f) / 2f;
                foreach (var p in paving)
                {
                    Assert.That(p.X, Is.InRange(-hs, hs));
                    Assert.That(p.Z, Is.InRange(-hs, hs));
                    Assert.That(p.Y, Is.InRange(0.014f, 0.076f));
                }
                if (entry.id == "BLD_004")
                {
                    float gate = -hs * 0.45f;
                    Assert.IsTrue(paving.All(p => Math.Abs(p.X - gate) <= hs * 0.145f + 0.001f));
                    // A front fence rail must not span the gate. The actual
                    // building footprint remains unchanged, only the mesh.
                    var fence = mesh.Parts["wood"].Where(p =>
                        Math.Abs(p.Z - hs) <= 0.04f && p.Y >= 0.25f).ToArray();
                    Assert.IsNotEmpty(fence);
                    Assert.IsTrue(fence.All(p => Math.Abs(p.X - gate) >= hs * 0.20f - 0.041f));
                }
            }
        }

        [Test]
        public void Hall_heraldry_and_roof_accents_remain_in_budget()
        {
            foreach (int level in new[] { 1, 3, 6, 12 })
            {
                var m = BuildingShapes.Build("BLD_001", 5, level);
                AssertSane(m, "hall " + level, 1500);
                Assert.IsTrue(m.Parts.TryGetValue("gold", out var gold));
                float wallH = 1.6f + Math.Min(level, 12) * 0.05f;
                float front = 2.25f * 1.1f / 2f + 0.24f;
                Assert.IsTrue(gold.Any(p => p.Z > front && p.Y > wallH + 0.3f),
                    "front gable crest");
                Assert.IsTrue(gold.Any(p => p.Z < 0 && p.Y > wallH + 1.7f),
                    "back ridge finial");
                Assert.IsTrue(gold.Any(p => p.Z > 0 && p.Y > wallH + 1.7f),
                    "front ridge finial");
                Assert.IsTrue(gold.All(p => Math.Abs(p.X) <= 2.5f && Math.Abs(p.Z) <= 2.5f));
            }
        }

        [Test]
        public void Every_family_has_distinct_readable_silhouette()
        {
            foreach (var fam in DragonShapes.Families)
            foreach (var age in new[] { 0, 1, 2 })
            {
                var d = DragonShapes.Build(fam, age);
                AssertSane(d.Body, fam, 1600);
                Assert.Greater(Tris(d.Tail), 4, fam + ": thiếu đuôi");
                Assert.AreEqual(fam == "FAM_002" || fam == "FAM_005", d.WingL != null, fam + ": cánh theo rig AN01");
                var (min, max) = d.Body.Bounds();
                Assert.GreaterOrEqual(min.Y, -0.05f, fam + " chìm dưới đất");
                Assert.Less(max.Y, 2f, fam + " quá cao");
                Assert.Greater(d.HeadTop.Y, d.Middle.Y, fam + ": đầu phải cao hơn tâm thân");
            }
            // Đầu rồng con to hơn (AN01 §4).
            var baby = DragonShapes.Build("FAM_001", 0).Body.Bounds();
            var adult = DragonShapes.Build("FAM_001", 2).Body.Bounds();
            Assert.Greater(baby.max.Y, adult.max.Y);
            // Các họ khác dáng: kích thước hộp bao không trùng nhau.
            var boxes = DragonShapes.Families.Select(f => { var b = DragonShapes.Build(f, 2).Body.Bounds(); return $"{b.max.X - b.min.X:0.0}x{b.max.Y:0.0}x{b.max.Z - b.min.Z:0.0}"; }).ToList();
            Assert.AreEqual(boxes.Count, boxes.Distinct().Count(), string.Join(" ", boxes));
        }

        [Test]
        public void Dragon_details_preserve_rig_and_triangle_budget()
        {
            foreach (var family in DragonShapes.Families)
            foreach (int age in new[] { 0, 1, 2 })
            {
                var d = DragonShapes.Build(family, age);
                AssertSane(d.Body, family + " body", 1600);
                Assert.IsTrue(d.Body.Parts.ContainsKey("eye"));
                Assert.IsTrue(d.Body.Parts.ContainsKey("horn"), "shared eye catchlight");
                var pieces = new[] { d.Body, d.Tail, d.WingL, d.WingR }.Where(m => m != null);
                int total = pieces.Sum(Tris);
                Assert.LessOrEqual(total, 1800, family + " combined mesh");
                Assert.IsTrue(pieces.SelectMany(m => m.Keys).All(k =>
                    new[] { "main", "belly", "accent", "dark", "horn", "membrane", "eye" }.Contains(k)));
                if (d.WingL != null)
                {
                    Assert.AreEqual(-d.WingLPivot.X, d.WingRPivot.X, 0.001f);
                    Assert.AreEqual(d.WingLPivot.Y, d.WingRPivot.Y, 0.001f);
                    Assert.AreEqual(Tris(d.WingL), Tris(d.WingR));
                    Assert.IsTrue(d.WingL.Parts.ContainsKey(family == "FAM_002" ? "membrane" : "accent"));
                }
                else Assert.IsNull(d.WingR);
                Assert.Less(d.TailPivot.Z, 0f);
            }
        }

        [Test]
        public void Characters_are_chibi()
        {
            foreach (var m in new[] { CharacterShapes.Leader(), CharacterShapes.Builder() })
            {
                AssertSane(m, "người", 800);
                var (min, max) = m.Bounds();
                Assert.That(max.Y, Is.InRange(0.8f, 1.0f));
                Assert.GreaterOrEqual(min.Y, -0.01f);
            }
        }

        [Test]
        public void Nature_stays_off_the_buildable_area()
        {
            var a = NatureShapes.Scatter(64, 32, 7);
            var b = NatureShapes.Scatter(64, 32, 7);
            Assert.GreaterOrEqual(a.Count, 250, "đảo đủ cây");
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].X, b[i].X, "cùng hạt giống → cùng chỗ");
            foreach (var it in a)
            {
                Assert.IsTrue(it.X > 1 && it.X < 63 && it.Z > 1 && it.Z < 63, "trong đảo");
                bool inOpen = it.X > 15 && it.X < 49 && it.Z > 15 && it.Z < 49;
                Assert.IsFalse(inOpen, "không đè vùng đã mở (chừa 1 ô): " + it.X + "," + it.Z);
            }
            for (int i = 0; i < a.Count; i++)
            for (int j = i + 1; j < a.Count; j++)
            {
                float dx = a[i].X - a[j].X, dz = a[i].Z - a[j].Z;
                Assert.GreaterOrEqual(dx * dx + dz * dz, 1.5f * 1.5f - 1e-3f);
            }
            Assert.IsTrue(a.Any(x => x.Kind == NatureKind.Pine) && a.Any(x => x.Kind == NatureKind.Rock) && a.Any(x => x.Kind == NatureKind.Flowers));
            var m = NatureShapes.Build(a);
            Assert.Less(Tris(m) * 3, 65000, "một lưới, chỉ số 16 bit: " + Tris(m));
            Assert.GreaterOrEqual(m.Bounds().min.Y, -0.2f, "đá chỉ vùi một phần");
        }

        /// <summary>DRAVIO_WRITE_PROC_OBJ=thư mục → xuất OBJ mọi mô hình để xem trước ngoài Unity.</summary>
        [Test]
        public void Export_obj_when_asked()
        {
            var dir = Environment.GetEnvironmentVariable("DRAVIO_WRITE_PROC_OBJ");
            if (string.IsNullOrEmpty(dir)) Assert.Pass("bỏ qua");
            Directory.CreateDirectory(dir);
            foreach (var t in BuildingShapes.Types)
            foreach (var lv in new[] { 1, 6 })
                File.WriteAllText(Path.Combine(dir, $"{t}_L{lv}.obj"), BuildingShapes.Build(t, t == "BLD_001" ? 3 : 2, lv).ToObj());
            foreach (var f in DragonShapes.Families)
            foreach (var age in new[] { 0, 2 })
            {
                var d = DragonShapes.Build(f, age);
                var all = new ProcMesh();
                Merge(all, d.Body, V3.Zero); Merge(all, d.Tail, d.TailPivot);
                if (d.WingL != null) { Merge(all, d.WingL, d.WingLPivot); Merge(all, d.WingR, d.WingRPivot); }
                File.WriteAllText(Path.Combine(dir, $"{f}_A{age}.obj"), all.ToObj());
            }
            File.WriteAllText(Path.Combine(dir, "HUM_leader.obj"), CharacterShapes.Leader().ToObj());
            File.WriteAllText(Path.Combine(dir, "NATURE.obj"), NatureShapes.Build(NatureShapes.Scatter(64, 32, 20261211)).ToObj());
            File.WriteAllText(Path.Combine(dir, "HUM_builder.obj"), CharacterShapes.Builder().ToObj());
        }

        static void Merge(ProcMesh into, ProcMesh m, V3 off)
        {
            foreach (var k in m.Keys)
            {
                var l = m.Parts[k];
                for (int i = 0; i < l.Count; i += 3) into.Tri(k, l[i] + off, l[i + 1] + off, l[i + 2] + off);
            }
        }
    }
}
