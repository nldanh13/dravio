#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.App;
using Dravio.Core.Navigation;
using Dravio.Core.Network;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    [Category("Gameplay")]
    public sealed class UiDisplayCameraTests
    {
        readonly List<(Camera camera, bool enabled)> _previous = new List<(Camera, bool)>();
        readonly List<GameObject> _owned = new List<GameObject>();
        readonly List<RenderTexture> _textures = new List<RenderTexture>();
        GameObject _host;

        [SetUp]
        public void SetUp()
        {
            // A scene camera left by the Editor must not hide the empty-display
            // regression. Borrow only its enabled flag and restore it after the test.
            foreach (var camera in Camera.allCameras)
            {
                if (camera.cameraType != CameraType.Game || camera.targetTexture != null || camera.targetDisplay != 0) continue;
                _previous.Add((camera, camera.enabled));
                camera.enabled = false;
            }
            _host = Own("UiDisplayCameraFixture");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var owned in _owned)
            {
                if (owned == null) continue;
                owned.SetActive(false);
                Object.Destroy(owned);
            }
            yield return null;
            foreach (var texture in _textures)
            {
                if (texture == null) continue;
                texture.Release();
                Object.Destroy(texture);
            }
            foreach (var prior in _previous)
                if (prior.camera != null) prior.camera.enabled = prior.enabled;
            _owned.Clear();
            _textures.Clear();
            _previous.Clear();
            _host = null;
            yield return null;
        }

        GameObject Own(string name)
        {
            var value = new GameObject(name);
            _owned.Add(value);
            return value;
        }

        Camera OtherCamera(string name) => Own(name).AddComponent<Camera>();

        static Camera[] DisplayCameras() => Camera.allCameras
            .Where(camera => camera.isActiveAndEnabled && camera.cameraType == CameraType.Game &&
                camera.targetTexture == null && camera.targetDisplay == 0)
            .ToArray();

        static void AssertClearOnly(Camera camera)
        {
            Assert.IsNotNull(camera);
            Assert.IsTrue(camera.isActiveAndEnabled);
            Assert.AreEqual(0, camera.cullingMask, "The fallback must not render a hidden world or preview models");
            Assert.AreEqual(CameraClearFlags.SolidColor, camera.clearFlags);
            Assert.AreEqual(new Rect(0, 0, 1, 1), camera.rect);
            Assert.AreEqual(0, camera.targetDisplay);
            Assert.IsNull(camera.targetTexture);
            Assert.IsFalse(camera.CompareTag("MainCamera"), "IslandWorld must never borrow the UI fallback");
            Assert.IsNull(camera.GetComponent<AudioListener>());
            Assert.IsNull(camera.GetComponent<Dravio.UI.World.IslandCamera>());
        }

        [UnityTest]
        public IEnumerator Ui_display_camera_covers_an_empty_display_and_ignores_render_texture_cameras()
        {
            var owner = UiDisplayCamera.Attach(_host.transform);
            var output = owner.GetComponent<Camera>();
            // Attach must cover initial boot before any world or LateUpdate exists.
            AssertClearOnly(output);
            CollectionAssert.AreEqual(new[] { output }, DisplayCameras());

            var preview = OtherCamera("OffscreenDragonPreview");
            var texture = new RenderTexture(32, 32, 16);
            _textures.Add(texture);
            texture.Create();
            preview.targetTexture = texture;
            preview.cullingMask = 1 << 7;
            yield return null;
            AssertClearOnly(output);
            CollectionAssert.AreEqual(new[] { output }, DisplayCameras());
            Assert.IsTrue(preview.isActiveAndEnabled, "The UI fallback must not stop an independent preview");
            Assert.AreSame(texture, preview.targetTexture);
            Assert.AreEqual(1 << 7, preview.cullingMask);
        }

        [UnityTest]
        public IEnumerator Ui_display_camera_yields_without_mutating_an_existing_display_camera()
        {
            var existing = OtherCamera("BorrowedDisplayCamera");
            existing.tag = "MainCamera";
            const int originalMask = (1 << 0) | (1 << 5);
            var originalColor = new Color(.13f, .27f, .41f, 1f);
            existing.cullingMask = originalMask;
            existing.clearFlags = CameraClearFlags.Depth;
            existing.backgroundColor = originalColor;
            existing.depth = 7;
            existing.orthographic = true;
            existing.orthographicSize = 12;

            var owner = UiDisplayCamera.Attach(_host.transform);
            var output = owner.GetComponent<Camera>();
            Assert.IsFalse(output.enabled, "Attach should immediately yield to an existing display camera");
            yield return null;
            CollectionAssert.AreEqual(new[] { existing }, DisplayCameras());
            AssertExistingUnchanged();

            existing.enabled = false;
            yield return null;
            AssertClearOnly(output);
            CollectionAssert.AreEqual(new[] { output }, DisplayCameras());
            Assert.IsFalse(existing.enabled, "The fallback must not re-enable a suspended world camera");
            AssertExistingUnchanged();

            existing.enabled = true;
            yield return null;
            Assert.IsFalse(output.enabled, "The fallback must stop rendering when the world returns");
            CollectionAssert.AreEqual(new[] { existing }, DisplayCameras());
            Assert.AreSame(existing, Camera.main);
            AssertExistingUnchanged();

            void AssertExistingUnchanged()
            {
                Assert.AreEqual(originalMask, existing.cullingMask);
                Assert.AreEqual(CameraClearFlags.Depth, existing.clearFlags);
                Assert.AreEqual(originalColor, existing.backgroundColor);
                Assert.AreEqual(7, existing.depth);
                Assert.IsTrue(existing.orthographic);
                Assert.AreEqual(12, existing.orthographicSize);
                Assert.IsTrue(existing.CompareTag("MainCamera"));
                Assert.IsNull(existing.targetTexture);
                Assert.IsNull(existing.transform.parent, "The UI owner must not reparent a borrowed scene camera");
            }
        }

        [UnityTest]
        public IEnumerator Ui_display_camera_lifecycle_releases_only_its_owned_camera()
        {
            var owner = UiDisplayCamera.Attach(_host.transform);
            var output = owner.GetComponent<Camera>();
            AssertClearOnly(output);
            Assert.IsTrue(owner.transform.IsChildOf(_host.transform));

            owner.enabled = false;
            Assert.IsFalse(output.enabled, "Disabling the owner must immediately retire its camera");
            yield return null;
            owner.enabled = true;
            yield return null;
            AssertClearOnly(output);

            _host.SetActive(false);
            Assert.IsFalse(output.isActiveAndEnabled);
            yield return null;
            _host.SetActive(true);
            yield return null;
            AssertClearOnly(output);

            var existing = OtherCamera("SurvivingSceneCamera");
            existing.cullingMask = 1 << 3;
            yield return null;
            Assert.IsFalse(output.enabled);
            _host.SetActive(false);
            Object.Destroy(_host);
            yield return null;
            Assert.IsTrue(owner == null, "Destroying the UI must release its helper");
            Assert.IsTrue(output == null, "Destroying the UI must release its camera child");
            Assert.IsTrue(existing != null && existing.isActiveAndEnabled, "A scene camera is not owned by the UI");
            Assert.AreEqual(1 << 3, existing.cullingMask);
            CollectionAssert.AreEqual(new[] { existing }, DisplayCameras());
        }

        [UnityTest]
        public IEnumerator Local_blocked_view_has_display_output_before_any_island_exists()
        {
            var worldsBefore = Object.FindObjectsByType<IslandWorld>(FindObjectsSortMode.None);
            var context = new GameContext { GameState = new GameState() };
            var view = _host.AddComponent<LocalTutorialGameView>();
            view.Init(context, "Fixture setup blocked");
            var owner = _host.GetComponentInChildren<UiDisplayCamera>();
            Assert.IsNotNull(owner, "Blocked setup also needs a display before any world or product Canvas exists");
            var output = owner.GetComponent<Camera>();
            AssertClearOnly(output);
            yield return null;

            Assert.AreEqual(AuthoritativeSurface.Diagnostics, view.VisibleSurface);
            Assert.IsNull(context.State, "Missing local setup must not manufacture a demo island");
            Assert.IsNull(context.Root);
            Assert.IsNull(context.Bus);
            Assert.IsNull(context.GameState.Snapshot);
            Assert.IsNull(view.CanvasRoot);
            Assert.IsNull(view.SystemCanvasRoot);
            CollectionAssert.AreEquivalent(worldsBefore, Object.FindObjectsByType<IslandWorld>(FindObjectsSortMode.None));
            CollectionAssert.AreEqual(new[] { output }, DisplayCameras());
            AssertClearOnly(output);
        }
    }
}
#endif
