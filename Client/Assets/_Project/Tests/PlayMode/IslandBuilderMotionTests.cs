using System.Collections;
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    [Category("Gameplay")]
    public sealed class IslandBuilderMotionTests
    {
        static SliceSnapshot Read(bool busy) => new SliceSnapshot {
            Uid = "player", Epoch = 1, ConfigVersion = 1, Revision = busy ? 2 : 1, ServerReady = true,
            CompletedSteps = new string[11],
            Buildings = new[] {
                new SliceSnapshot.BuildingRow { Id = "hut", DefinitionId = "BLD_002", Level = 1 },
                new SliceSnapshot.BuildingRow { Id = "hq", DefinitionId = "BLD_001", X = -6, Y = 0, Rotation = 90, Level = 1 }
            },
            Jobs = busy ? new[] { new SliceSnapshot.JobRow { Id = "upgrade", Kind = "build", State = "started", TargetId = "hq" } }
                : new SliceSnapshot.JobRow[0]
        };

        [UnityTest]
        public IEnumerator Worker_follows_island_coordinates_and_rebinds_without_replaying_the_walk()
        {
            var root = new GameObject("BuilderTest");
            bool reduced = DisplaySettings.ReducedMotion;
            try
            {
                DisplaySettings.ReducedMotion = false;
                var job = Read(true);
                var route = LocalBuilderRoute.Plan(Read(false), job)["hq"];
                var model = new SceneBuildingVM { BuildingId = "hq", TypeId = "BLD_001", ServerAnchor = true,
                    ServerRotation = 90, X = 26, Y = 32, Footprint = 5, LevelText = "1" };
                var building = WorldBuilding.Create(root.transform, model, Color.white, Color.red);
                building.Bind(model, false);
                model.Busy = true;
                building.Bind(model, false, route);
                Assert.IsTrue(building.BuilderWalking);
                var worker = building.transform.Find("Scaffold/Builder");
                var shadow = building.transform.Find("Scaffold/BuilderShadow");
                Assert.That(Vector3.Distance(worker.position, new Vector3(32.5f, 0, 31.5f)), Is.LessThan(.001f));
                yield return null;
                var position = worker.position;
                var rebound = LocalBuilderRoute.Plan(job, job)["hq"];
                building.Bind(model, true, rebound);
                Assert.IsTrue(building.BuilderWalking);
                Assert.AreEqual(position, worker.position);
                Assert.AreEqual(worker.position.x, shadow.position.x, .001f);
                Assert.AreEqual(worker.position.z, shadow.position.z, .001f);
                yield return new WaitForSeconds(route.Seconds + .1f);
                Assert.IsFalse(building.BuilderWalking);
                var end = new Vector3(route.Destination.X, 0, route.Destination.Z);
                Assert.That(Vector3.Distance(worker.position, end), Is.LessThan(.001f));
                var hammer = worker.Find("Hips/Torso/RightArm/Hammer");
                if (hammer != null) Assert.AreNotEqual(Quaternion.identity, hammer.localRotation);

                model.Busy = false;
                building.Bind(model, false);
                Assert.IsFalse(worker.gameObject.activeInHierarchy);
                model.Busy = true;
                building.Bind(model, false, route);
                Assert.IsTrue(building.BuilderWalking);
                root.SetActive(false);
                root.SetActive(true);
                building.Bind(model, false, rebound);
                Assert.IsFalse(building.BuilderWalking);
                Assert.That(Vector3.Distance(worker.position, end), Is.LessThan(.001f));

                model.Busy = false;
                building.Bind(model, false);
                model.Busy = true;
                building.Bind(model, false, route);
                DisplaySettings.ReducedMotion = true;
                yield return null;
                Assert.IsFalse(building.BuilderWalking);
                Assert.That(Vector3.Distance(worker.position, end), Is.LessThan(.001f));
                Assert.AreEqual(Vector3.one, worker.localScale);
                if (hammer != null) Assert.AreEqual(Quaternion.identity, hammer.localRotation);
            }
            finally
            {
                DisplaySettings.ReducedMotion = reduced;
                Object.Destroy(root);
            }
        }
    }
}
