using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    // One UI mesh per airborne formation, clipped by the same viewport as the islands.
    public sealed class WorldFlightMarker : MaskableGraphic
    {
        float _lift;
        public void SetWing(float lift)
        {
            if (Mathf.Abs(lift - _lift) < .04f) return;
            _lift = lift;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            void Part(float ax, float ay, float bx, float by, float cx, float cy, Color tint)
            {
                int n = v.currentVertCount;
                v.AddVert(new Vector3(ax, ay), tint, Vector2.zero);
                v.AddVert(new Vector3(bx, by), tint, Vector2.zero);
                v.AddVert(new Vector3(cx, cy), tint, Vector2.zero);
                v.AddTriangle(n, n + 1, n + 2);
            }

            Color sun = color;
            Color shade = Color.Lerp(sun, new Color(.84f, .34f, .15f), .65f);
            for (int side = -1; side <= 1; side += 2)
            {
                float tip = side * (11 + 4 * _lift);
                Part(4, 0, 2, tip * .72f, -8, tip, sun);
                Part(4, 0, -8, tip, -4, tip * .48f, shade);
                Part(4, 0, -4, tip * .48f, -7, tip * .32f, sun);
                Part(6, 0, 0, side * 2, -15, side * .5f, shade);
                Part(8, 0, 6, side * 2, 3, side * 4, sun);
            }
            Part(-5, -2, -5, 2, 14, 0, sun);
            Part(5, 3, 13, 0, 5, -3, Color.white);
        }
    }
}
