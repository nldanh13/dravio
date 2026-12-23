using System.Linq;
using Dravio.Core.Procedural;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class PaintedSurfaceTests
    {
        [Test]
        public void Shading_preserves_topology_and_sharp_box_corners()
        {
            var mesh = new ProcMesh();
            mesh.Box("wall", V3.Zero, new V3(2, 2, 2));
            var vertices = mesh.Parts["wall"].ToArray();
            var normals = PaintedNormals.Calculate(vertices);
            Assert.AreEqual(vertices.Length, normals.Length);
            for (int i = 0; i < vertices.Length; i += 3)
            {
                var flat = V3.Cross(vertices[i + 1] - vertices[i], vertices[i + 2] - vertices[i]).Normalized;
                for (int j = 0; j < 3; j++) Assert.That(V3.Dot(normals[i + j], flat), Is.EqualTo(1f).Within(.001));
            }
            Assert.AreEqual(12, mesh.TriangleCount);
        }

        [Test]
        public void Round_ellipsoids_blend_adjacent_faces_without_moving_vertices()
        {
            var mesh = new ProcMesh();
            mesh.Ellipsoid("dragon", V3.Zero, new V3(1, .8f, .9f), 10, 5);
            var vertices = mesh.Parts["dragon"].ToArray();
            var normals = PaintedNormals.Calculate(vertices);
            int softened = 0;
            for (int i = 0; i < vertices.Length; i += 3)
            {
                var flat = V3.Cross(vertices[i + 1] - vertices[i], vertices[i + 2] - vertices[i]).Normalized;
                for (int j = 0; j < 3; j++)
                {
                    Assert.That(normals[i+j].Length, Is.EqualTo(1).Within(.001));
                    if (V3.Dot(normals[i+j], flat) < .999f) softened++;
                }
            }
            Assert.Greater(softened, vertices.Length / 3);
            Assert.AreEqual(80, mesh.TriangleCount);
        }

        [Test]
        public void Sand_lane_and_curved_verge_are_continuous_and_keep_all_recorded_positions_clear()
        {
            const float front = -3, back = 2;
            Assert.AreEqual(0, BattleGroundBlend.Edge(0, 0, front, back));
            Assert.AreEqual(0, BattleGroundBlend.Edge(5, back, front, back));
            Assert.AreEqual(1, BattleGroundBlend.Edge(12, 0, front, back));
            Assert.AreEqual(1, BattleGroundBlend.Edge(0, -9, front, back));
            float mid = BattleGroundBlend.Edge(6.5f, 0, front, back);
            Assert.That(mid, Is.InRange(.1f,.9f));
            Assert.Greater(BattleGroundBlend.Edge(6.5f,3.7f,front,back),mid);
            Assert.That(System.Math.Abs(BattleGroundBlend.Edge(6.501f,0,front,back)-mid), Is.LessThan(.01f));
            for (int x = -18; x < 18; x++)
                Assert.That(BattleGroundBlend.Wash(x, 1), Is.InRange(.029f,.091f));
        }
    }
}
