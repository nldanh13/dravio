#if UNITY_EDITOR
using System.Collections;
using Dravio.UI.Kit;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        [UnityTest]
        public IEnumerator Canvas_build_precision_cycles_nearby_slots_and_moves_one_cell_without_spending()
        {
            yield return StartReady();
            yield return Tap("island.main.build");
            yield return Tap("auth.build.definition:BLD_005");
            var world = _host.GetComponentInChildren<IslandWorld>(true);
            var x = Node("auth.build.x").GetComponent<InputField>();
            var y = Node("auth.build.y").GetComponent<InputField>();
            var review = Node("auth.build.review").GetComponent<UiButton>();

            yield return Type("auth.build.x", "-6");
            yield return Type("auth.build.y", "0");
            Assert.IsFalse(review.Interactable, "HQ already occupies the target");
            yield return Tap("auth.build.find");
            Assert.AreEqual("-6", x.text);
            Assert.AreEqual("-3", y.text);
            Assert.IsTrue(review.Interactable);
            var center = world.GhostTop.Value;
            yield return Tap("auth.build.rotate:90");
            Assert.AreEqual(center, world.GhostTop.Value);
            yield return Tap("auth.build.find");
            Assert.AreEqual("-9", x.text);
            Assert.AreEqual("0", y.text);
            yield return Tap("auth.build.restore");
            Assert.AreEqual("-6", x.text);
            Assert.AreEqual("0", y.text);
            Assert.IsFalse(review.Interactable);

            yield return Type("auth.build.x", "-16");
            yield return Type("auth.build.y", "13");
            Assert.IsFalse(Node("auth.build.x.minus").GetComponent<UiButton>().Interactable);
            Assert.IsFalse(Node("auth.build.y.plus").GetComponent<UiButton>().Interactable);
            yield return Tap("auth.build.x.plus");
            yield return Tap("auth.build.y.minus");
            Assert.AreEqual("-15", x.text);
            Assert.AreEqual("12", y.text);
            Assert.AreEqual(18.5f, world.GhostTop.Value.x);
            Assert.AreEqual(45.5f, world.GhostTop.Value.z);
            Assert.IsNull(Find("auth.build.restore"));
            Assert.IsTrue(review.Interactable);
            yield return Tap("auth.build.review");
            Assert.IsNotNull(Find("auth.confirmation"));
            Assert.IsNull(world.GhostTop);
            Assert.IsNull(Find("auth.build.marker"));
            Assert.IsEmpty(_transport.Commands);
        }
    }
}
#endif
