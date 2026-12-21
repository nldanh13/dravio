using System.Collections.Generic;
using Dravio.Core.Procedural;
using UnityEngine;

namespace Dravio.UI.World
{
    // The island camera never orbits. Bake camera-facing symbols at the actual
    // tree roots once per layout, without per-tree objects or billboard scripts.
    internal sealed class TreeIconMesh
    {
        readonly List<Vector3> _points;
        readonly List<Color32> _colors;
        readonly List<int> _indices;
        readonly Color32 _edge, _trunk, _pine, _leaf, _sun;
        Vector3 _root, _right, _up;

        TreeIconMesh(int count)
        {
            _points = new List<Vector3>(count * 24);
            _colors = new List<Color32>(count * 24);
            _indices = new List<int>(count * 48);
            Color leaf = MeshKit.Nature("leaf"), pine = MeshKit.Nature("leaf2");
            _edge = Color.Lerp(pine, new Color32(14, 50, 46, 255), .8f);
            _trunk = Color.Lerp(MeshKit.Nature("trunk"), _edge, .35f);
            _pine = Color.Lerp(pine, _edge, .25f);
            _leaf = leaf;
            _sun = Color.Lerp(leaf, MeshKit.Nature("flower2"), .43f);
        }

        public static Mesh Build(IReadOnlyList<NatureItem> plants)
        {
            var trees = new List<NatureItem>(plants.Count);
            foreach (var item in plants)
                if (item.Kind == NatureKind.Pine || item.Kind == NatureKind.RoundTree) trees.Add(item);

            // The icon shader reads depth but doesn't write it. Draw the trees
            // farthest along the camera's forward axis first, including at ties.
            var view = Quaternion.Euler(IslandCamera.Pitch, IslandCamera.Yaw, 0);
            Vector3 forward = view * Vector3.forward;
            trees.Sort((a, b) =>
            {
                int depth = (b.X * forward.x + b.Z * forward.z).CompareTo(a.X * forward.x + a.Z * forward.z);
                return depth != 0 ? depth : a.X.CompareTo(b.X);
            });
            var batch = new TreeIconMesh(trees.Count);
            Vector3 right = view * Vector3.right, up = view * Vector3.up;
            foreach (var tree in trees)
            {
                batch._root = new Vector3(tree.X, .045f, tree.Z);
                batch._right = right * tree.Scale;
                batch._up = up * tree.Scale;
                batch.Tree(tree.Kind);
            }
            var mesh = new Mesh { name = "Island tree icons (owned)" };
            mesh.SetVertices(batch._points);
            mesh.SetColors(batch._colors);
            mesh.SetTriangles(batch._indices, 0);
            return mesh;
        }

        void Tree(NatureKind kind)
        {
            Point(-.13f, 0, _trunk); Point(-.13f, .52f, _trunk);
            Point(.13f, .52f, _trunk); Point(.13f, 0, _trunk);
            Face(4);
            if (kind == NatureKind.Pine)
            {
                Tier(.69f, .30f, 1.48f, _edge);
                Tier(.53f, .86f, 1.88f, _edge);
                Tier(.49f, .41f, 1.25f, _pine);
                Tier(.34f, .94f, 1.64f, _leaf);
            }
            else
            {
                Crown(.70f, .65f, _edge);
                Crown(.57f, .52f, _leaf);
                Point(-.53f, .97f, _sun); Point(-.53f, 1.20f, _sun);
                Point(-.21f, 1.50f, _sun); Point(.09f, 1.50f, _sun);
                Face(4);
            }
        }

        void Tier(float width, float bottom, float top, Color32 color)
        {
            Point(-width, bottom, color); Point(0, top, color); Point(width, bottom, color);
            Face(3);
        }

        void Crown(float w, float h, Color32 color)
        {
            const float y = 1.02f;
            Point(-.42f * w, y - h, color); Point(-w, y - .42f * h, color);
            Point(-w, y + .42f * h, color); Point(-.42f * w, y + h, color);
            Point(.42f * w, y + h, color); Point(w, y + .42f * h, color);
            Point(w, y - .42f * h, color); Point(.42f * w, y - h, color);
            Face(8);
        }

        void Point(float x, float y, Color32 color)
        {
            _points.Add(_root + _right * x + _up * y);
            _colors.Add(color);
        }

        void Face(int count)
        {
            int start = _points.Count - count;
            for (int i = start + 2; i < _points.Count; i++)
            {
                _indices.Add(start); _indices.Add(i - 1); _indices.Add(i);
            }
        }
    }
}
