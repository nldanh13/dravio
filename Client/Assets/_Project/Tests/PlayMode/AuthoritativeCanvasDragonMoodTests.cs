#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        const string DragonCaption = "auth.map.dragon.status:" + Dragon;

        [UnityTest]
        public IEnumerator Canvas_dragon_needs_use_one_nonblocking_caption()
        {
            var row = _transport.Current.ActiveDragons.Single();
            row.HealthMilli = 39000;
            row.SatietyMilli = 22000;
            _transport.Current.Buildings.Single(b => b.Id == Farm).BufferAmount = 0;
            yield return StartReady();
            var world = _host.GetComponentInChildren<IslandWorld>();
            var actor = world.GetComponentsInChildren<WorldDragon>().Single();
            world.Camera.MoveTo(actor.Home, 32f, instant: true);
            yield return Settle();

            var marker = (RectTransform)Node(DragonCaption).transform;
            Assert.AreEqual(Loc.Get("ui.badge.sick"), marker.GetComponentInChildren<Text>().text);
            Assert.IsNotNull(marker.Find("Mood").GetComponent<Image>().sprite);
            Assert.IsFalse(marker.GetComponentsInChildren<Graphic>().Any(g => g.raycastTarget));
            Assert.IsFalse(Hits(Center(marker)).Any(h => Under(h.gameObject.transform, marker)));
            var previous = marker.anchoredPosition;
            yield return Settle();
            Assert.AreEqual(previous, marker.anchoredPosition);

            var next = NewRead();
            next.ActiveDragons.Single().HealthMilli = 100000;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(next)));
            Loc.SetLang(Lang.Vi);
            yield return Settle();
            Assert.AreEqual(Loc.Get("ui.badge.hungry"), Node(DragonCaption).GetComponentInChildren<Text>().text);
            world.Camera.MoveTo(new Vector3(54, 0, 54), IslandCamera.NearDistance, instant: true);
            yield return Settle();
            Assert.IsNull(Find(DragonCaption), "An off-screen dragon leaves no floating label");
            Assert.AreEqual(22000, _ctx.GameState.Snapshot.ActiveDragons.Single().SatietyMilli);
            Assert.IsEmpty(_transport.Commands);
        }

        [UnityTest]
        public IEnumerator Canvas_dragon_reacts_to_a_feed_once_beside_the_profile()
        {
            yield return StartReady();
            var world = _host.GetComponentInChildren<IslandWorld>();
            world.Camera.SendMessage("Begin", world.DragonScreen(Dragon).Value);
            world.Camera.SendMessage("End");
            yield return Settle();
            Assert.IsNotNull(Find("auth.panel"));
            Assert.IsNull(Find(DragonCaption));
            DisplaySettings.ReducedMotion = false;
            var read = NewRead();
            read.Wallet.Single(w => w.Id == "food").Amount = 999;
            var frame = Ready(read);
            frame.ActionReceipt = Receipt("dragon.feed", read);
            frame.ActionReceipt.Feed = new LocalFeedResult { DragonId = Dragon, ConsumedFood = 1, XpGranted = 1,
                SatietyBeforeMilli = 100000, SatietyAfterMilli = 100000 };
            Assert.IsTrue(_ctx.GameState.Apply(frame));
            yield return Settle();
            var bubble = (RectTransform)Node(DragonCaption).transform;
            var caption = bubble.GetComponentInChildren<Text>();
            Assert.AreEqual(Loc.Get("ui.auth_island.mood_eating"), caption.text);
            Assert.IsFalse(ScreenBounds(bubble).Overlaps(ScreenBounds((RectTransform)Node("auth.panel").transform)));
            yield return new WaitForSeconds(.85f);
            Assert.AreSame(bubble, Node(DragonCaption).transform, "The actor updates without recreating the bubble");
            Assert.AreEqual(Loc.Get("ui.auth_island.mood_happy"), caption.text);
            DisplaySettings.ReducedMotion = true;
            yield return Settle();
            Assert.IsNull(Find(DragonCaption));
            DisplaySettings.ReducedMotion = false;
            Assert.IsTrue(_ctx.GameState.Apply(frame));
            yield return Settle();
            Assert.IsNull(Find(DragonCaption), "Reconciling the same request cannot replay its reaction");
            Assert.AreEqual(999, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.IsEmpty(_transport.Commands);
        }
    }
}
#endif
