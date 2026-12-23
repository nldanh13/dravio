#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Dravio.UI.Kit;
using Dravio.UI.Screens;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dravio.App
{
    // Layout and hit testing for the verified local island. It deliberately has
    // no game state, transport or dependency on the demo's UiRoot.
    internal sealed class AuthoritativeIslandCanvas : IDisposable
    {
        readonly CanvasScaler _scaler;
        readonly GraphicRaycaster _raycaster;
        readonly List<RaycastResult> _hits = new List<RaycastResult>();
        readonly RectTransform _safe, _panel, _jobDock, _modal, _dialog;
        readonly CanvasGroup _hudGroup, _panelGroup, _jobsGroup;
        readonly GameObject _ownedEvents;
        readonly ScrollRect _bodyScroll, _dialogScroll;
        bool _panelShown, _hasJobs;
        bool _highContrast;
        object _skinManifest;
        public RectTransform Root { get; }
        public SharedIslandHud Hud { get; }
        public RectTransform Jobs { get; }
        public RectTransform JobDock => _jobDock;
        public RectTransform Panel => _panel;
        public RectTransform Body { get; }
        public RectTransform Confirmation { get; }

        public AuthoritativeIslandCanvas(Transform parent, Action<string> navigate)
        {
            Root = Ui.Node("AuthoritativeIslandCanvas", parent);
            UxId.Tag(Root.gameObject, "auth.canvas");
            var canvas = Root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            _scaler = Root.gameObject.AddComponent<CanvasScaler>();
            CanvasFit.Apply(_scaler);
            _scaler.referenceResolution = Tokens.CanvasDp;
            _raycaster = Root.gameObject.AddComponent<GraphicRaycaster>();
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            {
                _ownedEvents = new GameObject("AuthoritativeIslandEvents", typeof(EventSystem), typeof(StandaloneInputModule));
                _ownedEvents.transform.SetParent(parent, false);
            }

            _safe = Ui.Node("Safe", Root);
            Ui.Stretch(_safe);
            _safe.gameObject.AddComponent<SafeAreaFitter>();
            var hudRoot = Ui.Node("IslandHud", _safe);
            Ui.Stretch(hudRoot);
            _hudGroup = hudRoot.gameObject.AddComponent<CanvasGroup>();
            Hud = SharedIslandHud.Create(hudRoot, navigate);
            _jobDock = Ui.Node("JobsDock", _safe);
            _jobsGroup = _jobDock.gameObject.AddComponent<CanvasGroup>();
            Jobs = Ui.ScrollV(_jobDock, Tokens.Space2, out _);
            _panel = Ui.Panel(_safe, "IslandPanel").rectTransform;
            UxId.Tag(_panel.gameObject, "auth.panel");
            _panelGroup = _panel.gameObject.AddComponent<CanvasGroup>();
            Body = Scroll(_panel, "IslandScroll", out _bodyScroll);
            _panel.gameObject.SetActive(false);
            _jobDock.gameObject.SetActive(false);

            // The raycast surface covers the entire display, including outside
            // the safe area. A confirmation must also fence the island camera.
            _modal = Ui.Node("ConfirmationLayer", Root);
            Ui.Stretch(_modal);
            var scrim = Ui.Image(_modal, "Blocker", Tokens.BgScrim, raycast: true);
            Ui.Stretch(scrim.rectTransform);
            UxId.Tag(scrim.gameObject, "auth.confirmation.blocker");
            var modalSafe = Ui.Node("Safe", _modal);
            Ui.Stretch(modalSafe);
            modalSafe.gameObject.AddComponent<SafeAreaFitter>();
            _dialog = Ui.Panel(modalSafe, "Confirmation").rectTransform;
            UxId.Tag(_dialog.gameObject, "auth.confirmation");
            Confirmation = Scroll(_dialog, "ConfirmationScroll", out _dialogScroll);
            _modal.gameObject.SetActive(false);
            Root.gameObject.SetActive(false);
        }

        static RectTransform Scroll(RectTransform parent, string name, out ScrollRect scroll)
        {
            var area = Ui.Node(name, parent);
            Ui.Stretch(area, Tokens.Space3, Tokens.Space3, Tokens.Space3, Tokens.Space3);
            return Ui.ScrollV(area, Tokens.Space2, out scroll);
        }

        public void SetVisible(bool visible) => Root.gameObject.SetActive(visible);

        public void ShowPanel(bool shown)
        {
            _panelShown = shown;
            _panel.gameObject.SetActive(shown);
            _jobDock.gameObject.SetActive(_hasJobs && !shown);
            Hud.SetDetailFocus(shown);
        }

        public void ShowJobs(bool shown)
        {
            _hasJobs = shown;
            _jobDock.gameObject.SetActive(shown && !_panelShown);
        }

        public void ShowConfirmation(bool shown)
        {
            _modal.gameObject.SetActive(shown);
            Hud.SetInteractable(!shown);
            _hudGroup.interactable = _hudGroup.blocksRaycasts = !shown;
            _jobsGroup.interactable = _jobsGroup.blocksRaycasts = !shown;
            _panelGroup.interactable = _panelGroup.blocksRaycasts = !shown;
        }

        public void Reflow()
        {
            _scaler.referenceResolution = Tokens.CanvasDp;
            if (_highContrast != DisplaySettings.HighContrast || !ReferenceEquals(_skinManifest, Skin.Manifest))
            {
                _highContrast = DisplaySettings.HighContrast;
                _skinManifest = Skin.Manifest;
                foreach (var panel in new[] { _panel, _dialog })
                {
                    var background = panel.GetComponent<Image>();
                    background.color = _highContrast ? Tokens.BgPanelOpaque : Tokens.BgPanel;
                    Skin.Apply(background, "frame.panel");
                }
            }
            var size = _safe.rect.size;
            float width = Mathf.Max(Tokens.TouchMin, size.x - Tokens.HudMargin * 2);
            // Keep the upper shortcuts reachable beside a detail panel. Text
            // grows inside the scroll viewport, never into the shared HUD.
            float panelWidth = Mathf.Max(Tokens.TouchMin,
                Mathf.Min(380, size.x < 500 ? width - Tokens.TouchMin - Tokens.Space4 : width * .49f));
            float dockWidth = Mathf.Min(320, Mathf.Max(Tokens.TouchMin,
                Mathf.Min(width * .42f, width - 3 * 64 - 2 * Tokens.Space4 - Tokens.HudMargin)));
            Hud.Reflow(_panelShown ? panelWidth : _hasJobs ? dockWidth : 0);
            float top = Hud.TopInset;
            float availableHeight = Mathf.Max(Tokens.TouchMin, size.y - top - Tokens.HudMargin);
            Ui.Place(_panel, Ui.TopLeft, new Vector2(Tokens.HudMargin, -top),
                new Vector2(panelWidth, availableHeight));
            float jobsHeight = 0;
            foreach (var card in Jobs.GetComponentsInChildren<BuilderSlotView>(false))
                jobsHeight += card.LayoutForWidth(dockWidth) + Tokens.Space2;
            // The tracked quest (or HQ shortcut) can share the scrolling dock
            // with active builders. Count direct buttons only, never nested controls.
            for (int i = 0; i < Jobs.childCount; i++)
            {
                var child = Jobs.GetChild(i);
                if (child.gameObject.activeSelf && child.TryGetComponent<UiButton>(out var goal) &&
                    !child.TryGetComponent<BuilderSlotView>(out _))
                    jobsHeight += Mathf.Max(Tokens.TouchMin, Ui.TextHeight(goal.Label, dockWidth - 24) + 12) + Tokens.Space2;
            }
            jobsHeight = Mathf.Max(0, jobsHeight - Tokens.Space2);
            // Thẻ mục tiêu dùng chung (Nhiệm vụ · Việc cần làm) giữ góc dưới trái; dock việc nằm ngay trên nó.
            float dockBottom = Tokens.HudMargin + Hud.BottomLeftInset;
            Ui.Place(_jobDock, Ui.BottomLeft, new Vector2(Tokens.HudMargin, dockBottom),
                new Vector2(dockWidth, Mathf.Min(jobsHeight, Mathf.Max(Tokens.TouchMin, availableHeight - Hud.BottomLeftInset))));
            var modalSize = ((RectTransform)_dialog.parent).rect.size;
            Ui.Place(_dialog, Ui.Center, Vector2.zero, new Vector2(
                Mathf.Max(Tokens.TouchMin, Mathf.Min(600, modalSize.x - Tokens.Space4 * 2)),
                Mathf.Max(Tokens.TouchMin, modalSize.y - Tokens.Space4 * 2)));
        }

        public bool ContainsPointer(Vector2 screen)
        {
            if (!Root.gameObject.activeInHierarchy || EventSystem.current == null) return false;
            _hits.Clear();
            _raycaster.Raycast(new PointerEventData(EventSystem.current) { position = screen }, _hits);
            return _hits.Count > 0;
        }

        public float ScrollPosition => _bodyScroll.verticalNormalizedPosition;
        public void ScrollTo(float position)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(Body);
            _bodyScroll.StopMovement();
            _bodyScroll.verticalNormalizedPosition = Mathf.Clamp01(position);
        }
        public void ResetConfirmationScroll()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(Confirmation);
            _dialogScroll.StopMovement();
            _dialogScroll.verticalNormalizedPosition = 1;
        }

        public void Reveal(RectTransform target)
        {
            if (target == null || !target.IsChildOf(Body)) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(Body);
            float distance = Body.rect.height - _bodyScroll.viewport.rect.height;
            if (distance <= 0) return;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(Body, target);
            float offset = Body.rect.yMax - bounds.center.y - _bodyScroll.viewport.rect.height * .5f;
            _bodyScroll.StopMovement();
            _bodyScroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(offset / distance);
        }

        public static void Clear(RectTransform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        public static Text Label(Transform parent, string value, string id = null, bool title = false)
        {
            var text = Ui.Text(parent, title ? "Title" : "Text", value ?? "", title ? Tokens.TypeTitle : Tokens.TypeBody,
                title ? Tokens.TextPrimary : Tokens.TextSecondary, TextAnchor.UpperLeft, true,
                title ? FontStyle.Bold : FontStyle.Normal);
            Ui.Size(text, height: title ? Tokens.TypeTitle : Tokens.TypeBody, flexW: 1);
            if (id != null) UxId.Tag(text.gameObject, id);
            return text;
        }

        public static UiButton Button(Transform parent, string value, string id, bool primary = false)
        {
            var button = Ui.Button(parent, primary ? ButtonKind.Primary : ButtonKind.Secondary, value, id,
                new Vector2(Tokens.TouchMin, primary ? Tokens.TouchPrimary : Tokens.TouchMin));
            Ui.Size(button, flexW: 1);
            return button;
        }

        public static InputField Input(Transform parent, string value, string id, int limit, Action<string> changed)
        {
            var background = Ui.Image(parent, "Input_" + id, Tokens.BgPanelOpaque, Tokens.RadiusM, true);
            UxId.Tag(background.gameObject, id);
            Ui.Ring(background.rectTransform, "Outline", Tokens.TextSecondary, Tokens.RadiusM, 1);
            var text = Ui.Text(background.transform, "Value", "", Tokens.TypeBody, Tokens.TextPrimary);
            Ui.Stretch(text.rectTransform, Tokens.Space3, Tokens.Space3, Tokens.Space2, Tokens.Space2);
            var input = background.gameObject.AddComponent<InputField>();
            input.targetGraphic = background;
            input.textComponent = text;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = limit;
            input.text = value ?? "";
            // Parsing belongs to the existing presenter, including signed X/Y
            // and the exact wire integer range. Editing never sends a command.
            input.onValueChanged.AddListener(v =>
            {
                if (input != null && input.gameObject.activeInHierarchy) changed(v);
            });
            var settings = text.GetGenerationSettings(new Vector2(100, 0));
            float lineHeight = text.cachedTextGeneratorForLayout.GetPreferredHeight("0", settings) / text.pixelsPerUnit;
            Ui.Size(background, height: Mathf.Max(Tokens.TouchMin, Mathf.Ceil(lineHeight) + Tokens.Space2 * 2), flexW: 1);
            return input;
        }

        public void Dispose()
        {
            if (Root != null) { Root.gameObject.SetActive(false); UnityEngine.Object.Destroy(Root.gameObject); }
            if (_ownedEvents != null) { _ownedEvents.SetActive(false); UnityEngine.Object.Destroy(_ownedEvents); }
        }
    }

    // Hearts are reused only on the isolated model stage. The shared world
    // effect faces Camera.main; this stage instead has its own preview camera.
    internal sealed class AuthoritativePreviewHearts : MonoBehaviour
    {
        public Camera PreviewCamera;
        void LateUpdate()
        {
            if (PreviewCamera == null) return;
            foreach (Transform heart in transform)
                heart.rotation = Quaternion.LookRotation(heart.position - PreviewCamera.transform.position, Vector3.up);
        }
    }
}
#endif
