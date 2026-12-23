#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using Dravio.Core.Procedural;
using UnityEngine;

namespace Dravio.UI.World
{
    // A low crate on the saddle leaves the head, wings and tail visible.
    // All ages share one empty mesh and four bundles. No collision geometry.
    sealed class CourierBasket
    {
        readonly Transform _saddle;
        Transform _load;

        public CourierBasket(Transform model, float middle, bool castShadow)
        {
            _saddle = MeshKit.Spawn("CourierBasket", model, "courier:saddle", Saddle, Tint, castShadow).transform;
            _saddle.localPosition = new Vector3(0, middle + .26f, -.13f);
        }

        public bool Fill(string resource, bool castShadow)
        {
            if (_saddle == null || _load != null ||
                (resource != "food" && resource != "wood" && resource != "stone" && resource != "gold")) return false;
            _load = MeshKit.Spawn("Cargo_" + resource, _saddle, "courier:" + resource,
                () => Cargo(resource), Tint, castShadow).transform;
            return true;
        }

        public void Pose(float load, float unload, float stride)
        {
            // A small arc from the producer into the basket. On arrival,
            // lift the bundle once before removing the entire harness.
            float rise = Mathf.SmoothStep(0, 1, unload);
            _load.localPosition = new Vector3(0, 1.45f * load * (1 - load) + .44f * rise, .82f * (1 - load));
            _load.localScale = Vector3.one * (Mathf.SmoothStep(0, 1, load * 2) * (1 - rise));
            _saddle.localRotation = Quaternion.Euler(0, 0, 4f * Mathf.Sin(stride) * load * (1 - rise));
            _saddle.localScale = Vector3.one * (1 - rise);
        }

        public void Remove()
        {
            if (_saddle == null) return;
            _saddle.gameObject.SetActive(false);
            Object.Destroy(_saddle.gameObject);
        }

        static Color Tint(string key) => MeshKit.Building(key, Color.white, Color.white);

        static ProcMesh Saddle()
        {
            var m = new ProcMesh();
            m.Box("door", new V3(0, .06f, 0), new V3(.82f, .12f, .57f));
            foreach (int side in new[] { -1, 1 })
            {
                m.Box("wood", new V3(0, .18f, side * .28f), new V3(.82f, .22f, .06f));
                m.Box("wood", new V3(side * .38f, .18f, 0), new V3(.06f, .22f, .5f));
                m.Box("straw", new V3(0, .27f, side * .28f), new V3(.87f, .06f, .08f));
                m.Box("straw", new V3(side * .39f, .27f, 0), new V3(.08f, .06f, .48f));
                m.Box("door", new V3(side * .26f, .14f, 0), new V3(.08f, .25f, .65f));
                m.Segment("door", new V3(side * .34f, .05f, 0), new V3(side * .40f, -.3f, 0), .065f, .05f);
                m.Box("gold", new V3(side * .42f, .15f, 0), new V3(.04f, .10f, .12f));
            }
            return m;
        }

        static ProcMesh Cargo(string resource)
        {
            var m = new ProcMesh();
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * .21f;
                float y = i == 1 ? .48f : .31f;
                if (resource == "wood")
                {
                    float z = (i - 1) * .145f;
                    m.Segment("door", new V3(-.46f, y, z), new V3(.46f, y, z), .12f, .12f, 7);
                    foreach (int side in new[] { -1, 1 })
                        m.Segment("straw", new V3(side * .45f, y, z), new V3(side * .47f, y, z), .09f, .09f, 7);
                }
                else if (resource == "food")
                {
                    var p = new V3(x, y, i == 1 ? .07f : -.08f);
                    m.Ellipsoid("flag", p, new V3(.156f, .17f, .16f), 7, 4);
                    m.Ellipsoid("leaf", p + new V3(.055f, .16f, 0), new V3(.11f, .05f, .07f), 6, 3, 25f);
                }
                else if (resource == "gold")
                {
                    var basePoint = new V3(x, .2f, i == 1 ? .09f : -.07f);
                    m.Cylinder("gold", basePoint, .136f, y - .12f, 9);
                    m.Cylinder("straw", basePoint + V3.Up * (y - .12f), .14f, .04f, 9);
                }
                else
                    m.Ellipsoid(i == 1 ? "stone" : "metal", new V3(x, y, 0),
                        new V3(.21f, .18f, .225f), 5, 3, 31f * i);
            }
            return m;
        }
    }
}
#endif
