using System;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dravio.UI.Screens
{
    // Each render owns its drag targets. Never complete a drop on a modal,
    // a retired lineup or an identically numbered slot from another screen.
    internal sealed class PveSlotDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        RectTransform _slots, _roster, _ghost;
        Action<int> _drop;
        int _slot, _pointer;

        public void Bind(int slot, Action<int> drop, RectTransform slots, RectTransform roster)
        {
            _slot = slot;
            _drop = drop;
            _slots = slots;
            _roster = roster;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            // Button and drag handler share the same GameObject. Explicitly
            // suppress its click on release even if the drag ends at its origin.
            e.eligibleForClick = false;
            if (_drop == null || _ghost != null || !isActiveAndEnabled) return;
            _pointer = e.pointerId;
            var chip = Ui.Image(_slots, "DraggedSlot", Tokens.BgPanelOpaque, Tokens.RadiusM);
            chip.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
            _ghost = Ui.Place(chip.rectTransform, Ui.Center, Vector2.zero, new Vector2(Tokens.TouchMin, Tokens.TouchMin));
            Ui.Ring(_ghost, "Edge", Tokens.BrandPrimary, Tokens.RadiusM, 2);
            var number = Ui.Text(_ghost, "Slot", (_slot + 1).ToString(), Tokens.TypeHeading,
                Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(number.rectTransform);
            number.raycastTarget = false;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (_ghost == null || e.pointerId != _pointer) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_slots, e.position, e.pressEventCamera, out var point))
                _ghost.localPosition = point;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (_ghost == null || e.pointerId != _pointer) return;
            Cancel();
            var hit = e.pointerCurrentRaycast.gameObject;
            if (!isActiveAndEnabled || hit == null || !hit.activeInHierarchy) return;
            if (hit.transform.IsChildOf(_roster)) { _drop(-1); return; }
            var target = hit.GetComponentInParent<PveSlotDrag>();
            if (target != null && target._slots == _slots && target._slot != _slot && target.isActiveAndEnabled)
                _drop(target._slot);
        }

        void Cancel()
        {
            if (_ghost == null) return;
            _ghost.gameObject.SetActive(false);
            Destroy(_ghost.gameObject);
            _ghost = null;
        }

        void OnDisable() => Cancel();
        void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
        void OnApplicationPause(bool paused) { if (paused) Cancel(); }
    }
}
