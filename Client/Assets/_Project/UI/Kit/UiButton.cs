using System;
using System.Collections;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    public enum ButtonKind
    {
        /// <summary>C-01: 64 dp, nền vàng, chữ tối. Một nút chính mỗi màn.</summary>
        Primary,
        /// <summary>C-01b: 48 dp, viền 2 dp.</summary>
        Secondary,
        /// <summary>C-02: 48 dp vuông, biểu tượng.</summary>
        Icon,
        /// <summary>C-01c: nút tròn HUD 64 dp, nhãn 12 sp bên dưới.</summary>
        Round,
        /// <summary>Hàng/tab: nền thẻ, không viền.</summary>
        Flat,
    }

    /// <summary>
    /// Nút chung: mặc định · nhấn · khóa · chờ · chọn (UX06 §1). Nút khóa vẫn chạm được để nói lý do
    /// (C-01, D21.31). Trạng thái chờ khóa chạm đôi. Lún 0,96 trong 80 ms khi nhấn.
    /// </summary>
    public sealed class UiButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler, ILayoutElement
    {
        public ButtonKind Kind;
        public Image Background;
        /// <summary>Nền nút lấy từ skin (đã duyệt): màu trạng thái thành tint trắng/xám, không vẽ viền tạm.</summary>
        public bool Skinned;
        /// <summary>Icon HUD từ skin (nút tròn), null khi dùng ký hiệu chữ tạm.</summary>
        public Image IconArt;
        public Image Outline;
        /// <summary>Chân nổi và viền sáng của nút (Ui.Bevel, Ui.Shine).</summary>
        internal Shadow Edge;
        internal Image Gloss;
        public Text Label;
        public Text Caption;
        internal float WidthFloor = Tokens.TouchMin;
        internal float HeightFloor = Tokens.TouchMin;
        internal float RoundDiameter = 64;

        public float minWidth => Tokens.TouchMin;
        // uGUI 2.6 requires maximum sizes. Leave the button unconstrained so
        // its wrapped label can grow; parent layout elements may set a cap.
        public float maxWidth => LayoutUtility.DefaultMaxSize;
        public float preferredWidth => Mathf.Max(WidthFloor,
            Kind == ButtonKind.Round ? 0 : (Label != null ? Label.preferredWidth + 24 : 0));
        public float flexibleWidth => 0;
        public float minHeight => Tokens.TouchMin;
        public float maxHeight => LayoutUtility.DefaultMaxSize;
        public float preferredHeight
        {
            get
            {
                float width = Mathf.Max(Tokens.TouchMin, ((RectTransform)transform).rect.width);
                if (Kind == ButtonKind.Round)
                    return Mathf.Max(HeightFloor, RoundDiameter + 2 + Ui.TextHeight(Caption, width, 16));
                return Mathf.Max(HeightFloor, Ui.TextHeight(Label, width - 24) + 12);
            }
        }
        public float flexibleHeight => 0;
        public int layoutPriority => 0;
        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() => RefreshLayout();

        /// <summary>Keep a round caption inside its allocated tile at the current text scale.</summary>
        public void RefreshLayout()
        {
            if (Kind != ButtonKind.Round || Caption == null) return;
            float width = Mathf.Max(Tokens.TouchMin, ((RectTransform)transform).rect.width);
            float height = Ui.TextHeight(Caption, width, 16);
            var rt = Caption.rectTransform;
            var size = new Vector2(width, height);
            var position = new Vector2(0, -(RoundDiameter + 2));
            if (rt.sizeDelta != size || rt.anchoredPosition != position)
                Ui.Place(rt, Ui.TopCenter, position, size);
        }

        void OnRectTransformDimensionsChange() => RefreshLayout();

        public event Action Clicked;

        /// <summary>Gọi khi chạm nút khóa; UiRoot gắn để hiện toast lý do.</summary>
        public static Action<string> ShowDisabledReason;

        bool _enabled = true;
        bool _pending;
        bool _selected;
        /// <summary>Nút từng được chọn/bỏ chọn (tab, bộ lọc): luôn vẽ khung để trông chạm được.</summary>
        bool _selectable;
        string _reason;
        string _labelText;
        Coroutine _press;
        Coroutine _spin;

        public bool Interactable => _enabled && !_pending;
        public string DisabledReason => _enabled ? null : _reason;

        public void SetLabel(string text)
        {
            _labelText = text;
            if (Label != null && !_pending) Label.text = text;
            RefreshLayout();
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
        }

        public void SetEnabled(bool enabled, string disabledReason = null)
        {
            if (!enabled && string.IsNullOrEmpty(disabledReason))
                Debug.LogWarning($"[UI] Nút {name} khóa mà không có lý do (vi phạm D21.31).", this);
            _enabled = enabled;
            _reason = disabledReason;
            ApplyVisual();
        }

        public void SetPending(bool pending)
        {
            if (_pending == pending) return;
            _pending = pending;
            if (pending) ResetPress();
            if (_spin != null) StopCoroutine(_spin);
            _spin = null;
            if (pending && isActiveAndEnabled) _spin = StartCoroutine(Spin());
            else if (Label != null) Label.text = _labelText;
            ApplyVisual();
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            _selectable = true;
            ApplyVisual();
        }

        bool _danger;

        /// <summary>Nút nguy hiểm (C-15, S61): nền đỏ, chữ sáng.</summary>
        public void SetDanger(bool danger)
        {
            _danger = danger;
            ApplyVisual();
        }

        void ApplyVisual()
        {
            bool live = _enabled && !_pending;
            Color bg, fg;
            switch (Kind)
            {
                case ButtonKind.Primary:
                    bg = live || _pending ? (_danger ? Tokens.DangerBg : Tokens.BrandPrimary) : Tokens.BgRaised;
                    fg = live || _pending ? (_danger ? Tokens.TextPrimary : Tokens.TextOnBrand) : Tokens.TextDisabled;
                    break;
                case ButtonKind.Flat:
                    // Tab/ô chọn: chưa chọn = nền thẻ lì, đang chọn = vàng kem; nút phẳng thường (không chọn được) trong suốt.
                    bg = _selected ? Skin.Palette("color.selected", Tokens.BgRaised)
                        : _selectable ? Ui.Lifted : new Color(0, 0, 0, 0);
                    fg = _enabled ? Tokens.TextPrimary : Tokens.TextDisabled;
                    break;
                default:
                    // Nút phụ đang bật (tìm kiếm, công tắc cài đặt): nền vàng kem lì, không mượn màu của nút chính.
                    bg = Kind == ButtonKind.Round ? Tokens.BgPanel
                        : Kind == ButtonKind.Secondary && _selected ? Skin.Palette("color.selected", Tokens.BgRaised) : Tokens.BgRaised;
                    fg = _enabled ? Tokens.TextPrimary : Tokens.TextDisabled;
                    break;
            }
            if (Skinned)
            {
                // Art đã có màu: chỉ nhân tint. Tắt = mờ, chữ vẫn đọc được; nút nguy hiểm dùng art button.danger nếu có, không thì tô đỏ.
                var danger = _danger ? Skin.Sprite("button.danger") : null;
                if (Kind == ButtonKind.Primary && _danger && danger != null) Background.sprite = danger;
                else if (Kind == ButtonKind.Primary) Background.sprite = Skin.Sprite("button.primary");
                bg = Kind == ButtonKind.Flat && !_selectable ? new Color(1, 1, 1, 0)
                    : !(live || _pending) ? new Color(1f, 1f, 1f, 0.5f)
                    : _danger && danger == null ? Tokens.DangerBg
                    : Kind == ButtonKind.Flat && _selected ? Skin.Palette("color.selected", Color.white) : Color.white;
            }
            if (Background != null) Background.color = bg;
            if (Edge != null)
            {
                // Nút khóa nằm phẳng: nhìn là biết chưa bấm được. Nút phẳng trong suốt thì không có chân.
                bool raised = live || _pending;
                Edge.enabled = raised && bg.a > 0.5f;
                Edge.effectColor = _danger ? Color.Lerp(Tokens.DangerBg, Color.black, 0.35f)
                    : Kind == ButtonKind.Primary ? Tokens.ButtonEdge
                    : Color.Lerp(Skinned ? Tokens.BgRaised : bg, Tokens.FrameWoodDark, 0.5f);
                if (Gloss != null) Gloss.enabled = Edge.enabled;
            }
            if (Label != null) Label.color = fg;
            if (IconArt != null) IconArt.color = _enabled ? Color.white : new Color(1, 1, 1, 0.5f);
            if (Outline != null)
            {
                Outline.enabled = !Skinned && (Kind == ButtonKind.Secondary || _selected && Kind != ButtonKind.Flat) || DisplaySettings.HighContrast;
                Outline.color = _selected ? Tokens.BrandPrimary :
                    Kind == ButtonKind.Secondary && !DisplaySettings.HighContrast ? Ui.SoftStroke :
                    _enabled ? Tokens.TextSecondary : Tokens.TextDisabled;
            }
        }

        IEnumerator Spin()
        {
            // Chấm chạy bằng chữ để không cần asset; thay bằng vòng xoay trong atlas ui_core.
            string[] frames = { "•", "••", "•••" };
            int i = 0;
            while (true)
            {
                if (Label != null) Label.text = frames[i++ % frames.Length];
                yield return new WaitForSecondsRealtime(0.12f);
            }
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (_pending || (e != null && e.button != PointerEventData.InputButton.Left)) return;
            Press(0.96f);
        }

        public void OnPointerUp(PointerEventData e) => Press(1f);
        public void OnPointerExit(PointerEventData e) => Press(1f);

        public void OnPointerClick(PointerEventData e)
        {
            if (_pending || (e != null && e.button != PointerEventData.InputButton.Left)) return;
            if (!_enabled)
            {
                Dravio.Core.Audio.Sfx.Play(Dravio.Core.Audio.SfxCue.Denied);
                ShowDisabledReason?.Invoke(_reason);
                return;
            }
            Dravio.Core.Audio.Sfx.Play(Kind == ButtonKind.Primary ? Dravio.Core.Audio.SfxCue.Primary : Dravio.Core.Audio.SfxCue.Tap);
            Clicked?.Invoke();
        }

        /// <summary>Gọi như người chơi chạm (dùng cho test và phím tắt).</summary>
        public void SimulateClick() => OnPointerClick(null);

        void Press(float target)
        {
            if (!isActiveAndEnabled) return;
            if (_pending) { ResetPress(); return; }
            if (DisplaySettings.ReducedMotion)
            {
                // Vẫn thấy nút lún xuống, chỉ bỏ phần co giãn.
                ResetPress();
                Sink(target < 1f ? SinkDepth : 0);
                return;
            }
            Sink(target < 1f ? SinkDepth : 0);
            if (_press != null) StopCoroutine(_press);
            _press = null;
            _press = StartCoroutine(PressAnim(target));
        }

        IEnumerator PressAnim(float target)
        {
            float start = transform.localScale.x;
            float t = 0;
            while (t < Tokens.MotionPress)
            {
                if (DisplaySettings.ReducedMotion)
                {
                    transform.localScale = Vector3.one;
                    _press = null;
                    yield break;
                }
                t += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / Tokens.MotionPress), 2f);
                transform.localScale = Vector3.one * Mathf.Lerp(start, target, k);
                yield return null;
            }
            transform.localScale = Vector3.one * target;
            _press = null;
        }

        const float SinkDepth = 2;
        float _sunk;

        /// <summary>Mặt nút và chữ hạ xuống, chân nổi ngắn lại đúng bấy nhiêu: đáy nút đứng yên như phím bấm.</summary>
        void Sink(float depth)
        {
            float move = depth - _sunk;
            if (move == 0) return;
            _sunk = depth;
            var shift = new Vector2(0, -move);
            if (Background != null) Background.rectTransform.anchoredPosition += shift;
            if (Label != null && Label.transform.parent == transform) Label.rectTransform.anchoredPosition += shift;
            if (Edge != null) Edge.effectDistance = new Vector2(0, depth - Ui.BevelDepth);
        }

        void ResetPress()
        {
            Sink(0);
            if (_press != null) StopCoroutine(_press);
            _press = null;
            transform.localScale = Vector3.one;
        }

        void OnEnable()
        {
            ApplyVisual();
            RefreshLayout();
            if (_pending && _spin == null) _spin = StartCoroutine(Spin());
        }

        void OnDisable()
        {
            ResetPress();
            if (_spin != null) StopCoroutine(_spin);
            _spin = null;
        }
    }
}
