using System.Collections.Generic;
using System.Globalization;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using Dravio.Core.Network;
using Dravio.UI.World;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// S42 <c>battle_replay</c> (W14, UX08 D3, H05 §3): phát lại nhật ký trận đã tính ở máy chủ, 10 bước/giây.
    /// Trên giữa: đồng hồ trận + thanh máu địch; trên phải: 1× · 2× · 4× (48) và Bỏ qua (64); dưới: 5 thẻ rồng (máu, gục ✕).
    /// Số nổi: sát thương trắng, chí mạng vàng to + "Chí mạng", hồi máu xanh "+", khắc chế kèm chữ. Không có nút tác động trận.
    /// Back = Bỏ qua. Khi xem từ lịch sử, quay lại trận đã chọn mà không mở hộp nhận thưởng.
    /// </summary>
    public sealed class BattleReplayScreen : ViewBase
    {
        const float CardW = 136, CardH = 88;

        RectTransform _safe, _field, _cardRow;
        RectTransform _stats, _controls, _cardsArea;
        UiButton _skip, _pause;
        Vector2 _layoutSize;
        Text _timer, _enemyName;
        ProgressBar _enemyHp;
        readonly UiButton[] _speed = new UiButton[3];
        readonly List<(RectTransform rt, ProgressBar hp, Text name, Image cross, string id)> _cards =
            new List<(RectTransform, ProgressBar, Text, Image, string)>();
        /// <summary>Số nhãn nổi tối đa cùng lúc. Tạo đủ khi mở màn rồi dùng lại, không Instantiate/Destroy giữa trận.</summary>
        const int MaxFloats = 24;
        sealed class FloatLabel
        {
            public RectTransform Rt;
            public Text Text;
            public float Born;
            public int Target;
        }
        // Đang bay, cũ trước mới sau; và các nhãn đang rảnh.
        readonly List<FloatLabel> _floats = new List<FloatLabel>(MaxFloats);
        readonly Stack<FloatLabel> _idleFloats = new Stack<FloatLabel>(MaxFloats);
        BattleOutcome _outcome;
        readonly ReplayFrameVM _frame = new ReplayFrameVM();
        int _timerLength = -1, _enemyLength = -1;
        float _tick, _floatClock, _hold;
        int _shown = -1;
        bool _done, _paused, _archived, _seeking;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
        long _record;
        IslandBattleArena _arena;
        IslandBattleAudio _audio;
        BattleReplayPlayback _playback;
        readonly List<BattleReplayV1.Event> _events = new List<BattleReplayV1.Event>(64);
#endif

        protected override void Build()
        {
            // A missing, summary-only or expired record must never fall back to the
            // live receipt. Leave LastBattle untouched, even on a UI rebuild.
            bool fromFlight = Link.Args.ContainsKey("flight");
            bool fromStorm = Link.Args.ContainsKey("storm");
            _archived = fromFlight || fromStorm || Link.Args.ContainsKey("record");
            if (!_archived) _outcome = Ctx.LastBattle;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            else if (fromStorm)
            {
                if (!fromFlight && !Link.Args.ContainsKey("record") && Ctx.Campaign && Ctx.GameState == null)
                    _outcome = IslandCorePresenter.Replay(Ctx.State, Link.Arg("storm"));
            }
            else if (fromFlight)
            {
                // Returning to the chart must never consume the current PvE receipt or grant rewards.
                var report = Ctx.State.World.LastReturn;
                if (!Link.Args.ContainsKey("record") && Ctx.Campaign && Ctx.GameState == null &&
                    WorldMapPresenter.Available(Ctx.State) && report?.Battle?.Log.Count > 0 &&
                    report.Id == Link.Arg("flight")) _outcome = report.Battle;
            }
            else if (Ctx.Campaign && Ctx.GameState == null && Ctx.State?.Account?.TutorialDone == true &&
                long.TryParse(Link.Arg("record"), NumberStyles.None, CultureInfo.InvariantCulture, out _record) && _record > 0)
            {
                var saved = Ctx.State.Pve.History.Find(r => r.Sequence == _record)?.Outcome;
                if (saved?.Log.Count > 0 && saved.Portraits != null &&
                    saved.Team.TrueForAll(id => saved.Portraits.Get(id) != null)) _outcome = saved;
            }
            _playback = DemoReplay.Playback(_outcome, Ctx.Rules);
            if (_archived && _playback == null) _outcome = null;
#endif
            var root = (RectTransform)transform;
            var bg = Ui.Image(root, "Background", Tokens.Pal("battle.bg", "#14202A"), 0, raycast: true);
            Ui.Stretch(bg.rectTransform);
            UxId.Tag(bg.gameObject, "battle_replay");
            _safe = Ui.Node("Safe", root);
            Ui.Stretch(_safe);
            _safe.gameObject.AddComponent<SafeAreaFitter>();

            _stats = Ui.Node("Stats", _safe);
            _timer = Ui.Text(_stats, "Timer", "0:00", Tokens.TypeTitle, Tokens.TextPrimary, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            Ui.Place(_timer.rectTransform, Ui.TopCenter, new Vector2(0, -8), new Vector2(120, 32));
            UxId.Tag(_timer.gameObject, "replay.timer");
            _enemyName = Ui.Text(_stats, "Enemy", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
            Ui.Place(_enemyName.rectTransform, Ui.TopCenter, new Vector2(0, -40), new Vector2(280, 16));
            _enemyHp = Ui.Bar(_stats, "EnemyHp", Tokens.DangerBg, 12);
            Ui.Place((RectTransform)_enemyHp.transform, Ui.TopCenter, new Vector2(0, -60), new Vector2(280, 12));
            UxId.Tag(_enemyHp.gameObject, "replay.enemy_hp");

            var speeds = _controls = Ui.Node("Controls", _safe);
            Ui.Place(speeds, Ui.TopRight, new Vector2(-Tokens.HudMargin - 120 - Tokens.TouchGap, -Tokens.HudMargin), new Vector2(3 * 48 + 2 * Tokens.Space1, 48));
            Ui.WrapRow(speeds, Tokens.Space1);
            for (int i = 0; i < ReplayPresenter.Speeds.Length; i++)
            {
                int sp = ReplayPresenter.Speeds[i];
                var b = Ui.Button(speeds, ButtonKind.Secondary, sp + "×", "replay.speed." + sp, new Vector2(48, 48));
                Ui.Size(b, 48, 48);
                b.Clicked += () => SetSpeed(sp);
                _speed[i] = b;
            }
            _pause = Ui.Button(speeds, ButtonKind.Secondary, Loc.Get("ui.arena.pause"), "replay.pause");
            _pause.Clicked += () => Pause(!_paused);
            if (_archived)
            {
                if (_outcome == null)
                {
                    _enemyName.text = Loc.Get("ui.arena.unavailable");
                    _timer.gameObject.SetActive(false);
                    _enemyHp.gameObject.SetActive(false);
                    _pause.gameObject.SetActive(false);
                    foreach (var speed in _speed) speed.gameObject.SetActive(false);
                }
                else
                {
                    const int step = 5 * ReplayPresenter.TicksPerSecond;
                    Ui.Button(speeds, ButtonKind.Secondary, Loc.Get("ui.replay.restart"), "replay.restart")
                        .Clicked += () => Seek(0);
                    Ui.Button(speeds, ButtonKind.Secondary, Loc.Get("ui.replay.rewind"), "replay.rewind")
                        .Clicked += () => Seek(_tick - step);
                    Ui.Button(speeds, ButtonKind.Secondary, Loc.Get("ui.replay.forward"), "replay.forward")
                        .Clicked += () => Seek(_tick + step);
                }
            }
            var skip = _skip = Ui.Button(speeds, _archived ? ButtonKind.Secondary : ButtonKind.Primary, Loc.Get(_archived ? "ui.btn.back" : "ui.replay.skip"), "replay.skip");
            Ui.Place((RectTransform)skip.transform, Ui.TopRight, new Vector2(-Tokens.HudMargin, -Tokens.HudMargin), new Vector2(120, Tokens.TouchPrimary));
            skip.Clicked += Finish;

            _field = Ui.Node("Field", _safe);
            Ui.Stretch(_field, Tokens.HudMargin, Tokens.HudMargin, 84, CardH + 2 * Tokens.HudMargin);
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (!_archived && _playback == null) _enemyName.text = Loc.Get("ui.arena.unavailable");
#endif

            _cardsArea = Ui.Node("Cards", _safe);
            var scroll = _cardsArea.gameObject.AddComponent<ScrollRect>();
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Ui.Node("Viewport", _cardsArea);
            Ui.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            _cardRow = Ui.Node("Content", viewport);
            _cardRow.anchorMin = new Vector2(0, 0);
            _cardRow.anchorMax = new Vector2(0, 1);
            _cardRow.pivot = new Vector2(0, .5f);
            _cardRow.offsetMin = _cardRow.offsetMax = Vector2.zero;
            Ui.Row(_cardRow, Tokens.Space2, TextAnchor.MiddleLeft);
            _cardRow.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = _cardRow;
            Warm();
            Highlight();
            Layout();
        }

        /// <summary>Chuẩn bị chữ và nhãn của cả trận trong lúc mở màn, để lúc phát không cấp phát.</summary>
        void Warm()
        {
            if (_outcome == null) return;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_playback == null) return;
#endif
            if (_archived) _frame.ClockSuffix = " / " + ReplayPresenter.Clock(ReplayPresenter.EndTick(_outcome));
            ReplayPresenter.Warm(Ctx.State, _outcome, Loc.Current, Ctx.Rules, _frame);
            for (int i = 0; i < MaxFloats; i++)
            {
                // Chữ rỗng: bộ dựng chữ của Unity cấp sẵn chỗ cho 50 ký tự.
                var t = Ui.Text(_field, "Float", "", Tokens.TypeLabel, Tokens.TextOnScene, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                t.gameObject.AddComponent<Outline>().effectDistance = new Vector2(1.5f, -1.5f);
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _ = t.cachedTextGenerator;
                _ = t.cachedTextGeneratorForLayout;
                UxId.Tag(t.gameObject, "replay.float");
                t.gameObject.SetActive(false);
                _idleFloats.Push(new FloatLabel { Rt = t.rectTransform, Text = t });
            }
        }

        public override void Tick() { } // Update tự chạy theo khung hình.
        public override void Refresh() { }

        void Pause(bool pause)
        {
            if (_done || _pause == null || _paused == pause) return;
            _paused = pause;
            _pause.SetLabel(Loc.Get(pause ? "ui.arena.resume" : "ui.arena.pause"));
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            _audio?.Pause(pause);
#endif
            Layout();
        }

        void OnApplicationPause(bool paused) { if (paused) Pause(true); }
        void OnApplicationFocus(bool focused) { if (!focused) Pause(true); }

        void Seek(float tick)
        {
            if (!_archived || _done || _outcome == null) return;
            _tick = Mathf.Clamp(tick, 0, ReplayPresenter.EndTick(_outcome));
            _hold = 0;
            _seeking = true;
            for (int i = _floats.Count - 1; i >= 0; i--) Recycle(i);
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            _audio?.Pause(true); // Stop cues from the previous position without resuming a paused replay.
            _audio?.Pause(_paused);
#endif
        }

#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
        void OnDisable()
        {
            _arena?.Dispose();
            _arena = null;
            _audio?.Dispose();
            _audio = null;
        }
#endif

        void Update()
        {
            if (_outcome == null || _done) return;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_playback == null) return;
#endif
            if (_archived && (Ctx.Root.SystemShown.HasValue || Ctx.Root.CurrentDialog != null))
            {
                Pause(true);
                return;
            }
            // Đang xem trận thì giữ sáng màn hình; tạm dừng hoặc xem xong thì trả lại chế độ tự tắt.
            if (!_paused) Dravio.Core.ScreenWake.Request(Time.unscaledTime, "battle_replay");
            float dt = _paused || _seeking ? 0 : Mathf.Min(.25f, Time.unscaledDeltaTime);
            float advance = dt * SettingsStore.Current.ReplaySpeed;
            int end = ReplayPresenter.EndTick(_outcome);
            _tick = Mathf.Min(end, _tick + advance * ReplayPresenter.TicksPerSecond);
            _floatClock += dt;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_arena == null)
            {
                var portraits = _outcome.Portraits ?? DemoReplay.Capture(Ctx.State, _outcome);
                _arena = new IslandBattleArena(_field, _playback, null, portraits);
                _arena.Viewport.SetAsFirstSibling();
                UxId.Tag(_arena.Viewport.gameObject, "replay.arena");
                _audio = new IslandBattleAudio(transform);
                _audio.Warm();
                _audio.Pause(_paused);
            }
            _events.Clear();
            // AdvanceTo rewinds and folds the saved events when necessary. Let
            // the arena restore poses, but never play a burst of skipped cues.
            _playback.AdvanceTo((int)_tick, _events);
            _arena.Render(_events, advance);
            if (!_paused && !_seeking && _events.Count > 0)
            {
                // Trận vừa đánh: hộp kết quả phát thắng/thua cùng nhịp hiện huy hiệu, không phát hai lần.
                if (!_playback.Finished) _audio.Play(_events);
                else if (_archived) _audio.Result(_outcome.Win);
            }
#endif
            if (_shown != (int)_tick || _seeking) DrawFrame();
            _seeking = false;
            AnimateFloats();
            if (_tick < end) return;
            _hold += dt;
            if (_hold >= .8f) Finish();
        }

        void DrawFrame()
        {
            var vm = ReplayPresenter.Frame(Ctx.State, _outcome, _seeking ? (int)_tick : _shown, (int)_tick, Loc.Current, Ctx.Rules, _frame);
            _shown = (int)_tick;
            // Đồng hồ nhảy mỗi giây nhưng số chữ giữ nguyên thì khung không đổi: chỉ xếp lại khi dòng dài ra hay ngắn đi.
            bool textChanged = _timerLength != vm.TimerText.Length || _enemyLength != vm.EnemyText.Length;
            _timerLength = vm.TimerText.Length;
            _enemyLength = vm.EnemyText.Length;
            _timer.text = vm.TimerText;
            _enemyName.text = vm.EnemyText;
            _enemyHp.Set(vm.EnemyHp01);
            if (_cards.Count == 0) BuildCards(vm);
            if (textChanged) Layout();
            for (int i = 0; i < _cards.Count && i < vm.Cards.Count; i++)
            {
                var c = vm.Cards[i];
                _cards[i].hp.Set(c.Hp01);
                _cards[i].cross.gameObject.SetActive(c.Defeated);
                _cards[i].name.color = c.Defeated ? Tokens.TextDisabled : Tokens.TextPrimary;
            }
            foreach (var f in vm.Floats) SpawnFloat(f);
        }

        void BuildCards(ReplayFrameVM vm)
        {
            foreach (var c in vm.Cards)
            {
                var card = Ui.Panel(_cardRow, c.UxId, Tokens.RadiusM);
                Ui.Size(card, CardW, CardH);
                UxId.Tag(card.gameObject, c.UxId);
                var rt = card.rectTransform;
                var column = Ui.Column(rt, Tokens.Space1);
                column.padding = new RectOffset(8, 8, 8, 8);
                var name = Ui.Text(rt, "Name", c.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                Ui.Size(name, null, 18);
                float width = CardW, elementHeight = 0;
                if (c.ElementId != null)
                {
                    var chip = Ui.ElementChip(rt, c.ElementId, Loc.Get("element." + c.ElementId));
                    width = Mathf.Max(width, chip.sizeDelta.x + 16);
                    elementHeight = chip.sizeDelta.y + Tokens.Space1;
                }
                var hp = Ui.Bar(rt, "Hp", Tokens.SuccessText, 8);
                Ui.Size(hp, null, 8);
                var cross = Ui.Image(rt, "Down", Tokens.Pal("down", "#000000", 0.55f), Tokens.RadiusM);
                Ui.Stretch(cross.rectTransform);
                Ui.Le(cross).ignoreLayout = true;
                var x = Ui.Text(cross.rectTransform, "X", "✕ " + Loc.Get("ui.replay.defeated"), Tokens.TypeLabel, Tokens.DangerText, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                Ui.Stretch(x.rectTransform, 8, 8, 8, 8);
                float height = 16 + Ui.TextHeight(name, width - 16, 18) + Tokens.Space1 + elementHeight + 8;
                height = Mathf.Max(height, Ui.TextHeight(x, width - 16) + 16);
                Ui.Size(card, width, Mathf.Max(CardH, height));
                cross.gameObject.SetActive(false);
                var btn = card.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                string label = c.NameText;
                btn.onClick.AddListener(() => Ctx.Root.Toast(label, ToastKind.Info)); // chạm thẻ: hiện tên 2 giây
                _cards.Add((rt, hp, name, cross, c.DragonId));
            }
            Layout();
        }

        void LateUpdate()
        {
            if (_safe != null && _safe.rect.size != _layoutSize) Layout();
        }

        void Layout()
        {
            if (_cardsArea == null) return;
            _layoutSize = _safe.rect.size;
            float safeWidth = _safe.rect.width > 0 ? _safe.rect.width : Tokens.CanvasDp.x;
            float available = Mathf.Max(1, safeWidth - 2 * Tokens.HudMargin);
            float controlsWidth = 0;
            foreach (var button in _controls.GetComponentsInChildren<UiButton>(false))
            {
                float width = Mathf.Max(button == _skip ? 120 : Tokens.TouchMin, button.Label.preferredWidth + 24);
                Ui.Size(button, width, button == _skip ? Tokens.TouchPrimary : Tokens.TouchMin);
                controlsWidth += width + Tokens.Space1;
            }
            controlsWidth = Mathf.Min(available, Mathf.Max(0, controlsWidth - Tokens.Space1));
            // Let the additional controls wrap beside the clock on desktop,
            // leaving the centre of the screen for the 3D arena.
            if (_archived && available >= 640) controlsWidth = Mathf.Min(controlsWidth, available - 280 - Tokens.Space4);
            bool stack = available - controlsWidth - Tokens.Space4 < 280;
            float statsWidth = stack ? available : available - controlsWidth - Tokens.Space4;
            float timerHeight = Ui.TextHeight(_timer, statsWidth, 32);
            float nameHeight = Ui.TextHeight(_enemyName, statsWidth, 16);
            float statsHeight = timerHeight + Tokens.Space1 + nameHeight + Tokens.Space1 + 12;
            Ui.Place(_stats, Ui.TopLeft, new Vector2(Tokens.HudMargin, -Tokens.HudMargin), new Vector2(statsWidth, statsHeight));
            Ui.Place(_timer.rectTransform, Ui.TopCenter, Vector2.zero, new Vector2(statsWidth, timerHeight));
            Ui.Place(_enemyName.rectTransform, Ui.TopCenter, new Vector2(0, -timerHeight - Tokens.Space1), new Vector2(statsWidth, nameHeight));
            Ui.Place((RectTransform)_enemyHp.transform, Ui.BottomCenter, Vector2.zero, new Vector2(statsWidth, 12));
            Ui.Place(_controls, Ui.TopRight, new Vector2(-Tokens.HudMargin, -Tokens.HudMargin - (stack ? statsHeight + Tokens.Space2 : 0)),
                new Vector2(controlsWidth, Tokens.TouchPrimary));
            LayoutRebuilder.ForceRebuildLayoutImmediate(_controls);
            float controlsHeight = Mathf.Max(Tokens.TouchPrimary, LayoutUtility.GetPreferredHeight(_controls));
            _controls.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, controlsHeight);
            float headerHeight = stack ? statsHeight + Tokens.Space2 + controlsHeight : Mathf.Max(statsHeight, controlsHeight);
            _cardsArea.gameObject.SetActive(_cards.Count > 0);
            float cardsHeight = 0;
            foreach (var card in _cards) cardsHeight = Mathf.Max(cardsHeight, LayoutUtility.GetPreferredHeight(card.rt));
            Ui.Place(_cardsArea, Ui.BottomCenter, new Vector2(0, Tokens.HudMargin), new Vector2(available, cardsHeight));
            Ui.Stretch(_field, Tokens.HudMargin, Tokens.HudMargin, Tokens.HudMargin + headerHeight + Tokens.Space2,
                Tokens.HudMargin + (cardsHeight > 0 ? cardsHeight + Tokens.Space2 : 0));
        }

        void SpawnFloat(ReplayFloatVM f)
        {
            bool reduce = DisplaySettings.ReducedMotion;
            if (reduce && !f.Crit && f.Tag == null && f.Skill == null) return;
            int entity = f.Target == "enemy" ? _cards.Count + f.EnemyIndex : CardOf(f.Target);
            if (entity < 0) return;
            if (_idleFloats.Count == 0) Recycle(0); // Đủ số nhãn thì dòng cũ nhất nhường chỗ.
            var label = _idleFloats.Pop();
            var t = label.Text;
            t.gameObject.SetActive(true);
            // Hai cỡ chữ này cùng một font đậm nên chỉ đổi cỡ.
            t.fontSize = DisplaySettings.Sp(f.Crit ? Tokens.TypeHeading : Tokens.TypeLabel);
            t.color = f.Heal ? Tokens.SuccessText : f.Crit ? Tokens.Warning : Tokens.TextOnScene;
            t.text = f.Label;
            var rt = label.Rt;
            rt.SetAsLastSibling(); // Dòng mới nằm trên dòng cũ.
            float width = Mathf.Min(Mathf.Max(1, _field.rect.width), Mathf.Max(36, t.preferredWidth + 8));
            rt.sizeDelta = new Vector2(width, Ui.TextHeight(t, width, 24));
            label.Born = _floatClock;
            label.Target = entity;
            _floats.Add(label);
        }

        int CardOf(string dragonId)
        {
            for (int i = 0; i < _cards.Count; i++) if (_cards[i].id == dragonId) return i;
            return -1;
        }

        void Recycle(int index)
        {
            var label = _floats[index];
            _floats.RemoveAt(index);
            label.Rt.gameObject.SetActive(false);
            _idleFloats.Push(label);
        }

        void AnimateFloats()
        {
            // Group attacks and support skills can land on the same target on
            // one tick. Give the newest line priority and stack the others.
            var field = _field.rect;
            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                var label = _floats[i];
                var rt = label.Rt;
                float age = _floatClock - label.Born;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
                Vector2 at = _arena.FloatOrigin(label.Target);
#else
                Vector2 at = Vector2.zero;
#endif
                var size = rt.sizeDelta;
                float top = field.yMax - size.y * .5f;
                at.x = Mathf.Clamp(at.x, field.xMin + size.x * .5f, field.xMax - size.x * .5f);
                float drift = DisplaySettings.ReducedMotion ? 0 : 32 * age;
                at.y = Mathf.Min(top, at.y + size.y * .5f + 9 + drift);
                for (int j = _floats.Count - 1; j > i && at.y <= top; j--)
                {
                    var other = _floats[j].Rt;
                    Vector2 gap = (size + other.sizeDelta) * .5f;
                    if (Mathf.Abs(other.anchoredPosition.x - at.x) < gap.x &&
                        Mathf.Abs(other.anchoredPosition.y - at.y) < gap.y + 2)
                    {
                        at.y = other.anchoredPosition.y + gap.y + 3;
                        j = _floats.Count; // Recheck higher rows after moving this line.
                    }
                }
                if (age <= .9f && at.y <= top) rt.anchoredPosition = at;
                else Recycle(i);
            }
        }

        void SetSpeed(int sp)
        {
            var v = SettingsStore.Current.Clone();
            v.ReplaySpeed = sp;
            SettingsStore.Set(v);
            Highlight();
        }

        void Highlight()
        {
            for (int i = 0; i < _speed.Length; i++) _speed[i].SetSelected(ReplayPresenter.Speeds[i] == SettingsStore.Current.ReplaySpeed);
        }

        /// <summary>Trận mới về kết quả. Trận đã lưu về lịch sử, giữ đúng lựa chọn.</summary>
        void Finish()
        {
            if (_done) return;
            _done = true;
            if (!_archived && _outcome != null && _tick < ReplayPresenter.EndTick(_outcome))
                AlphaPlaytestTelemetry.ReplaySkipped(_outcome.StageId);
            var o = _outcome;
            var root = Ctx.Root;
            root.Back();
            if (!_archived && o != null) Pve.ShowResult(Ctx, o, null);
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            // A third screen replaces the second one. Reopen history only
            // when it was replaced, keeping the original island or map below.
            if (_archived && _record > 0 && (root.StackDepth == 0 || root.Stack[root.StackDepth - 1].ScreenId != "battle_history"))
                root.Open("battle_history?record=" + _record.ToString(CultureInfo.InvariantCulture));
#endif
        }

        public override bool OnBack()
        {
            if (_done) return false;
            Finish();
            return true;
        }
    }
}
