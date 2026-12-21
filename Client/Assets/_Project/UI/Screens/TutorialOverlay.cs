using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// S08 lớp phủ hướng dẫn (C-24, UX08 A6): nền mờ 60% có một lỗ sáng quanh đích, bàn tay chỉ, câu ≤ 60 ký tự gần đích.
    /// Chạm trong lỗ gửi lệnh của bước; chạm ngoài lỗ thì bàn tay rung, không âm lỗi. Không có "Bỏ qua hướng dẫn";
    /// cảnh cập đảo có "Bỏ qua" sau 3 giây. Bước kế lấy theo cờ máy chủ nên mở lại app tiếp tục đúng chỗ.
    /// Nằm dưới hộp thoại L4, trên màn L3.
    /// </summary>
    public sealed class TutorialOverlay : MonoBehaviour
    {
        const float Hole = 112;

        GameContext _ctx;
        RectTransform _root;
        readonly Image[] _scrim = new Image[4];
        Image _spot;
        RectTransform _countChip;
        Button _hit;
        RectTransform _hand;
        RectTransform _bubble;
        Text _bubbleText;
        Text _count;
        UiButton _skip;
        float _introStart = -1, _shake, _sentAt = -10;
        string _focused;
        TutorialStepVM _vm;
        // Nền mờ phủ kín màn mà không có đích để chạm là trạng thái "ảnh vẫn động nhưng bấm không ăn".
        readonly Dravio.Core.InputBlockWatchdog _watchdog = new Dravio.Core.InputBlockWatchdog();

        public static TutorialOverlay Create(RectTransform layer, GameContext ctx)
        {
            var host = Ui.Node("Tutorial", layer);
            host.SetAsFirstSibling();
            Ui.Stretch(host);
            var o = host.gameObject.AddComponent<TutorialOverlay>();
            o._ctx = ctx;
            o._root = host;
            UxId.Tag(host.gameObject, "tutorial");
            for (int i = 0; i < 4; i++)
            {
                var img = Ui.Image(host, "Scrim" + i, Tokens.BgScrim, 0, raycast: true);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
                img.rectTransform.pivot = Vector2.zero;
                var b = img.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => o._shake = 0.4f);
                o._scrim[i] = img;
            }
            UxId.Tag(o._scrim[0].gameObject, "tut.scrim");

            // Bốn tấm nền chừa một ô vuông; tấm này che bốn góc để vùng sáng tròn khớp với vòng.
            o._spot = Ui.Image(host, "Spot", Tokens.BgScrim);
            o._spot.sprite = SpriteFactory.CircleHole();
            o._spot.type = Image.Type.Simple;
            o._spot.raycastTarget = false;
            o._spot.rectTransform.anchorMin = o._spot.rectTransform.anchorMax = Vector2.zero;

            var hit = Ui.Image(host, "Hole", new Color(1, 1, 1, 0), Tokens.RadiusPill, raycast: true);
            hit.rectTransform.anchorMin = hit.rectTransform.anchorMax = Vector2.zero;
            hit.rectTransform.sizeDelta = new Vector2(Hole, Hole);
            var ring = Ui.Ring(hit.rectTransform, "Ring", Tokens.BrandPrimary, Hole / 2, 3);
            Ui.Stretch(ring.rectTransform);
            ring.raycastTarget = false;
            o._hit = hit.gameObject.AddComponent<Button>();
            o._hit.transition = Selectable.Transition.None;
            o._hit.onClick.AddListener(o.Send);
            UxId.Tag(hit.gameObject, "tut.hole");
            // Số giây chờ nằm trong viên tròn ở đáy vòng, không đè lên đích.
            var chip = Ui.Image(hit.rectTransform, "CountChip", Tokens.BgPanelOpaque, 16);
            chip.raycastTarget = false;
            o._countChip = Ui.Place(chip.rectTransform, Ui.BottomCenter, new Vector2(0, -16), new Vector2(32, 32));
            o._count = Ui.Text(o._countChip, "Count", "", Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(o._count.rectTransform);

            // Bàn tay giữ chỗ khi skin chưa có art: ngón tròn vàng + cổ tay, nhịp lên xuống.
            o._hand = Ui.Node("Hand", host);
            o._hand.anchorMin = o._hand.anchorMax = Vector2.zero;
            o._hand.sizeDelta = new Vector2(48, 96);
            var tip = Ui.Image(o._hand, "Tip", Tokens.BrandPrimary, Tokens.RadiusPill);
            Ui.Place(tip.rectTransform, Ui.TopCenter, Vector2.zero, new Vector2(28, 28));
            var palm = Ui.Image(o._hand, "Palm", Tokens.BrandPrimary, Tokens.RadiusM);
            Ui.Place(palm.rectTransform, Ui.TopCenter, new Vector2(0, -22), new Vector2(44, 56));
            tip.raycastTarget = palm.raycastTarget = false;
            UxId.Tag(o._hand.gameObject, "tut.hand");
            var handArt = Ui.Image(o._hand, "Art", Color.white);
            handArt.raycastTarget = false;
            Ui.Place(handArt.rectTransform, Ui.TopCenter, new Vector2(0, 24), new Vector2(72, 72));
            bool hasHand = Skin.Apply(handArt, "icon.tut.hand");
            handArt.gameObject.SetActive(hasHand);
            tip.gameObject.SetActive(!hasHand);
            palm.gameObject.SetActive(!hasHand);

            var bubble = Ui.Panel(host, "Bubble", Tokens.RadiusM, raycast: false);
            o._bubble = bubble.rectTransform;
            o._bubble.anchorMin = o._bubble.anchorMax = Vector2.zero;
            o._bubble.sizeDelta = new Vector2(300, 64);
            UxId.Tag(bubble.gameObject, "tut.bubble");
            o._bubbleText = Ui.Text(o._bubble, "Text", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleCenter, true);
            Ui.Stretch(o._bubbleText.rectTransform, 12, 12, 6, 6);

            var safe = Ui.Node("Safe", host);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            o._skip = Ui.Button(safe, ButtonKind.Secondary, Loc.Get("ui.tut.skip"), "tut.skip_intro", new Vector2(96, 48));
            Ui.Place((RectTransform)o._skip.transform, Ui.TopRight, new Vector2(-Tokens.HudMargin, -Tokens.HudMargin), new Vector2(96, 48));
            o._skip.Clicked += () => o.Send("mode=skip");
            o.Hide();
            return o;
        }

        void Hide()
        {
            foreach (var s in _scrim) s.gameObject.SetActive(false);
            _spot.gameObject.SetActive(false);
            _hit.gameObject.SetActive(false);
            _hand.gameObject.SetActive(false);
            _bubble.gameObject.SetActive(false);
            _skip.gameObject.SetActive(false);
        }

        void Update()
        {
            if (_ctx == null) return;
            var world = _ctx.Root.World;
            if (world != null) world.SetBush(_ctx.State.TutorialBush);
            long introElapsed = _introStart < 0 ? 0 : (long)(Time.unscaledTime - _introStart);
            _vm = TutorialPresenter.Current(_ctx.State, _ctx.Now, introElapsed, Loc.Current, _ctx.Rules);
            if (_vm == null || _ctx.Root.CurrentDialog != null || _ctx.Root.SystemShown != null ||
                (_ctx.Campaign && _ctx.Root.Booting))
            {
                Hide();
                return;
            }
            if (_vm.Def.Id == "TUT_002" && _introStart < 0) _introStart = Time.unscaledTime;
            if (_vm.AutoSend) Send();

            if (_vm.Anchor == TutorialAnchor.Screen)
            {
                Hide();
                if (_ctx.Root.StackDepth == 0) _ctx.Root.Open(_vm.AnchorId);
                return;
            }
            _skip.gameObject.SetActive(_vm.Def.Id == "TUT_002" && introElapsed >= TutorialPresenter.IntroSkipAfterSeconds);
            if (_skip.gameObject.activeSelf && _skip.Label.text != Loc.Get("ui.tut.skip")) _skip.SetLabel(Loc.Get("ui.tut.skip"));
            if (!_vm.Scrim)
            {
                foreach (var s in _scrim) s.gameObject.SetActive(false);
                _spot.gameObject.SetActive(false);
                _hit.gameObject.SetActive(false);
                _hand.gameObject.SetActive(false);
                _bubble.gameObject.SetActive(false);
                return;
            }

            Vector2? hole = AnchorPoint(world);
            // Đích không tìm thấy (công trình chưa dựng, rồng ngoài khung, lỗi giữa chừng): nền phủ kín, không có lỗ.
            // Quá 8 giây thì nhả cảm ứng để người chơi tự đi tiếp; bước vẫn giữ trên máy chủ, đích xuất hiện lại thì lớp phủ quay lại.
            bool stranded = _vm.Anchor != TutorialAnchor.None && hole == null;
            if (_watchdog.Observe(stranded, Time.unscaledTime, _vm.Def.Id + "/" + _vm.AnchorId))
                Debug.LogWarning("[Dravio] input-watchdog: tutorial " + _vm.Def.Id + " had no target for " +
                    _watchdog.LimitSeconds + "s; touch released");
            if (_watchdog.Released)
            {
                Hide();
                return;
            }
            Layout(hole);
        }

        /// <summary>Điểm neo trong tọa độ của lớp phủ; null = không có đích (chạm đâu cũng được, như bước Tự do).</summary>
        Vector2? AnchorPoint(Dravio.UI.World.IslandWorld world)
        {
            Vector3? wp = null;
            string focusKey = _vm.Def.Id + _vm.AnchorId;
            switch (_vm.Anchor)
            {
                case TutorialAnchor.Cell:
                    wp = new Vector3(_vm.CellX + _vm.CellSize / 2f, 0, _vm.CellY + _vm.CellSize / 2f);
                    break;
                case TutorialAnchor.Building:
                    if (_vm.AnchorId != null && world != null) wp = world.CenterOf(_vm.AnchorId);
                    break;
                case TutorialAnchor.Dragon:
                    if (_vm.AnchorId != null && world != null)
                    {
                        if (_focused != focusKey) { world.FocusDragon(_vm.AnchorId); _focused = focusKey; }
                        var ds = world.DragonScreen(_vm.AnchorId);
                        return ds.HasValue ? ToLocal(ds.Value) : (Vector2?)null;
                    }
                    break;
            }
            if (wp == null || world == null) return null;
            if (_focused != focusKey) { world.FocusPoint(wp.Value); _focused = focusKey; }
            var sp = world.Camera.Cam.WorldToScreenPoint(wp.Value);
            return sp.z > 0 ? ToLocal(sp) : (Vector2?)null;
        }

        Vector2 ToLocal(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out var local);
            return local + _root.rect.size / 2f; // gốc ở góc dưới trái
        }

        void Layout(Vector2? hole)
        {
            var size = _root.rect.size;
            bool free = _vm.Anchor == TutorialAnchor.None;
            _hit.gameObject.SetActive(_vm.Tappable || _vm.SecondsLeft >= 0);
            _hit.interactable = _vm.Tappable;
            _count.text = _vm.SecondsLeft >= 0 ? _vm.SecondsLeft.ToString() : "";
            _countChip.gameObject.SetActive(_count.text.Length > 0 && !free && hole != null);
            _spot.gameObject.SetActive(!free && hole != null);
            if (free || hole == null)
            {
                // Không có đích cụ thể: lỗ phủ cả màn, chạm đâu cũng được (bước Tự do); đích ngoài khung: chỉ nền.
                SetRect(_scrim[0], Vector2.zero, size);
                for (int i = 1; i < 4; i++) _scrim[i].gameObject.SetActive(false);
                _scrim[0].gameObject.SetActive(!free);
                var hrt = (RectTransform)_hit.transform;
                hrt.pivot = Vector2.zero;
                hrt.anchoredPosition = Vector2.zero;
                hrt.sizeDelta = size;
                _hit.gameObject.SetActive(free);
                _hand.gameObject.SetActive(false);
                PlaceBubble(new Vector2(size.x / 2, size.y / 2 + 40), size);
                return;
            }
            var c = hole.Value;
            float h = Hole / 2;
            float x0 = Mathf.Clamp(c.x - h, 0, size.x), x1 = Mathf.Clamp(c.x + h, 0, size.x);
            float y0 = Mathf.Clamp(c.y - h, 0, size.y), y1 = Mathf.Clamp(c.y + h, 0, size.y);
            SetRect(_scrim[0], new Vector2(0, 0), new Vector2(size.x, y0));                 // dưới
            SetRect(_scrim[1], new Vector2(0, y1), new Vector2(size.x, size.y - y1));       // trên
            SetRect(_scrim[2], new Vector2(0, y0), new Vector2(x0, y1 - y0));               // trái
            SetRect(_scrim[3], new Vector2(x1, y0), new Vector2(size.x - x1, y1 - y0));     // phải
            _spot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _spot.rectTransform.anchoredPosition = c;
            _spot.rectTransform.sizeDelta = new Vector2(Hole, Hole);
            var rt = (RectTransform)_hit.transform;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = c;
            rt.sizeDelta = new Vector2(Hole, Hole);

            _hand.gameObject.SetActive(_vm.Tappable);
            float bob = DisplaySettings.ReducedMotion ? 0 : Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 10f;
            float shake = _shake > 0 ? Mathf.Sin(Time.unscaledTime * 60f) * 8f : 0;
            _shake = Mathf.Max(0, _shake - Time.unscaledDeltaTime);
            _hand.anchoredPosition = c + new Vector2(h * 0.6f + shake, -h - 8 - bob);
            PlaceBubble(c.y + h + 80 < size.y ? new Vector2(c.x, c.y + h + 44) : new Vector2(c.x, c.y - h - 44), size);
        }

        void PlaceBubble(Vector2 at, Vector2 size)
        {
            bool show = !string.IsNullOrEmpty(_vm.BubbleText);
            _bubble.gameObject.SetActive(show);
            if (!show) return;
            _bubbleText.text = _vm.BubbleText;
            var s = _bubble.sizeDelta;
            _bubble.pivot = new Vector2(0.5f, 0.5f);
            _bubble.anchoredPosition = new Vector2(Mathf.Clamp(at.x, s.x / 2 + 8, size.x - s.x / 2 - 8), Mathf.Clamp(at.y, s.y / 2 + 8, size.y - s.y / 2 - 8));
        }

        static void SetRect(Image img, Vector2 pos, Vector2 size)
        {
            img.gameObject.SetActive(size.x > 0 && size.y > 0);
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = size;
        }

        void Send() => Send(null);

        /// <summary>Gửi lệnh của bước; khóa chờ biên nhận (cùng khóa "tutorial" thì không gửi lần hai).</summary>
        void Send(string payloadOverride)
        {
            if (_vm == null || _vm.Endpoint == null) return;
            if (Time.unscaledTime - _sentAt < 1f) return; // lệnh lỗi thì không dồn gửi mỗi khung hình
            _sentAt = Time.unscaledTime;
            _ctx.Bus.Send(_vm.Endpoint, _vm.TargetId, "tutorial", null, payloadOverride ?? _vm.Payload);
        }
    }
}
