using Dravio.Core;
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
        const float Hole = 112, BubbleWidth = 300, BubbleMin = 48;
        /// <summary>Đích trôi khỏi vùng nhìn thấy: chờ chừng này rồi đưa camera về lại, không giật liên tục.</summary>
        const float RefocusSeconds = 1.5f;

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
        float _focusedAt;
        TutorialStepVM _vm;
        // Mô tả bước chỉ phụ thuộc trạng thái đảo và giây hiện tại: dựng lại khi một trong các mốc này đổi, không phải mỗi khung.
        Dravio.Domain.State.IslandState _vmState;
        TutorialStepDef _vmDef;
        long _vmNow, _vmIntro;
        Lang _vmLang;
        string _stepKey;
        long _shownSeconds = -1;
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
            o._hit.onClick.AddListener(() =>
            {
                Dravio.Core.Audio.Sfx.Play(Dravio.Core.Audio.SfxCue.Primary);
                o.Send();
            });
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

        /// <summary>Dựng lại theo cỡ chữ, tương phản và ngôn ngữ mới; giữ mốc cảnh cập đảo.</summary>
        public TutorialOverlay Recreate(RectTransform layer)
        {
            var next = Create(layer, _ctx);
            next._introStart = _introStart;
            next._sentAt = _sentAt;
            gameObject.SetActive(false);
            Destroy(gameObject);
            return next;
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
            ReadStep(introElapsed);
            if (_vm == null || _ctx.Root.CurrentDialog != null || _ctx.Root.SystemShown != null ||
                (_ctx.Campaign && _ctx.Root.Booting))
            {
                _watchdog.Observe(false, 0, null); // Hộp thoại tự nhận chạm; đếm lại từ đầu khi nó đóng.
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
            // Một màn L3 đang che đảo thì đích nằm dưới màn đó: không phủ để người chơi còn đóng được màn.
            if (_vm.Scrim && _ctx.Root.StackDepth > 0)
            {
                _watchdog.Observe(false, 0, null);
                Hide();
                return;
            }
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
            var safe = SafeBox();
            // Đích ngoài khung hoặc sát mép (tai thỏ, thanh cử chỉ) coi như chưa có; đưa camera về lại đích.
            if (hole.HasValue && !CoachLayout.Reachable(safe, hole.Value.x, hole.Value.y))
            {
                hole = null;
                // Đã nhả cảm ứng thì camera thuộc về người chơi, không kéo về nữa.
                if (!_watchdog.Released && Time.unscaledTime - _focusedAt > RefocusSeconds) _focused = null;
            }
            // Đích không tìm thấy (công trình chưa dựng, rồng ngoài khung, lỗi giữa chừng): nền phủ kín, không có lỗ.
            // Quá 8 giây thì nhả cảm ứng để người chơi tự đi tiếp; bước vẫn giữ trên máy chủ, đích xuất hiện lại thì lớp phủ quay lại.
            bool stranded = _vm.Anchor != TutorialAnchor.None && hole == null;
            if (_watchdog.Observe(stranded, Time.unscaledTime, _stepKey))
                Debug.LogWarning("[Dravio] input-watchdog: tutorial " + _vm.Def.Id + " had no target for " +
                    _watchdog.LimitSeconds + "s; touch released");
            if (_watchdog.Released)
            {
                Hide();
                return;
            }
            // Panel L2 mở sẵn sẽ nằm giữa vùng sáng và đích; đích đã sẵn sàng thì đóng panel.
            if (hole.HasValue && _ctx.Root.OpenPanelId != null) _ctx.Root.ClosePanel();
            Layout(hole, safe);
        }

        void ReadStep(long introElapsed)
        {
            var state = _ctx.State;
            var def = TutorialPresenter.CurrentDef(state);
            long now = _ctx.Now;
            if (state == _vmState && def == _vmDef && now == _vmNow && introElapsed == _vmIntro && Loc.Current == _vmLang) return;
            _vmState = state;
            _vmDef = def;
            _vmNow = now;
            _vmIntro = introElapsed;
            _vmLang = Loc.Current;
            string anchor = _vm?.AnchorId;
            var shown = _vm?.Def;
            _vm = TutorialPresenter.Current(state, now, introElapsed, Loc.Current, _ctx.Rules);
            if (_vm != null && (_stepKey == null || shown != _vm.Def || anchor != _vm.AnchorId)) _stepKey = _vm.Def.Id + "/" + _vm.AnchorId;
        }

        CoachLayout.Box SafeBox()
        {
            var area = Screen.safeArea;
            Vector2 a = ToLocal(area.min), b = ToLocal(area.max);
            return new CoachLayout.Box(a.x, a.y, b.x, b.y);
        }

        /// <summary>Điểm neo trong tọa độ của lớp phủ; null = không có đích (chạm đâu cũng được, như bước Tự do).</summary>
        Vector2? AnchorPoint(Dravio.UI.World.IslandWorld world)
        {
            Vector3? wp = null;
            string focusKey = _stepKey;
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
                        if (_focused != focusKey) { world.FocusDragon(_vm.AnchorId); Focused(focusKey); }
                        var ds = world.DragonScreen(_vm.AnchorId);
                        return ds.HasValue ? ToLocal(ds.Value) : (Vector2?)null;
                    }
                    break;
            }
            if (wp == null || world == null) return null;
            if (_focused != focusKey) { world.FocusPoint(wp.Value); Focused(focusKey); }
            var sp = world.Camera.Cam.WorldToScreenPoint(wp.Value);
            return sp.z > 0 ? ToLocal(sp) : (Vector2?)null;
        }

        void Focused(string key)
        {
            _focused = key;
            _focusedAt = Time.unscaledTime;
        }

        Vector2 ToLocal(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out var local);
            return local + _root.rect.size / 2f; // gốc ở góc dưới trái
        }

        void Layout(Vector2? hole, CoachLayout.Box safe)
        {
            var size = _root.rect.size;
            bool free = _vm.Anchor == TutorialAnchor.None;
            _hit.gameObject.SetActive(_vm.Tappable || _vm.SecondsLeft >= 0);
            _hit.interactable = _vm.Tappable;
            if (_vm.SecondsLeft != _shownSeconds)
            {
                _shownSeconds = _vm.SecondsLeft;
                _count.text = _shownSeconds >= 0 ? _shownSeconds.ToString() : "";
            }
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
                if (MeasureBubble(out float freeHeight))
                    PlaceBubble(CoachLayout.Box.Around(safe.CenterX, safe.CenterY + 40, BubbleWidth, freeHeight));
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
            bool words = MeasureBubble(out float height);
            var place = CoachLayout.Place(safe, c.x, c.y, Hole, BubbleWidth, height);
            // Đích sát đáy: bàn tay lật lên trên và chỉ xuống, không rơi ra ngoài màn.
            float side = place.HandAbove ? 1 : -1;
            _hand.localRotation = Quaternion.Euler(0, 0, place.HandAbove ? 180 : 0);
            _hand.anchoredPosition = c + new Vector2(h * CoachLayout.HandShift + shake, side * (h + 8 + bob));
            if (words) PlaceBubble(place.Bubble);
        }

        /// <summary>Cao theo chữ thật (dài +40%, phóng 200%); false khi bước không có câu.</summary>
        bool MeasureBubble(out float height)
        {
            height = BubbleMin;
            bool show = !string.IsNullOrEmpty(_vm.BubbleText);
            _bubble.gameObject.SetActive(show);
            if (!show) return false;
            if (_bubbleText.text != _vm.BubbleText) _bubbleText.text = _vm.BubbleText;
            height = Mathf.Max(BubbleMin, Ui.TextHeight(_bubbleText, BubbleWidth - 24) + 16);
            return true;
        }

        void PlaceBubble(CoachLayout.Box box)
        {
            _bubble.pivot = new Vector2(0.5f, 0.5f);
            _bubble.sizeDelta = new Vector2(box.Width, box.Height);
            _bubble.anchoredPosition = new Vector2(box.CenterX, box.CenterY);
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
