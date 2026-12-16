using System.Globalization;
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalBuildPlacementTests
    {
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
