#if UNITY_EDITOR
using System.Collections;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        [UnityTest]
        public IEnumerator Canvas_meadow_butterflies_follow_motion_and_scenery_visibility()
        {
            const string key = "Dravio.Local.Landscape.v1";
            bool hadPref = PlayerPrefs.HasKey(key);
            int prior = PlayerPrefs.GetInt(key, 1);
            try
            {
                yield return StartReady();
                var world = _host.GetComponentInChildren<IslandWorld>();
                yield return Tap("island.side.settings");
                if (prior == 0) yield return Tap("auth.settings.landscape");
                var garden = world.transform.Find("LocalGarden");
                var flight = garden.Find("MeadowButterflies").GetComponent<MeshRenderer>();
                Assert.IsFalse(flight.enabled, "The fixture starts with reduced motion");
                var grass = garden.GetComponent<MeshFilter>().sharedMesh;
                DisplaySettings.ReducedMotion = false;
                yield return Settle();
                Assert.IsTrue(flight.enabled);
                Assert.AreSame(garden.GetComponent<MeshRenderer>().sharedMaterial, flight.sharedMaterial);
                var wings = flight.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(wings.vertexCount, Is.InRange(12, 36));
                var before = wings.vertices;
                yield return Settle();
                CollectionAssert.AreNotEqual(before, wings.vertices);
                Assert.AreSame(grass, garden.GetComponent<MeshFilter>().sharedMesh);
                Assert.IsNull(garden.GetComponentInChildren<Collider>(true));
                yield return Tap("auth.settings.landscape");
                Assert.IsFalse(flight.gameObject.activeInHierarchy);
                DisplaySettings.ReducedMotion = true;
                yield return Tap("auth.settings.landscape");
                yield return Settle();
                Assert.IsFalse(flight.enabled);
                Assert.IsTrue(garden.gameObject.activeInHierarchy);
                Assert.IsEmpty(_transport.Commands);
            }
            finally
            {
                if (hadPref) PlayerPrefs.SetInt(key, prior);
                else PlayerPrefs.DeleteKey(key);
            }
        }
    }
}
#endif
