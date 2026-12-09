using System.Collections.Generic;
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
    /// S42 <c>battle_replay</c> (W14, UX08 D3, H05 §3): phát lại nhật ký trận đã tính ở máy chủ, 10 bước/giây.
    /// Trên giữa: đồng hồ trận + thanh máu địch; trên phải: 1× · 2× · 4× (48) và Bỏ qua (64); dưới: 5 thẻ rồng (máu, gục ✕).
    /// Số nổi: sát thương trắng, chí mạng vàng to + "Chí mạng", hồi máu xanh "+", khắc chế kèm chữ. Không có nút tác động trận.
    /// Back = Bỏ qua. Cảnh chiến trường 12 × 8 ô chưa có (chưa có art) nên giữa màn là khối địch giữ chỗ.
    /// </summary>
    public sealed class BattleReplayScreen : ViewBase
    {
        const float CardW = 136, CardH = 88;

        RectTransform _safe, _field, _enemy, _cardRow;
        Text _timer, _enemyName;
        ProgressBar _enemyHp;
        readonly UiButton[] _speed = new UiButton[3];
        readonly List<(RectTransform rt, ProgressBar hp, Text name, Image cross, string id)> _cards =
            new List<(RectTransform, ProgressBar, Text, Image, string)>();
        readonly List<(RectTransform rt, float born)> _floats = new List<(RectTransform, float)>();
        float _tick;
        int _shown = -1;
        bool _done;

        protected override void Build()
        {
            var root = (RectTransform)transform;
            var bg = Ui.Image(root, "Background", Tokens.Pal("battle.bg", "#14202A"), 0, raycast: true);
            Ui.Stretch(bg.rectTransform);
            UxId.Tag(bg.gameObject, "battle_replay");
            _safe = Ui.Node("Safe", root);
            Ui.Stretch(_safe);
            _safe.gameObject.AddComponent<SafeAreaFitter>();

            _timer = Ui.Text(_safe, "Timer", "0:00", Tokens.TypeTitle, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Place(_timer.rectTransform, Ui.TopCenter, new Vector2(0, -8), new Vector2(120, 32));
            UxId.Tag(_timer.gameObject, "replay.timer");
            _enemyName = Ui.Text(_safe, "Enemy", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter);
            Ui.Place(_enemyName.rectTransform, Ui.TopCenter, new Vector2(0, -40), new Vector2(280, 16));
            _enemyHp = Ui.Bar(_safe, "EnemyHp", Tokens.DangerBg, 12);
            Ui.Place((RectTransform)_enemyHp.transform, Ui.TopCenter, new Vector2(0, -60), new Vector2(280, 12));
            UxId.Tag(_enemyHp.gameObject, "replay.enemy_hp");

            var speeds = Ui.Node("Speeds", _safe);
            Ui.Place(speeds, Ui.TopRight, new Vector2(-Tokens.HudMargin - 120 - Tokens.TouchGap, -Tokens.HudMargin), new Vector2(3 * 48 + 2 * Tokens.Space1, 48));
            Ui.Row(speeds, Tokens.Space1, TextAnchor.MiddleRight);
            for (int i = 0; i < ReplayPresenter.Speeds.Length; i++)
            {
                int sp = ReplayPresenter.Speeds[i];
                var b = Ui.Button(speeds, ButtonKind.Secondary, sp + "×", "replay.speed." + sp, new Vector2(48, 48));
                Ui.Size(b, 48, 48);
                b.Clicked += () => SetSpeed(sp);
                _speed[i] = b;
            }
            var skip = Ui.Button(_safe, ButtonKind.Primary, Loc.Get("ui.replay.skip"), "replay.skip");
            Ui.Place((RectTransform)skip.transform, Ui.TopRight, new Vector2(-Tokens.HudMargin, -Tokens.HudMargin), new Vector2(120, Tokens.TouchPrimary));
            skip.Clicked += Finish;

            _field = Ui.Node("Field", _safe);
            Ui.Stretch(_field, Tokens.HudMargin, Tokens.HudMargin, 84, CardH + 2 * Tokens.HudMargin);
            var enemy = Ui.Image(_field, "EnemyBody", Tokens.Pal("battle.enemy", "#3A4B57"), Tokens.RadiusPill);
            _enemy = enemy.rectTransform;
            Ui.Place(_enemy, Ui.Center, new Vector2(0, 8), new Vector2(120, 120));

            _cardRow = Ui.Node("Cards", _safe);
            Ui.Place(_cardRow, Ui.BottomCenter, new Vector2(0, Tokens.HudMargin), new Vector2(5 * CardW + 4 * Tokens.Space2, CardH));
            Ui.Row(_cardRow, Tokens.Space2, TextAnchor.MiddleCenter);
            Highlight();
        }

        public override void Tick() { } // Update tự chạy theo khung hình.
        public override void Refresh() { }

        void Update()
        {
            var o = Ctx?.LastBattle;
            if (o == null || _done) return;
            int prev = (int)_tick;
            _tick += Time.unscaledDeltaTime * ReplayPresenter.TicksPerSecond * SettingsStore.Current.ReplaySpeed;
            var vm = ReplayPresenter.Frame(Ctx.State, o, _shown, (int)_tick, Loc.Current, Ctx.Rules);
            _shown = (int)_tick;
            _timer.text = vm.TimerText;
            _enemyName.text = vm.EnemyText;
            _enemyHp.Set(vm.EnemyHp01);
            if (_cards.Count == 0) BuildCards(vm);
            for (int i = 0; i < _cards.Count && i < vm.Cards.Count; i++)
            {
                var c = vm.Cards[i];
                _cards[i].hp.Set(c.Hp01);
                _cards[i].cross.gameObject.SetActive(c.Defeated);
                _cards[i].name.color = c.Defeated ? Tokens.TextDisabled : Tokens.TextPrimary;
            }
            foreach (var f in vm.Floats) SpawnFloat(f);
            AnimateFloats();
            if (vm.Finished) Finish();
        }

        void BuildCards(ReplayFrameVM vm)
        {
            foreach (var c in vm.Cards)
            {
                var card = Ui.Panel(_cardRow, c.UxId, Tokens.RadiusM);
                Ui.Size(card, CardW, CardH);
                UxId.Tag(card.gameObject, c.UxId);
                var rt = card.rectTransform;
                var name = Ui.Text(rt, "Name", c.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(8, -6), new Vector2(CardW - 16, 18));
                if (c.ElementId != null)
                {
                    var chip = Ui.ElementChip(rt, c.ElementId, Loc.Get("element." + c.ElementId));
                    Ui.Place(chip, Ui.TopLeft, new Vector2(8, -28), new Vector2(64, 20));
                }
                var hp = Ui.Bar(rt, "Hp", Tokens.SuccessText, 8);
                Ui.Place((RectTransform)hp.transform, Ui.BottomLeft, new Vector2(8, 10), new Vector2(CardW - 16, 8));
                var cross = Ui.Image(rt, "Down", Tokens.Pal("down", "#000000", 0.55f), Tokens.RadiusM);
                Ui.Stretch(cross.rectTransform);
                var x = Ui.Text(cross.rectTransform, "X", "✕ " + Loc.Get("ui.replay.defeated"), Tokens.TypeLabel, Tokens.DangerText, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(x.rectTransform);
                cross.gameObject.SetActive(false);
                var btn = card.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                string label = c.NameText;
                btn.onClick.AddListener(() => Ctx.Root.Toast(label, ToastKind.Info)); // chạm thẻ: hiện tên 2 giây
                _cards.Add((rt, hp, name, cross, c.DragonId));
            }
        }

        void SpawnFloat(ReplayFloatVM f)
        {
            Vector2 at;
            if (f.Target == "enemy") at = _enemy.anchoredPosition + new Vector2(Random.Range(-40f, 40f), 70);
            else
            {
                int i = _cards.FindIndex(c => c.id == f.Target);
                if (i < 0) return;
                at = _field.InverseTransformPoint(_cards[i].rt.position) + new Vector3(0, 40);
            }
            bool reduce = DisplaySettings.ReducedMotion;
            if (reduce && !f.Crit && f.Tag == null) return; // giảm chuyển động: chỉ giữ chí mạng và khắc chế
            var t = Ui.Text(_field, "Float", f.Tag != null ? f.Text + " " + f.Tag : f.Text,
                f.Crit ? Tokens.TypeHeading : Tokens.TypeLabel,
                f.Heal ? Tokens.SuccessText : f.Crit ? Tokens.BrandPrimary : Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            t.raycastTarget = false;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(200, 28);
            rt.anchoredPosition = at;
            UxId.Tag(t.gameObject, "replay.float");
            _floats.Add((rt, Time.unscaledTime));
            if (_floats.Count > 24) { Destroy(_floats[0].rt.gameObject); _floats.RemoveAt(0); }
        }

        void AnimateFloats()
        {
            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                var (rt, born) = _floats[i];
                float age = Time.unscaledTime - born;
                if (age > 0.9f) { Destroy(rt.gameObject); _floats.RemoveAt(i); continue; }
                if (!DisplaySettings.ReducedMotion) rt.anchoredPosition += new Vector2(0, 40 * Time.unscaledDeltaTime);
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

        /// <summary>Bỏ qua hoặc hết trận: đóng màn, mở pve_result với kết quả đã có (không gửi lại).</summary>
        void Finish()
        {
            if (_done) return;
            _done = true;
            var o = Ctx.LastBattle;
            Ctx.Root.Back();
            if (o != null) Pve.ShowResult(Ctx, o, null);
        }

        public override bool OnBack()
        {
            if (_done) return false;
            Finish();
            return true;
        }
    }
}
