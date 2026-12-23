using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Dravio.ArtReview;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class ArtReviewTests
    {
        static AlphaArtItem Item(string id) => AlphaArtSpec.Items.First(i => i.Id == id);

        static ArtFacts Farm()
        {
            var f = new ArtFacts { Path = "BLD_004.fbx", HasLodGroup = true, SizeX = 2.5f, SizeY = 2f, SizeZ = 2.3f, Materials = 1 };
            f.LodTris.AddRange(new[] { 3000, 1200, 300 });
            f.Textures.Add(new ArtTexture { Name = "farm.png", Width = 1024, Height = 1024, AndroidFormat = "ASTC_6x6" });
            return f;
        }

        static ArtFacts Dragon()
        {
            var f = new ArtFacts { Path = "DRG_001.fbx", HasLodGroup = true, SizeX = .7f, SizeY = .86f, SizeZ = 1.8f, CenterZ = -.2f, Materials = 1, Bones = 25, SkinnedMeshes = 1 };
            f.LodTris.AddRange(new[] { 4500, 1800, 450 });
            f.Sockets.AddRange(AlphaArtSpec.Sockets);
            foreach (string clip in AlphaArtSpec.RequiredClips.Concat(AlphaArtSpec.LaterClips))
                f.Clips.Add(new ArtClip { Name = "QWL@" + clip, Seconds = 1, Loop = true });
            return f;
        }

        static string[] Failed(string id, ArtFacts f) => ArtGate.Review(Item(id), f).Rows.Where(r => r.Result == GateResult.Fail).Select(r => r.Check).ToArray();

        [Test]
        public void Model_at_the_limits_passes_and_table_says_so()
        {
            var farm = ArtGate.Review(Item("BLD_004"), Farm());
            Assert.IsTrue(farm.Passed, farm.Table());
            StringAssert.StartsWith("PASS · BLD_004", farm.Table());
            var dragon = ArtGate.Review(Item("DRG_001"), Dragon());
            Assert.IsTrue(dragon.Passed, dragon.Table());
            Assert.AreEqual(0, dragon.Count(GateResult.Warn), dragon.Table());
        }

        [Test]
        public void Each_broken_rule_fails_on_its_own_row()
        {
            void Broken(string check, System.Action<ArtFacts> change)
            {
                var f = Farm();
                change(f);
                CollectionAssert.AreEqual(new[] { check }, Failed("BLD_004", f));
            }
            Broken("Không gian màu", f => f.LinearProject = false);
            Broken("Tam giác LOD0/1/2", f => f.LodTris[0] = 3001);
            Broken("Tam giác LOD0/1/2", f => f.LodTris.RemoveAt(2));
            Broken("Tam giác LOD0/1/2", f => f.HasLodGroup = false);
            Broken("Pivot", f => f.MinY = -.02f);
            Broken("Pivot", f => f.CenterZ = .2f);
            Broken("Kích thước", f => f.SizeX = 3f);
            Broken("Tỷ lệ và hướng gốc", f => f.RootTilt = 90);
            Broken("Cỡ texture", f => f.Textures[0].Width = 2048);
            Broken("Nén Android", f => f.Textures[0].AndroidFormat = "ETC2_RGBA8");
            Broken("Nén Android", f => f.Textures[0].AndroidFormat = null);
            Broken("Read/Write của mesh", f => f.MeshReadable = true);
            Broken("Vật liệu", f => f.MissingMaterials = 1);
            Broken("renderer.material", f => f.LeakyScripts.Add("Blink"));
            Broken("Trùng giữa các nhóm", f => f.Duplicates.Add("Assets/shared.png"));
        }

        [Test]
        public void Dragon_needs_the_exact_clips_and_sockets()
        {
            var f = Dragon();
            f.Clips.RemoveAll(c => c.Name == "QWL@eat");
            // "defeat" vẫn còn, nhưng không được tính là "eat".
            CollectionAssert.AreEqual(new[] { "Clip bắt buộc" }, Failed("DRG_001", f));
            f = Dragon();
            f.Sockets.Remove("sk_mouth");
            f.Bones = 26;
            CollectionAssert.AreEquivalent(new[] { "Xương LOD0", "Socket" }, Failed("DRG_001", f));
            f = Dragon();
            f.Clips.RemoveAll(c => c.Name == "QWL@tired");
            Assert.IsTrue(ArtGate.Review(Item("DRG_001"), f).Passed, "clip làm sau chỉ cảnh báo");
        }

        [Test]
        public void Finds_material_copies_and_files_shared_between_groups()
        {
            Assert.IsTrue(ArtGate.CopiesMaterial("GetComponent<Renderer>().material.color = c;"));
            Assert.IsFalse(ArtGate.CopiesMaterial("r.sharedMaterial = m; // r.material\nvar s = \"r.material\";"));
            KeyValuePair<string, IEnumerable<string>> G(string name, params string[] files) => new KeyValuePair<string, IEnumerable<string>>(name, files);
            CollectionAssert.AreEqual(new[] { "x" }, ArtGate.SharedAcrossGroups(new[] { G("a", "x", "y"), G("a", "y"), G("b", "x", "z") }));
        }

        [Test]
        public void Matches_file_and_clip_names()
        {
            Assert.AreEqual("BLD_004", AlphaArtSpec.FromPath("Assets/Art/model.building.BLD_004.fbx").Id);
            Assert.IsNull(AlphaArtSpec.FromPath("Assets/BLD_004/tree.fbx"));
            Assert.IsTrue(AlphaArtSpec.IsClip("Armature|Eat", "eat"));
            Assert.IsFalse(AlphaArtSpec.IsClip("defeat", "eat"));
        }

        [Test]
        public void Spec_matches_gamedata()
        {
            string art = GameData("art_assets.json"), buildings = GameData("buildings.json"), profiles = GameData("dragon_profiles.json"), clips = GameData("animation_specs.json");
            foreach (var item in AlphaArtSpec.Items)
            {
                bool building = item.Kind == ArtKind.Building;
                string row = Row(art, "\"owner_id\": ?\"" + item.Id + "\"");
                Assert.AreEqual(string.Join(",", item.MaxTris), List(row, "lod_triangle_targets"), item.Id);
                Assert.AreEqual(AlphaArtSpec.MaxTexture.ToString(CultureInfo.InvariantCulture), Regex.Match(row, "\"texture_max_px\"\\s*:\\s*(\\d+)").Groups[1].Value);
                string source = Row(building ? buildings : profiles, "\"id\": ?\"" + item.Id + "\"");
                if (building)
                {
                    Assert.AreEqual(item.Footprint + "," + item.Footprint, List(source, "footprint"), item.Id);
                    StringAssert.Contains(item.NameVi, source);
                    Assert.IsTrue(Dravio.Core.Procedural.BuildingShapes.TryPalette(item.Id, out var wall, out var roof));
                    Assert.AreEqual(wall + roof, item.Base + item.Accent, item.Id);
                }
                else
                {
                    Assert.AreEqual(item.SizeM, float.Parse(Regex.Match(source, "\"adult_length_m\"\\s*:\\s*([\\d.]+)").Groups[1].Value, CultureInfo.InvariantCulture), 1e-4f);
                    StringAssert.Contains(item.Base, source);
                    StringAssert.Contains(item.Accent, source);
                }
            }
            string rig = Row(clips, "\"code\": ?\"QWL\"");
            Assert.AreEqual(AlphaArtSpec.MaxBones.ToString(CultureInfo.InvariantCulture), List(rig, "bones_by_lod").Split(',')[0]);
            Assert.AreEqual(string.Join(",", AlphaArtSpec.Sockets), List(rig, "sockets"));
            CollectionAssert.AreEquivalent(AlphaArtSpec.RequiredClips.Concat(AlphaArtSpec.LaterClips), List(clips, "dragon_full").Split(','));
        }

        static string GameData(string name)
        {
            for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
            {
                string file = Path.Combine(d.FullName, "GameData", "GCD-1.0", name);
                if (File.Exists(file)) return File.ReadAllText(file);
            }
            Assert.Ignore("không thấy GameData");
            return null;
        }

        // Đoạn từ dòng khớp tới hết 4000 ký tự: đủ chứa một bản ghi.
        static string Row(string json, string pattern)
        {
            var m = Regex.Match(json, pattern);
            Assert.IsTrue(m.Success, pattern);
            return json.Substring(m.Index, System.Math.Min(4000, json.Length - m.Index));
        }

        static string List(string json, string key) =>
            Regex.Replace(Regex.Match(json, "\"" + key + "\"\\s*:\\s*\\[([^\\]]*)\\]").Groups[1].Value, "[\\s\"]", "");
    }
}
