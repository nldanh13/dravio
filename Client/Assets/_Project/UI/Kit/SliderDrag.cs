using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Kéo thanh 0–100 (âm lượng): chạm hoặc kéo trên vùng chạm 48 dp quanh thanh, số và phần đầy đổi theo tay,
    /// bám bước 5; thả tay mới báo <see cref="Committed"/> để màn lưu (không dựng lại hàng giữa lúc kéo).
    /// </summary>
    public sealed class SliderDrag : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler,
        IInitializePotentialDragHandler
    {
        public const int Snap = 5;
        public event Action<int> Committed;
        /// <summary>Mỗi lần giá trị đổi khi đang kéo: nghe thử ngay, chưa lưu.</summary>
        public event Action<int> Previewed;

        ProgressBar _bar;
        Text _value;
        RectTransform _track;
        int _current, _start;
        bool _active;

        public int Value => _current;

        public static SliderDrag Attach(ProgressBar bar, Text value, int current, string uxId)
        {
            var track = (RectTransform)bar.transform;
            var hit = Ui.Image(track, "Hit", new Color(0, 0, 0, 0), 0, raycast: true);
            var hrt = hit.rectTransform;
            hrt.anchorMin = new Vector2(0, 0.5f);
            hrt.anchorMax = new Vector2(1, 0.5f);
            hrt.pivot = new Vector2(0.5f, 0.5f);
            hrt.offsetMin = new Vector2(-8, -24);
            hrt.offsetMax = new Vector2(8, 24);
            UxId.Tag(hit.gameObject, uxId);
            var d = hit.gameObject.AddComponent<SliderDrag>();
            d._bar = bar;
            d._value = value;
            d._track = track;
            d._current = d._start = current;
            return d;
        }

        /// <summary>Giá trị 0–100 (bám bước) ứng với tỉ lệ ngang 0–1 trên thanh.</summary>
        public static int ValueAt(float t01) => Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(t01) * 100f / Snap) * Snap, 0, 100);

        public void SetFromScreen(Vector2 screen, Camera cam)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_track, screen, cam, out var local)) return;
            var r = _track.rect;
            Show(ValueAt((local.x - r.xMin) / Mathf.Max(1f, r.width)));
        }

        void Show(int value)
        {
            bool changed = _current != value;
            _current = value;
            if (changed) Previewed?.Invoke(value);
            _bar.Set(value / 100f);
            if (_value != null) _value.text = value.ToString();
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false; // không để cuộn danh sách nuốt cú kéo

        public void OnPointerDown(PointerEventData e)
        {
            _active = true;
            SetFromScreen(e.position, e.pressEventCamera);
        }

        public void OnDrag(PointerEventData e)
        {
            if (_active) SetFromScreen(e.position, e.pressEventCamera);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!_active) return;
            _active = false;
            Commit();
        }

        // Màn đóng giữa lúc kéo: trả về giá trị đã lưu, không để bản nghe thử lơ lửng.
        void OnDisable()
        {
            if (!_active) return;
            _active = false;
            if (_current == _start) return;
            _current = _start;
            Previewed?.Invoke(_start);
        }

        /// <summary>Lưu giá trị đang hiện (thả tay); bỏ qua nếu không đổi.</summary>
        public void Commit()
        {
            if (_current == _start) return;
            _start = _current;
            Committed?.Invoke(_current);
        }

        /// <summary>Cho test: đặt như kéo tới tỉ lệ t rồi thả.</summary>
        public void SimulateDrag(float t01)
        {
            Show(ValueAt(t01));
            Commit();
        }
    }
}
