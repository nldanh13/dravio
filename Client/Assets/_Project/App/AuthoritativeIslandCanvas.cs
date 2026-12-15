#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Dravio.UI.Kit;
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
        readonly RectTransform _safe, _header, _panel, _modal, _dialog;
        readonly CanvasGroup _headerGroup, _panelGroup;
        readonly GameObject _ownedEvents;
        readonly ScrollRect _headerScroll, _bodyScroll, _dialogScroll;
        public RectTransform Root { get; }
        public RectTransform Header { get; }
        public RectTransform Body { get; }
        public RectTransform Confirmation { get; }

        public AuthoritativeIslandCanvas(Transform parent)
        {
            Root = Ui.Node("AuthoritativeIslandCanvas", parent);
            UxId.Tag(Root.gameObject, "auth.canvas");
            var canvas = Root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            _scaler = Root.gameObject.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = Tokens.CanvasDp;
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _scaler.matchWidthOrHeight = 1;
            _raycaster = Root.gameObject.AddComponent<GraphicRaycaster>();
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            {
                _ownedEvents = new GameObject("AuthoritativeIslandEvents", typeof(EventSystem), typeof(StandaloneInputModule));
                _ownedEvents.transform.SetParent(parent, false);
            }

            _safe = Ui.Node("Safe", Root);
            Ui.Stretch(_safe);
            _safe.gameObject.AddComponent<SafeAreaFitter>();
            _header = Ui.Panel(_safe, "WalletPanel").rectTransform;
            _headerGroup = _header.gameObject.AddComponent<CanvasGroup>();
            Header = Scroll(_header, "WalletScroll", out _headerScroll);
            _panel = Ui.Panel(_safe, "IslandPanel").rectTransform;
            _panelGroup = _panel.gameObject.AddComponent<CanvasGroup>();
            Body = Scroll(_panel, "IslandScroll", out _bodyScroll);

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

        public void ShowConfirmation(bool shown)
        {
            _modal.gameObject.SetActive(shown);
            _headerGroup.interactable = _headerGroup.blocksRaycasts = !shown;
            _panelGroup.interactable = _panelGroup.blocksRaycasts = !shown;
        }

        public void Reflow()
        {
            _scaler.referenceResolution = Tokens.CanvasDp;
            var size = _safe.rect.size;
            float width = Mathf.Max(Tokens.TouchMin, size.x - Tokens.Space2 * 2);
            float availableHeight = Mathf.Max(Tokens.TouchMin, size.y - Tokens.Space2 * 2);
            // Both regions scroll. Their viewport bounds never act as text
            // height limits, even with large text or a narrow safe area.
            Ui.Place(_header, Ui.TopLeft, new Vector2(Tokens.Space2, -Tokens.Space2), new Vector2(width, _header.rect.height));
            LayoutRebuilder.ForceRebuildLayoutImmediate(Header);
            float headerHeight = Mathf.Min(availableHeight * .34f,
                Mathf.Max(72, LayoutUtility.GetPreferredHeight(Header) + Tokens.Space3 * 2));
            _header.sizeDelta = new Vector2(width, headerHeight);
            float panelWidth = size.x < 500 ? width : Mathf.Min(380, width * .49f);
            Ui.Place(_panel, Ui.TopLeft, new Vector2(Tokens.Space2, -Tokens.Space2 - headerHeight - Tokens.Space2),
                new Vector2(panelWidth, Mathf.Max(Tokens.TouchMin, availableHeight - headerHeight - Tokens.Space2)));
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
