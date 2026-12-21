using System;
using System.Collections;
using Dravio.Core.Skin;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Dravio.Tests
{
    public sealed class DragonArtTests
    {
        const string Slot = "model.dragon.FAM_001";
        string _previousSkin;
        Func<string, SkinApproval, SkinModel> _previousProvider;
        GameObject _source, _stage;
        int _calls, _released;

        [SetUp]
        public void SetUp()
        {
            _calls = _released = 0;
            _source = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _stage = new GameObject("Art QA");
            _previousSkin = Skin.Id;
            Skin.Load("dravio_v2", save: false);
            _previousProvider = Skin.SetModelProvider((id, approval) =>
            {
                _calls++;
                return new SkinModel { Slot = approval.Slot, Prefab = _source, Tris = approval.Tris, OnRelease = () => _released++ };
            });
        }

        [TearDown]
        public void TearDown()
        {
            Skin.SetModelProvider(_previousProvider);
            Skin.Load(_previousSkin, save: false);
            Object.Destroy(_source);
            Object.Destroy(_stage);
        }

        [Test]
        public void NoLookupWithoutApprovalAndNoTrustInReportedTriangleCount()
        {
            Assert.IsNull(Skin.Model(Slot));
            Assert.AreEqual(0, _calls);
            Skin.Load("dravio_v2", save: false);
            Skin.Manifest.Approvals[Slot] = new SkinApproval { Slot = Slot, Tris = 10 };
            Assert.IsNull(Skin.Model(Slot));
            Assert.AreEqual(1, _released);
            StringAssert.Contains("changed_since_approval", Skin.Rejected[0]);
        }

        [UnityTest]
        public IEnumerator CacheAndEveryLiveViewKeepTheirOwnReference()
        {
            Skin.Manifest.Approvals[Slot] = new SkinApproval { Slot = Slot, Tris = 12 };
            var model = Skin.Model(Slot);
            Assert.IsNotNull(model);
            Assert.AreSame(model, Skin.Model(Slot));
            Assert.AreEqual(1, _calls);
            var a = ModelView.Spawn(model, _stage.transform, "A", ModelFit.Length, 1.4f);
            var b = ModelView.Spawn(model, _stage.transform, "B", ModelFit.Length, 1.4f);
            Skin.Load("placeholder", save: false);
            Object.Destroy(a.gameObject);
            yield return null;
            Assert.AreEqual(0, _released);
            Assert.IsNull(b.GetComponentInChildren<Collider>());
            Object.Destroy(b.gameObject);
            yield return null;
            Assert.AreEqual(1, _released);
        }

        [UnityTest]
        public IEnumerator MemoryPressureDropsOnlyCacheOwnedModels()
        {
            Skin.Manifest.Approvals[Slot] = new SkinApproval { Slot = Slot, Tris = 12 };
            var model = Skin.Model(Slot);
            var view = ModelView.Spawn(model, _stage.transform, "Live", ModelFit.Length, 1.4f);
            Skin.TrimUnused();
            Assert.AreEqual(0, _released);
            Assert.AreSame(model, Skin.Model(Slot));
            Object.Destroy(view.gameObject);
            yield return null;
            Skin.TrimUnused();
            Assert.AreEqual(1, _released);
            Assert.AreNotSame(model, Skin.Model(Slot));
            Assert.AreEqual(2, _calls);
        }

#if UNITY_EDITOR
        [Test]
        public void AuditCountsUnmanagedMeshesAndChecksClipAliasesAndFittedSize()
        {
            _source.transform.SetParent(_stage.transform, false);
            var close = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var far = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            close.transform.SetParent(_stage.transform, false);
            far.transform.SetParent(_stage.transform, false);
            _stage.AddComponent<LODGroup>().SetLODs(new[] {
                new LOD(.5f, new[] { close.GetComponent<Renderer>() }),
                new LOD(.01f, new[] { far.GetComponent<Renderer>() })
            });
            var move = new AnimationClip { name = "Dragon@MOVE" };
            try
            {
                var r = DragonArtAudit.Inspect(new SkinModel { Slot = Slot, Prefab = _stage, Clips = new[] { move } });
                Assert.AreEqual(24, r.Model.Tris);
                Assert.AreEqual(1, r.LodGroups);
                Assert.AreEqual(3, r.ColliderCount);
                Assert.AreEqual(SkinCatalog.Get(Slot).SizeM, r.Size.z, .001f);
                Assert.IsTrue(r.Errors.Exists(e => e.Contains("LOD")));
                Assert.IsTrue(r.Warnings.Exists(w => w.Contains("pivot")));
                Assert.IsFalse(r.Warnings.Exists(w => w.Contains("walk")));
                Assert.IsTrue(r.Warnings.Exists(w => w.Contains("idle")));
            }
            finally { Object.Destroy(move); }
        }
#endif
    }
}
