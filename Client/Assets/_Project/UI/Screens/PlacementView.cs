using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Chế độ đặt công trình (S24 §2, H03 §7, UX08 B7) đè lên đảo: HUD ẩn, thẻ thông tin cuộn trên giữa, khối bóng
    /// trên lưới đi theo ngón tay (lệch lên 48 dp để ngón không che), chip lý do trên khối, thanh dưới phải
    /// Xoay · Hủy · Đặt. Đặt gửi <c>UI_building_build</c> (def_id, x, y, rotation); không hợp lệ thì không gửi gì.
    /// Deeplink: <c>placement?type=BLD_xxx</c>.
    /// </summary>
    public sealed class PlacementView : ViewBase
    {
        const float FingerOffsetDp = 48f;

        IslandWorld _world;
        string _type;
        int _x, _y, _rotation;
        int _footprint;
        bool _ownsPlacement;

        Text _name, _cost, _time, _hint, _reason;
        RectTransform _reasonChip;
        Image _reasonBg;
        UiButton _confirm;
        PlacementVM _vm;
        RectTransform _rect;

        protected override void Build()
        {
            _rect = (RectTransform)transform;
            _world = Ctx.Root.World;
            _type = Link.Arg("type");
            var def = Ctx.Rules.Buildings.Get(_type);
            if (def == null || _world == null)
            {
                Ctx.Root.ClosePanel();
                return;
            }
            _footprint = def.Footprint;

            // Vị trí đầu: ô trống hợp lệ gần tâm màn nhất (S24 §2.2).
            var cam = _world.Camera;
            int cx = 32, cy = 32;
            if (cam.Ground(new Vector2(Screen.width / 2f, Screen.height / 2f), out var g))
            {
                cx = Mathf.FloorToInt(g.x - _footprint / 2f);
                cy = Mathf.FloorToInt(g.z - _footprint / 2f);
            }
            if (!CatalogPresenter.NearestFree(Ctx.State, Ctx.Rules.Buildings, _footprint, cx, cy, out _x, out _y))
            {
                _x = cx;
                _y = cy;
            }
            cam.MoveTo(new Vector3(_x + _footprint / 2f, 0, _y + _footprint / 2f), Mathf.Min(cam.Distance, IslandCamera.MidDistance));
            cam.PointerOverride = OnPointer;
            _ownsPlacement = true;
            _world.SetGridEmphasis(true);

            BuildInfoCard();
            BuildBar();
            BuildReasonChip();
        }

        // ClosePanel vô hiệu hóa ngay, còn Destroy chạy cuối frame. Dọn ngay để panel mới
        // dựng trong cùng frame không bị callback của panel cũ xóa mất điều khiển camera.
        void OnDisable()
        {
            if (!_ownsPlacement) return;
            _ownsPlacement = false;
            if (_world == null) return;
            if (_world.Camera != null) _world.Camera.PointerOverride = null;
            _world.HideGhost();
            _world.SetGridEmphasis(false);
        }

        void BuildInfoCard()
        {
            var card = Ui.Panel(_rect, "Info", Tokens.RadiusM);
            _info = card.rectTransform;
            Ui.Place(card.rectTransform, Ui.TopCenter, new Vector2(0, -Tokens.HudMargin), new Vector2(360, 96));
            UxId.Tag(card.gameObject, "place.info");
            var area = Ui.Node("Details", card.rectTransform);
            Ui.Stretch(area, 16, 16, 10, 10);
            _infoContent = Ui.ScrollV(area, Tokens.Space1, out _);
            _name = Ui.Text(_infoContent, "Name", "", Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
            Ui.Size(_name, null, 26);
            _cost = Ui.Text(_infoContent, "Cost", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            Ui.Size(_cost, null, 22);
            _time = Ui.Text(_infoContent, "Time", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            Ui.Size(_time, null, 18);
            _hint = Ui.Text(_infoContent, "Hint", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperRight, true);
            Ui.Size(_hint, null, 18);
        }

        void BuildBar()
        {
            var bar = _bar = Ui.Node("Bar", _rect);
            Ui.Place(bar, Ui.BottomRight, new Vector2(-Tokens.HudMargin, Tokens.HudMargin), new Vector2(10, Tokens.TouchPrimary));
            Ui.WrapRow(bar, Tokens.TouchGap);

            var rotate = Ui.Button(bar, ButtonKind.Secondary, Loc.Get("ui.place.rotate"), "place.rotate");
            Ui.FitWidth(rotate, 96);
            rotate.Clicked += () =>
            {
                _rotation = (_rotation + 90) % 360;
                Refresh();
            };
            var cancel = Ui.Button(bar, ButtonKind.Secondary, Loc.Get("ui.btn.cancel"), "place.cancel");
            Ui.FitWidth(cancel, 96);
            cancel.Clicked += Ctx.Root.ClosePanel;
            _confirm = Ui.Button(bar, ButtonKind.Primary, Loc.Get("ui.place.confirm"), "place.confirm");
            Ui.FitWidth(_confirm, 160);
            _confirm.Clicked += Confirm;
        }

        void BuildReasonChip()
        {
            _reasonBg = Ui.Image(_rect, "Reason", Tokens.BgPanelOpaque, 20);
            _reasonChip = _reasonBg.rectTransform;
            _reasonChip.anchorMin = _reasonChip.anchorMax = new Vector2(0.5f, 0.5f);
            _reasonChip.pivot = new Vector2(0.5f, 0f);
            _reasonChip.sizeDelta = new Vector2(10, 40);
            UxId.Tag(_reasonBg.gameObject, "place.reason");
            _reason = Ui.Text(_reasonChip, "Text", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            Ui.Stretch(_reason.rectTransform, 14, 14, 6, 6);
        }

        /// <summary>Ngón tay trên cảnh: khối đi theo, lệch lên 48 dp, bắt theo ô (S24 §2.3).</summary>
        void OnPointer(Vector2 screen)
        {
            if (_world == null) return;
            float dp = Screen.height / Tokens.CanvasDp.y;
            if (!_world.Camera.Ground(screen + new Vector2(0, FingerOffsetDp * dp), out var p)) return;
            int x = Mathf.RoundToInt(p.x - _footprint / 2f);
            int y = Mathf.RoundToInt(p.z - _footprint / 2f);
            if (x == _x && y == _y) return;
            _x = x;
            _y = y;
            Refresh();
        }

        public override void Tick() { }

        public override void Refresh()
        {
            if (_world == null || _name == null) return;
            _vm = CatalogPresenter.Placement(Ctx.State, Ctx.Rules.Buildings, _type, _x, _y, Loc.Current);
            if (_vm == null) return;
            _name.text = _vm.NameText;
            var sb = new System.Text.StringBuilder();
            foreach (var c in _vm.Cost)
            {
                if (sb.Length > 0) sb.Append("   ");
                sb.Append(c.NameText).Append(' ').Append(c.NeedText);
                if (c.IsShort) sb.Append(" ×");
            }
            _cost.text = sb.Length > 0 ? sb.ToString() : Loc.Get("ui.catalog.free");
            _cost.color = _vm.Cost.Exists(c => c.IsShort) ? Tokens.DangerText : Tokens.TextPrimary;
            _time.text = _vm.TimeText;
            _hint.text = _vm.HintText;

            _reason.text = _vm.ReasonText;
            _reason.color = _vm.Valid ? Tokens.SuccessText : Tokens.DangerText;

            ActionBinder.Apply(_confirm, _vm.Confirm);
            Ui.FitWidth(_confirm, 160);
            Layout();
            _world.ShowGhost(_footprint, _x, _y, _rotation, _vm.Valid, 2f, _type);
            LateUpdate();
        }

        void LateUpdate()
        {
            if (_world == null || _reasonChip == null) return;
            if (_rect.rect.size != _layoutSize) Layout();
            var top = _world.GhostTop;
            if (!top.HasValue) return;
            var sp = _world.Camera.Cam.WorldToScreenPoint(top.Value);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, sp, null, out var local);
            float halfWidth = _reasonChip.rect.width * .5f;
            var bounds = _rect.rect;
            local.x = Mathf.Clamp(local.x, bounds.xMin + Tokens.HudMargin + halfWidth, bounds.xMax - Tokens.HudMargin - halfWidth);
            float bottom = bounds.yMin + Tokens.HudMargin + _bar.rect.height + Tokens.Space2;
            float topEdge = bounds.yMax - Tokens.HudMargin - _info.rect.height - Tokens.Space2;
            if (topEdge - bottom >= _reasonChip.rect.height)
                local.y = Mathf.Clamp(local.y, bottom, topEdge - _reasonChip.rect.height);
            _reasonChip.anchoredPosition = local;
        }

        RectTransform _info, _infoContent, _bar;
        Vector2 _layoutSize;

        void Layout()
        {
            if (_info == null || _bar == null || _reasonChip == null) return;
            _layoutSize = _rect.rect.size;
            float width = _rect.rect.width > 0 ? _rect.rect.width : Tokens.CanvasDp.x;
            float height = _rect.rect.height > 0 ? _rect.rect.height : Tokens.CanvasDp.y;
            float availableWidth = Mathf.Max(1, width - 2 * Tokens.HudMargin);
            float actionWidth = 0;
            foreach (var button in _bar.GetComponentsInChildren<UiButton>(false))
                actionWidth += Mathf.Max(Tokens.TouchMin, LayoutUtility.GetPreferredWidth((RectTransform)button.transform)) + Tokens.TouchGap;
            actionWidth = Mathf.Min(availableWidth, Mathf.Max(Tokens.TouchMin, actionWidth - Tokens.TouchGap));
            Ui.Place(_bar, Ui.BottomRight, new Vector2(-Tokens.HudMargin, Tokens.HudMargin), new Vector2(actionWidth, Tokens.TouchPrimary));
            LayoutRebuilder.ForceRebuildLayoutImmediate(_bar);
            float actionHeight = Mathf.Max(Tokens.TouchPrimary, LayoutUtility.GetPreferredHeight(_bar));
            _bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, actionHeight);

            float cardWidth = Mathf.Min(360, availableWidth);
            _info.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, cardWidth);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_infoContent);
            float contentHeight = LayoutUtility.GetPreferredHeight(_infoContent) + 20;
            float cardHeight = Mathf.Min(Mathf.Max(96, contentHeight), Mathf.Max(96, height * .45f));
            Ui.Place(_info, Ui.TopCenter, new Vector2(0, -Tokens.HudMargin), new Vector2(cardWidth, cardHeight));
            float reasonWidth = Mathf.Min(availableWidth, _reason.preferredWidth + 28);
            _reasonChip.sizeDelta = new Vector2(reasonWidth, Ui.TextHeight(_reason, reasonWidth - 28, 28) + 12);
        }

        void Confirm()
        {
            if (_vm == null || !_vm.Valid) return;
            string type = _type, name = _vm.NameText;
            Ctx.Bus.Send(CatalogPresenter.BuildEndpoint, type, _vm.Confirm.PendingKey, r =>
            {
                if (!r.Accepted) return; // CELL_OCCUPIED, INSUFFICIENT…: ở lại chế độ đặt, toast lỗi đã hiện.
                Ctx.Root.Toast(Loc.Format("ui.toast.build_started", ("building", name)), ToastKind.Success);
                if (Ctx.Root.OpenPanelId == "placement") Ctx.Root.ClosePanel();
            }, CatalogPresenter.BuildPayload(type, _x, _y, _rotation));
        }
    }
}
