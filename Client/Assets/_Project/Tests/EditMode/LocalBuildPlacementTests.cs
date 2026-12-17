using System.Globalization;
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalBuildPlacementTests
    {
        static SliceSnapshot Read(params SliceSnapshot.BuildingRow[] buildings) => new SliceSnapshot
        {
            ConfigVersion = 1, ServerReady = true, Buildings = buildings, Jobs = new SliceSnapshot.JobRow[0],
            Revision = 17, HqLevel = 10
        };

        static SliceSnapshot.BuildingRow Building(string id, string type, int x, int y, int angle = 0)
            => new SliceSnapshot.BuildingRow { Id = id, DefinitionId = type, X = x, Y = y, Rotation = angle, Level = 1 };

        [TestCase("BLD_001", 5)]
        [TestCase("BLD_002", 2)]
        [TestCase("BLD_005", 3)]
        [TestCase("BLD_011", 2)]
        public void Mesh_centers_roundtrip_all_signed_anchors_in_exp_001(string definition, int expected)
        {
            Assert.IsTrue(LocalBuildPlacement.TryFootprint(definition, out int size));
            Assert.AreEqual(expected, size);
            for (int i = -16; i <= 16 - size; i++)
            {
                int j = -size - i;
                Assert.IsTrue(LocalBuildPlacement.TryAnchor(i + 32 + size * .5, j + 32 + size * .5, size, out int x, out int y));
                Assert.AreEqual(i, x);
                Assert.AreEqual(j, y);
            }
        }

        [Test]
        public void Taps_within_the_scene_can_preview_an_outside_footprint()
        {
            Assert.IsTrue(LocalBuildPlacement.TryAnchor(0, 63.8, 3, out int x, out int y));
            Assert.AreEqual(-32, x);
            Assert.AreEqual(30, y);
            Assert.AreEqual(LocalPlacementState.Outside, LocalBuildPlacement.Check(Read(), "BLD_005", x, y, 0, out _));
            Assert.IsFalse(LocalBuildPlacement.TryAnchor(0, 0, 0, out _, out _));
            Assert.IsFalse(LocalBuildPlacement.TryAnchor(32, double.NaN, 3, out _, out _));
            Assert.IsFalse(LocalBuildPlacement.TryAnchor(64, 2, 3, out _, out _));
        }

        [TestCase(-16, -16, LocalPlacementState.Clear)]
        [TestCase(13, 13, LocalPlacementState.Clear)]
        [TestCase(14, 0, LocalPlacementState.Outside)]
        [TestCase(0, 14, LocalPlacementState.Outside)]
        [TestCase(-17, 0, LocalPlacementState.Outside)]
        [TestCase(0, -17, LocalPlacementState.Outside)]
        [TestCase(int.MaxValue, int.MinValue, LocalPlacementState.Outside)]
        public void Exp_001_caps_the_entire_footprint_even_at_high_hq(int x, int y, LocalPlacementState state)
        {
            Assert.AreEqual(32, LocalBuildPlacement.GridSize);
            Assert.AreEqual(state, LocalBuildPlacement.Check(Read(), "BLD_005", x, y, 90, out var blocker));
            Assert.IsNull(blocker);
        }

        [TestCase(-5, -1, false)]
        [TestCase(-4, -1, true)]
        [TestCase(-1, -4, false)]
        [TestCase(-1, -3, true)]
        [TestCase(-1, 0, true)]
        [TestCase(0, 0, false)]
        [TestCase(-2, 1, false)]
        public void Published_server_only_building_blocks_exactly_its_two_by_two_cells(int x, int y, bool overlap)
        {
            var snapshot = Read(Building("starter", "BLD_002", -2, -1, 270));
            foreach (int angle in new[] { 0, 90, 180, 270 })
            {
                var state = LocalBuildPlacement.Check(snapshot, "BLD_005", x, y, angle, out var id);
                Assert.AreEqual(overlap ? LocalPlacementState.Occupied : LocalPlacementState.Clear, state);
                Assert.AreEqual(overlap ? "starter" : null, id);
            }
        }

        [Test]
        public void Missing_or_unverifiable_geometry_cannot_produce_a_clear_result()
        {
            void Unknown(SliceSnapshot snapshot, string type = "BLD_005", int rotation = 0)
            {
                Assert.AreEqual(LocalPlacementState.Unknown, LocalBuildPlacement.Check(snapshot, type, 0, 0, rotation, out var id));
                Assert.IsNull(id);
                Assert.IsFalse(LocalBuildPlacement.TrySuggest(snapshot, type, rotation, out _, out _));
                Assert.IsEmpty(LocalBuildPlacement.Nearby(snapshot, type, rotation, -8, -9));
            }
            Unknown(null);
            Unknown(Read(), null);
            Unknown(Read(), "BLD_unknown");
            Unknown(Read(), rotation: 45);
            var bad = Read();
            bad.ServerReady = false; Unknown(bad);
            bad.ServerReady = true; bad.ConfigVersion = 2; Unknown(bad);
            bad = Read(); bad.Jobs = null; Unknown(bad);
            bad = Read(); bad.Buildings = null; Unknown(bad);
            Unknown(Read(Building("unknown", "BLD_future", 1, 1)));
            Unknown(Read(Building("bad-angle", "BLD_005", -1, -1, 45)));
            Unknown(Read(Building("bad-extent", "BLD_005", 15, 15)));
            Unknown(Read(Building("same", "BLD_005", -1, -1), Building("same", "BLD_002", 9, 9)));
        }

        [Test]
        public void Only_a_published_target_can_rule_out_an_unseen_reservation()
        {
            var snapshot = Read(Building("farm", "BLD_004", -4, -3));
            var job = new SliceSnapshot.JobRow { Id = "build", Kind = "build", State = "started", TargetId = "new",
                HasEndAt = true, EndAtMilliseconds = 5 };
            snapshot.Jobs = new[] { job };
            snapshot.AsOfMilliseconds = 1000;
            Assert.AreEqual(LocalPlacementState.Unpublished, LocalBuildPlacement.Check(snapshot, "BLD_005", 0, 0, 0, out var id));
            Assert.IsNull(id);
            Assert.IsFalse(LocalBuildPlacement.TrySuggest(snapshot, "BLD_005", 0, out _, out _));
            Assert.IsEmpty(LocalBuildPlacement.Nearby(snapshot, "BLD_005", 0, 1, 1));
            job.TargetId = "farm";
            Assert.AreEqual(LocalPlacementState.Clear, LocalBuildPlacement.Check(snapshot, "BLD_005", 0, 0, 0, out _));
            Assert.AreEqual(LocalPlacementState.Occupied, LocalBuildPlacement.Check(snapshot, "BLD_005", -2, -2, 0, out _));
            job.TargetId = null;
            Assert.AreEqual(LocalPlacementState.Unknown, LocalBuildPlacement.Check(snapshot, "BLD_005", 0, 0, 0, out _));
        }

        [Test]
        public void Suggestions_prefer_a_centered_gap_and_never_modify_the_read()
        {
            var snapshot = Read(Building("nest", "BLD_003", 0, 0), Building("hq", "BLD_001", -6, 0));
            Assert.IsTrue(LocalBuildPlacement.TrySuggest(snapshot, "BLD_005", 90, out int x, out int y));
            Assert.AreEqual(-1, x);
            Assert.AreEqual(-4, y);
            Assert.AreEqual(LocalPlacementState.Clear, LocalBuildPlacement.Check(snapshot, "BLD_005", x, y, 90, out _));
            System.Array.Reverse(snapshot.Buildings);
            Assert.IsTrue(LocalBuildPlacement.TrySuggest(snapshot, "BLD_005", 270, out int x2, out int y2));
            Assert.AreEqual((x, y), (x2, y2));
            Assert.AreEqual(17, snapshot.Revision);
            Assert.AreEqual(2, snapshot.Buildings.Length);
            Assert.IsEmpty(snapshot.Jobs);
        }

        [Test]
        public void Suggestions_can_touch_an_edge_but_never_force_a_fit_on_a_full_map()
        {
            // Synthetic packing fixture isolates geometry from instance limits.
            var tiles = new System.Collections.Generic.List<SliceSnapshot.BuildingRow>();
            for (int j = -16; j < 16; j += 2)
            for (int i = -16; i < 16; i += 2)
                if (i != 14 || j != 14) tiles.Add(Building($"{i},{j}", "BLD_011", i, j));
            Assert.IsTrue(LocalBuildPlacement.TrySuggest(Read(tiles.ToArray()), "BLD_011", 0, out int x, out int y));
            Assert.AreEqual((14, 14), (x, y));
            CollectionAssert.AreEqual(new[] { (14, 14) }, LocalBuildPlacement.Nearby(Read(tiles.ToArray()), "BLD_011", 0, -16, -16));
            Assert.IsEmpty(LocalBuildPlacement.Nearby(Read(tiles.ToArray()), "BLD_011", 0, x, y));
            tiles.Add(Building("final", "BLD_011", x, y));
            Assert.IsFalse(LocalBuildPlacement.TrySuggest(Read(tiles.ToArray()), "BLD_011", 0, out _, out _));
            Assert.IsEmpty(LocalBuildPlacement.Nearby(Read(tiles.ToArray()), "BLD_011", 0, 4, 4));
        }

        [Test]
        public void Nearby_keeps_the_anchor_fixed_across_turns_and_lists_each_adjacent_cell_once()
        {
            var read = Read();
            var expected = new[] { (-7, 7), (-6, 8), (-8, 8), (-7, 9) };
            foreach (int angle in new[] { 0, 90, 180, 270 })
                CollectionAssert.AreEqual(expected, LocalBuildPlacement.Nearby(read, "BLD_005", angle, -7, 8));
            Assert.IsEmpty(LocalBuildPlacement.Nearby(read, "BLD_005", 0, int.MaxValue, int.MinValue));
        }

        [Test]
        public void Nearby_can_recover_from_outside_and_from_a_partly_obstructed_corner()
        {
            var read = Read(Building("builder", "BLD_002", -16, -16), Building("hq", "BLD_001", -9, -7));
            var fromEdge = LocalBuildPlacement.Nearby(read, "BLD_005", 90, 31, 31);
            CollectionAssert.AreEqual(new[] { (13, 13), (13, 12), (12, 13), (12, 12) }, fromEdge);
            var corner = LocalBuildPlacement.Nearby(read, "BLD_005", 90, -16, -16);
            CollectionAssert.AreEqual(new[] { (-14, -16), (-16, -14), (-14, -15), (-15, -14) }, corner);
            foreach (var cell in corner)
                Assert.AreEqual(LocalPlacementState.Clear, LocalBuildPlacement.Check(read, "BLD_005", cell.X, cell.Y, 90, out _));
            System.Array.Reverse(read.Buildings);
            CollectionAssert.AreEqual(corner, LocalBuildPlacement.Nearby(read, "BLD_005", 180, -16, -16));
            Assert.AreEqual(17, read.Revision);
            Assert.AreEqual(-16, read.Buildings[1].X);
            Assert.IsEmpty(read.Jobs);
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(5)]
        public void Signed_nudges_never_leave_the_grid_but_can_step_back_after_an_outside_tap(int width)
        {
            for (int i = -32; i <= 31; i++)
            {
                Assert.AreEqual(i > -16, LocalBuildPlacement.CanNudge(i, -1, width));
                Assert.AreEqual(i < 16 - width, LocalBuildPlacement.CanNudge(i, 1, width));
                Assert.IsFalse(LocalBuildPlacement.CanNudge(i, 0, width));
                Assert.IsFalse(LocalBuildPlacement.CanNudge(i, 2, width));
            }
            Assert.IsFalse(LocalBuildPlacement.CanNudge(int.MinValue, 1, width));
            Assert.IsFalse(LocalBuildPlacement.CanNudge(int.MaxValue, -1, width));
            Assert.IsFalse(LocalBuildPlacement.CanNudge(0, 1, 0));
        }

        [TestCase(0, 63.8, -32, 31)]
        [TestCase(31.51, 32.49, 0, 0)]
        [TestCase(31.49, 32.51, -1, 1)]
        [TestCase(40, 28, 8, -4)]
        public void Tapping_a_scene_point_picks_the_nearest_signed_anchor(double sceneX, double sceneZ, int x, int y)
        {
            Assert.IsTrue(LocalBuildPlacement.TryAnchor(sceneX, sceneZ, out int actualX, out int actualY));
            Assert.AreEqual(x, actualX);
            Assert.AreEqual(y, actualY);
        }

        [TestCase(-0.01)]
        [TestCase(64)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void Outside_the_board_never_selects_a_cell(double value)
        {
            Assert.IsFalse(LocalBuildPlacement.TryAnchor(value, 32, out _, out _));
            Assert.IsFalse(LocalBuildPlacement.TryAnchor(32, value, out _, out _));
        }

        [Test]
        public void Anchor_and_rotation_roundtrip_without_a_footprint_shift_or_spending()
        {
            var snapshot = new SliceSnapshot { Uid = "island", Revision = 17, ServerReady = true, ConfigVersion = 1,
                Epoch = 2, CompletedSteps = new string[11], AsOfMilliseconds = 1920 };
            int center = BuildingCatalog.IslandSize / 2;
            foreach (int angle in new[] { 0, 90, 180, 270 })
            for (int i = -center; i < center; i++)
            {
                Assert.IsTrue(LocalBuildPlacement.TryAnchor(i + center, center - 1 - i, out int x, out int y));
                Assert.AreEqual(LocalBuildInput.None, LocalConstructionPresentation.Draft(snapshot, "BLD_005",
                    x.ToString(CultureInfo.InvariantCulture), y.ToString(CultureInfo.InvariantCulture), angle, out var command));
                Assert.AreEqual(i, command.X);
                Assert.AreEqual(-1 - i, command.Y);
                Assert.AreEqual(angle, command.Rotation);
                Assert.AreEqual(LocalP1Block.None, command.Check(snapshot, true));
                Assert.AreEqual(17, snapshot.Revision);
                snapshot.Revision++;
                Assert.AreEqual(LocalP1Block.StaleCheckpoint, command.Check(snapshot, true));
                snapshot.Revision--;
            }
        }
    }
}
