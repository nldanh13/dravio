#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Dravio.Tests
{
    public sealed class RealmPanelTests
    {
        [TestCase("wss://example.invalid/chat", true)]
        [TestCase("ws://127.0.0.1:2568/", true)]
        [TestCase("ws://example.invalid/", false)]
        [TestCase("wss://example.invalid/?token=abc", false)]
        [TestCase("wss://user@example.invalid/", false)]
        [TestCase("https://example.invalid/", false)]
        public void AllowOnlySecureOrLoopbackSockets(string url, bool allowed)
        {
            var socket = typeof(RealmPanel).Assembly.GetType("Dravio.UI.Navigation.RealmSocket");
            var valid = socket.GetMethod("Valid", BindingFlags.Static | BindingFlags.NonPublic);
            bool CanConnect(string token) => (bool)valid.Invoke(null, new object[] { url, token, null });
            Assert.AreEqual(allowed, CanConnect(new string('a', 64)));
            Assert.IsFalse(CanConnect(new string('z', 64)));
            Assert.IsFalse(CanConnect(new string('b', 63)));
        }

        [UnityTest]
        public IEnumerator SnapshotUpdatesDoNotAcceptDuelsOrLoseUnsentDrafts()
        {
            var root = new GameObject("RealmCanvas", typeof(RectTransform), typeof(Canvas));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            try
            {
                var panel = root.AddComponent<RealmPanel>();
                var flags = BindingFlags.NonPublic | BindingFlags.Instance;
                typeof(RealmPanel).GetMethod("Build", flags).Invoke(panel, null);
                void Receive(string data) => typeof(RealmPanel).GetMethod("Receive", flags)
                    .Invoke(panel, new object[] { data });
                UxId Find(string id) => UxId.Find(root.transform, "realm." + id);
                void Page(int i) => Find("tab." + i).GetComponent<UiButton>().SimulateClick();

                const string Base = "{\"op\":\"state\",\"now\":100,\"me\":\"a\",\"hq\":5," +
                    "\"players\":[{\"id\":\"a\",\"name\":\"Sương\",\"power\":81},{\"id\":\"b\",\"name\":\"Lam\",\"power\":88}],"+
                    "\"guildId\":\"g\",\"guildName\":\"Bình Minh\",\"freeChat\":true,";
                Receive(Base + "\"incoming\":\"b\",\"actors\":[{\"name\":\"Lam\",\"startAt\":80,\"endAt\":120,\"toX\":4}]}");
                Assert.IsNotNull(Find("sea"));
                Receive(Base + "\"actors\":[{\"name\":\"NPC\",\"npc\":true,\"startAt\":80,\"endAt\":120,\"toX\":4}]}");
                Assert.IsTrue(Array.Exists(root.GetComponentsInChildren<Text>(), t => t.text == Dravio.Core.Text.Loc.Get("ui.realm.npc_patrol")));
                Receive(Base + "\"incoming\":\"b\",\"watch\":{\"x\":3,\"y\":4}," +
                    "\"sites\":[{\"x\":3,\"y\":4,\"name\":\"Bãi quả Lộc\",\"type\":\"resource\",\"resource\":\"food\",\"stock\":75}]}");
                Assert.That(Find("site").GetComponent<Text>().text, Does.Contain("Bãi quả Lộc").And.Contain("75"));
                Page(1);
                yield return null;
                Assert.IsNotNull(Find("accept"));
                Assert.IsNotNull(Find("decline"));
                Assert.IsFalse(Find("challenge.0").GetComponent<UiButton>().Interactable);
                Assert.IsNull(Find("replay"));

                Receive(Base + "\"duel\":{\"id\":\"fight\",\"enemy\":\"Lam\",\"win\":true,\"at\":99," +
                    "\"rounds\":[{\"left\":60,\"right\":50},{\"left\":22,\"right\":0}]}}");
                yield return null;
                Assert.IsNull(Find("accept"));
                Assert.IsNotNull(Find("replay"));
                Page(3);
                var field = Find("chat.field").GetComponent<InputField>();
                field.text = "Hẹn gặp ở bến";
                Receive(Base + "\"chat\":[{\"name\":\"Lam\",\"text\":\"Xin chào!\",\"at\":100}]}");
                yield return null;
                Assert.AreSame(field, Find("chat.field").GetComponent<InputField>());
                Assert.AreEqual("Hẹn gặp ở bến", field.text);
                Assert.IsFalse(field.textComponent.supportRichText);
                Receive(Base + "\"chat\":[{\"id\":\"m1\",\"sender\":\"b\",\"name\":\"Lam\",\"text\":\"Xin chào!\",\"at\":100}]}");
                Assert.IsNotNull(Find("report.m1"));
                Assert.IsTrue(Array.Exists(root.GetComponentsInChildren<Text>(), t => t.text == Dravio.Core.Text.Loc.Get("ui.realm.preset.hello")));
                Page(4);
                Receive(Base + "\"rally\":{\"id\":\"r\",\"endsAt\":195,\"count\":1}}");
                yield return null;
                Assert.IsNotNull(Find("support"));
                Receive(Base + "\"rally\":{\"id\":\"r\",\"endsAt\":99,\"count\":2,\"joined\":true}}");
                yield return null;
                Assert.IsNotNull(Find("resolve"));
                Assert.IsNull(Find("support"));
                Receive(Base + "\"rallyReports\":[{\"id\":\"old\",\"at\":99,\"win\":true,\"turns\":5,\"teams\":2}]}");
                yield return null;
                Assert.IsNotNull(Find("raid_report.old"));
                Receive("{\"op\":\"state\",\"now\":100,\"me\":\"a\",\"hq\":5,\"rallyReports\":[{\"id\":\"old\",\"at\":99,\"win\":true,\"turns\":5,\"teams\":2}]}");
                yield return null;
                Assert.IsNotNull(Find("raid_report.old")); // Even after leaving the alliance.
                Receive(Base + "\"rallyReports\":[]}");
                yield return null;
                Assert.IsNull(Find("raid_report.old"));
                Assert.IsNull(Find("beacon"));
                Receive(Base + "\"contest\":{\"id\":\"42\",\"endsAt\":200,\"scores\":[{\"id\":\"g\",\"name\":\"Bình Minh\",\"count\":1}]}}");
                yield return null;
                Assert.IsNotNull(Find("beacon"));
                Receive(Base + "\"contest\":{\"id\":\"42\",\"endsAt\":200,\"closed\":true,\"nextOpensAt\":500}}");
                Assert.IsNull(Find("beacon"));
                Receive(Base + "\"contest\":{\"id\":\"42\",\"endsAt\":200,\"joined\":true}}");
                yield return null;
                Assert.IsNull(Find("beacon"));
                Page(2);
                Receive(Base + "\"guildLog\":[{\"name\":\"Lam\",\"action\":\"join\",\"at\":100}]}");
                Assert.IsTrue(Array.Exists(root.GetComponentsInChildren<Text>(), t => t.text == Dravio.Core.Text.Loc.Get("ui.realm.guild_log")));
                Receive(Base + "\"governance\":{\"enabled\":true,\"rank\":5}," +
                    "\"members\":[{\"id\":\"a\",\"name\":\"Sương\",\"rank\":5},{\"id\":\"b\",\"name\":\"Lam\",\"rank\":4,\"mask\":3,\"seasoned\":true}]}");
                yield return null;
                Find("gov.manage.b").GetComponent<UiButton>().SimulateClick();
                yield return null;
                Assert.IsNotNull(Find("gov.mask.kick.b"));
                Assert.IsNotNull(Find("gov.transfer/b"));
                Find("gov.kick/b").GetComponent<UiButton>().SimulateClick();
                yield return null;
                Assert.IsNotNull(Find("gov.confirm.kick/b"));
                Find("gov.cancel.kick/b").GetComponent<UiButton>().SimulateClick();
                yield return null;
                Assert.IsNull(Find("gov.confirm.kick/b"));
                Receive(Base + "\"governance\":{\"enabled\":true,\"rank\":4,\"mask\":3,\"probationUntil\":9999,\"kicksLeft\":3,\"guildKicksLeft\":10}," +
                    "\"members\":[{\"id\":\"a\",\"name\":\"Sương\",\"rank\":4},{\"id\":\"b\",\"name\":\"Lam\",\"rank\":1}]}");
                yield return null;
                Assert.IsNull(Find("gov.kick/b"));
                Assert.IsNull(Find("gov.transfer/b"));
                Assert.IsNull(Find("gov.mask.kick.b"));
                Page(5);
                Receive(Base + "\"supportAvailable\":false}");
                Assert.IsNull(Find("ticket.progress"));
                Receive(Base + "\"supportAvailable\":true,\"tickets\":[{\"id\":\"example-ticket\",\"category\":\"progress\",\"at\":100}]}");
                Assert.IsNotNull(Find("ticket.progress"));
                Assert.IsNotNull(Find("ticket.copy.example-ticket"));

            }
            finally { Object.Destroy(root); }
        }
    }
}
#endif
