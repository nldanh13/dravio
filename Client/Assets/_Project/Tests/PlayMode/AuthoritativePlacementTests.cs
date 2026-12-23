#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Dravio.UI.Kit;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        [UnityTest]
        public IEnumerator Canvas_layout_preview_rotates_flags_collisions_and_exits_without_sending()
        {
            yield return StartReady();
            var before = _ctx.GameState.Snapshot;
            yield return Tap("island.main.build");
            yield return Tap("auth.build.preview:BLD_005");
            var world = _host.GetComponentInChildren<IslandWorld>(true);
            Assert.IsNotNull(Find("auth.layout.title"));
            Assert.IsNull(Find("auth.build.review"));
            Assert.IsNull(Find("auth.build.cost"));
            Assert.IsNotNull(world.transform.Find("LocalPlanningGrid"));
            var pointer = world.Camera.PointerOverride;
            Assert.IsNotNull(pointer);
            var spot = world.Camera.Cam.WorldToScreenPoint(new Vector3(41.5f, 0, 29.5f));
            world.Camera.SendMessage("Begin", (Vector2)spot);
            world.Camera.SendMessage("End");
            Assert.AreEqual("8", Node("auth.build.x").GetComponent<InputField>().text);
            Assert.AreEqual("-4", Node("auth.build.y").GetComponent<InputField>().text);
            var center = world.GhostTop.Value;
            yield return Tap("auth.build.rotate:90");
            Assert.AreEqual(center, world.GhostTop.Value);
            StringAssert.Contains("90°", Node("auth.build.rotate:90").GetComponent<UiButton>().Label.text);
            yield return Type("auth.build.x", "14");
            StringAssert.Contains("32", Node("auth.build.reason").GetComponent<Text>().text);
            yield return Type("auth.build.x", "-6");
            yield return Type("auth.build.y", "0");
            StringAssert.Contains("Main Hall", Node("auth.build.reason").GetComponent<Text>().text);
            yield return Tap("auth.build.find");
            StringAssert.Contains("Open space", Node("auth.build.reason").GetComponent<Text>().text);
            Assert.IsNull(Find("auth.confirmation"));
            Assert.IsEmpty(_transport.Commands);

            yield return Tap("auth.layout.exit");
            Assert.IsNull(world.GhostTop);
            Assert.IsNull(world.Camera.PointerOverride);
            Assert.IsTrue(world.transform.Find("LocalPlanningGrid") == null);
            pointer(spot);
            Assert.IsNull(world.GhostTop, "A retired pointer cannot revive the layout preview");
            var after = _ctx.GameState.Snapshot;
            Assert.AreEqual(before.Revision, after.Revision);
            Assert.AreEqual(Amount(before, "gold"), Amount(after, "gold"));
            Assert.AreEqual(Amount(before, "wood"), Amount(after, "wood"));
            CollectionAssert.AreEqual(before.Buildings.Select(b => (b.Id, b.X, b.Y, b.Rotation)),
                after.Buildings.Select(b => (b.Id, b.X, b.Y, b.Rotation)));
            Assert.IsEmpty(_transport.Commands);

            yield return Tap("island.main.build");
            yield return Tap("auth.build.definition:BLD_005");
            Assert.IsNull(Find("auth.layout.title"));
            Assert.That(Node("auth.build.rotate:0").GetComponent<UiButton>().Label.text, Does.Contain("✓"));
            Assert.IsTrue(Node("auth.build.review").GetComponent<UiButton>().Interactable);
            Assert.IsNull(Find("auth.confirmation"));
            Assert.IsEmpty(_transport.Commands);
        }

        [UnityTest]
        public IEnumerator Canvas_layout_preview_checks_geometry_even_without_build_budget()
        {
            _transport.Current.Wallet.Single(w => w.Id == "gold").Amount = 0;
            _transport.Current.Wallet.Single(w => w.Id == "gold").Reserved = 0;
            yield return StartReady();
            yield return Tap("island.main.build");
            yield return Tap("auth.build.definition:BLD_005");
            Assert.IsNotNull(Find("auth.layout.title"));
            StringAssert.Contains("Open space", Node("auth.build.reason").GetComponent<Text>().text);
            Assert.IsNull(Find("auth.build.review"));
            _view.HandleBack();
            yield return Settle();
            Assert.IsNull(Find("auth.layout.title"));
            Assert.IsNull(_host.GetComponentInChildren<IslandWorld>(true).GhostTop);
            Assert.IsEmpty(_transport.Commands);
        }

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
