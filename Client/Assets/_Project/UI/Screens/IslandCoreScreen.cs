#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>One live island. Keep only selected IDs between server snapshots, never a local storm timer.</summary>
    public sealed class IslandCoreScreen : ViewBase
    {
        readonly List<string> _team = new List<string>();
        readonly Dictionary<string, (UiButton pick, Image portrait, string key)> _rows =
            new Dictionary<string, (UiButton, Image, string)>();
        ScreenChrome _chrome;
        Text _phase, _timer, _hint, _last, _stats, _title, _choice, _notice;
        Image _crystal, _halo;
        ProgressBar _progress;
        RectTransform _roster;
        ScrollRect _scroll;
        UiButton _leader, _shelter, _submit, _replay;
        string _tender, _lastId;
        long _storm;
        bool _confirm, _tending;
        (string action, string payload, long storm, string label) _bound;

        static string T(string vi, string en) => new Text2(vi, en).Get(Loc.Current);
        static string Duration(long seconds) => Fmt.Duration(seconds, Loc.Current);
        bool Available => Ctx.Campaign && Ctx.GameState == null && Ctx.State.Account.TutorialDone && Ctx.State.Core.Enabled;
        bool Blocked => !Available || Ctx.CampaignBusy || !Ctx.State.Online || Ctx.State.Syncing || Ctx.State.Pending.Count > 0;

        protected override void Build()
        {
            _chrome = ScreenChrome.Build((RectTransform)transform, "island_core", Ctx.Root);
            _chrome.Title.text = IslandCorePresenter.Title(Loc.Current);
            var left = Column(true, out _);
            var summary = Card(left, "Forecast");
            var hero = Ui.Node("Heart", summary);
            Ui.Row(hero, Tokens.Space3);
            var gem = Ui.Image(hero, "Seal", Tokens.BgPanelOpaque, 32);
            Ui.Size(gem, 64, 64);
            _halo = Ui.Ring(gem.rectTransform, "Halo", Tokens.Info, 32, 2);
            _crystal = Ui.Image(gem.rectTransform, "Crystal", Tokens.Info, Tokens.Space1);
            Ui.Place(_crystal.rectTransform, Ui.Center, Vector2.zero, Vector2.one * 28);
            _crystal.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            var glint = Ui.Image(_crystal.rectTransform, "Facet", Tokens.TextPrimary, 2);
            Ui.Place(glint.rectTransform, Ui.TopLeft, new Vector2(3, -3), new Vector2(9, 9));
            var caption = Ui.Node("Phase", hero);
            Ui.Column(caption, Tokens.Space1);
            Ui.Size(caption, 1, flexW: 1);
            _phase = Line(caption, "phase", Tokens.TypeHeading, Tokens.TextPrimary, true);
            _timer = Line(caption, "timer", Tokens.TypeNumber, Tokens.Info, true);
            _progress = Ui.Bar(summary, "Cycle", Tokens.Info);
            Ui.Size(_progress, height: 8);
            _hint = Line(summary, "hint", Tokens.TypeBody, Tokens.TextPrimary);
            _notice = Line(summary, "notice", Tokens.TypeBody, Tokens.Warning, true);
            var record = Card(left, "Record");
            _last = Line(record, "result", Tokens.TypeBody, Tokens.SuccessText, true);
            _stats = Line(record, "stats", Tokens.TypeBody, Tokens.TextSecondary);

            _roster = Column(false, out _scroll);
            _title = Line(_roster, "title", Tokens.TypeHeading, Tokens.TextPrimary, true);
            _choice = Line(_roster, "choice", Tokens.TypeBody, Tokens.Info);
            _leader = Ui.Button(_roster, ButtonKind.Secondary, "", "core.leader");
            _leader.Clicked += () =>
            {
                if (!_tending || !CanUse(_leader)) return;
                _tender = null;
                Refresh();
            };
            _shelter = Ui.Button(_chrome.PrimaryHost, ButtonKind.Secondary, "", "core.shelter");
            _shelter.Clicked += () =>
            {
                if (!CanUse(_shelter) || _storm != Ctx.State.Core.StormAt || Payload("core.shelter") == null) return;
                _confirm = !_confirm;
                Refresh();
            };
        }

        RectTransform Column(bool left, out ScrollRect scroll)
        {
            var area = Ui.Node(left ? "Island" : "Roster", _chrome.Body);
            area.anchorMin = new Vector2(left ? 0 : .46f, 0);
            area.anchorMax = new Vector2(left ? .46f : 1, 1);
            area.offsetMin = new Vector2(left ? 0 : Tokens.Space2, 0);
            area.offsetMax = new Vector2(left ? -Tokens.Space2 : 0, 0);
            var content = Ui.ScrollV(area, Tokens.Space2, out scroll);
            scroll.scrollSensitivity = 24;
            return content;
        }

        static RectTransform Card(Transform parent, string name)
        {
            var card = Ui.Image(parent, name, Tokens.BgRaised, Tokens.RadiusL).rectTransform;
            Ui.Column(card, Tokens.Space2).padding = new RectOffset(12, 12, 12, 12);
            return card;
        }

        static Text Line(Transform parent, string name, int size, Color color, bool bold = false)
        {
            var t = Ui.Text(parent, name, "", size, color, TextAnchor.MiddleLeft, true,
                bold ? FontStyle.Bold : FontStyle.Normal);
            UxId.Tag(t.gameObject, "core." + name);
            return t;
        }

        bool CanUse(UiButton button) => this != null && isActiveAndEnabled && button != null && button.Interactable &&
            SharedIslandHud.AllowsNavigation(button) && Available && Ctx.Root.CurrentDialog == null && Ctx.Root.SystemShown == null;

        void OnEnable() { if (_phase != null) Refresh(); }

        public override bool OnBack()
        {
            if (!_confirm) return false;
            _confirm = false;
            Refresh();
            return true;
        }

        public override void Refresh()
        {
            if (!isActiveAndEnabled) return;
            var s = Ctx.State;
            var core = s.Core;
            long now = Ctx.Now;
            CorePhase phase = core.Phase(s, now);
            bool tending = phase == CorePhase.Calm;
            bool forming = phase == CorePhase.Warning || phase == CorePhase.Storm;
            if (core.StormAt != _storm || tending != _tending)
            {
                _storm = core.StormAt;
                _tending = tending;
                _team.Clear();
                _tender = null;
                _confirm = false;
                _scroll.StopMovement();
                _roster.anchoredPosition = Vector2.zero;
            }
            if (phase != CorePhase.Storm || Blocked) _confirm = false;
            _team.RemoveAll(id => s.Dragon(id) == null);
            Forecast(core, phase, now);
            Roster(s, forming, now);
            Actions(phase);
            BindReplay(core);
            _chrome.RefreshLayout();
        }

        void Forecast(IslandCoreState core, CorePhase phase, long now)
        {
            bool storm = phase == CorePhase.Storm;
            var accent = storm ? Tokens.DangerText : phase == CorePhase.Warning ? Tokens.Warning :
                phase == CorePhase.Calm ? Tokens.SuccessText : Tokens.Info;
            _phase.text = IslandCorePresenter.PhaseText(phase, Loc.Current);
            _timer.color = _crystal.color = _halo.color = accent;
            long remaining = IslandCorePresenter.Remaining(core, phase, now);
            _timer.text = _tending ? T("Sẵn sàng", "Ready") : Fmt.Countdown(remaining, Loc.Current);
            string duration = Duration(IslandCoreState.StormSeconds);
            long total = 0;
            switch (phase)
            {
                case CorePhase.Calm:
                    _hint.text = T($"Chăm lõi để gọi bão băng. Khi bão đến, bạn có {duration} để xuất trận hoặc trú bão.",
                        $"Tend the core to summon an ice storm. Once it hits, you have {duration} to fight or take shelter.");
                    break;
                case CorePhase.Tending:
                    var d = Ctx.State.Dragon(core.TenderId);
                    string name = d != null ? DragonPresenter.DisplayName(d, Loc.Current) : Ctx.State.Account.LeaderName;
                    total = d != null ? IslandCoreState.TendSeconds : IslandCoreState.LeaderSeconds;
                    _hint.text = T($"{name} đang chăm lõi. Hãy chuẩn bị đội phòng thủ khi gió nổi lên.",
                        $"{name} is tending the core. Assemble your defence when the wind picks up.");
                    break;
                case CorePhase.Warning:
                case CorePhase.Storm:
                    total = storm ? IslandCoreState.StormSeconds : IslandCoreState.WarningSeconds;
                    _hint.text = _confirm ? T("Trú bão sẽ kết thúc đợt này. Bạn sẽ giữ nguyên cấp thử thách.",
                        "Taking shelter ends this storm. Your challenge level stays the same.") :
                        storm ? T("Đẩy lùi bão để tăng cấp thử thách. Thua hoặc trú bão vẫn giữ tài nguyên và tiến trình PvE.",
                            "Win to raise the difficulty. A defeat or retreat costs no resources or PvE progress.") :
                        T("Chọn đội trước khi bão đến. Đội chỉ xuất trận khi bạn ra lệnh.",
                            "Pick a team before the storm. Your dragons wait for your order.");
                    break;
                case CorePhase.Recovery:
                    total = IslandCoreState.RecoverySeconds;
                    _hint.text = T("Chờ lõi hồi phục để gọi đợt bão tiếp theo.", "Let the core recover before calling another storm.");
                    break;
                default: _hint.text = Loc.Get("ui.campaign.waiting"); break;
            }
            _progress.gameObject.SetActive(total > 0);
            if (total > 0) _progress.Set((float)remaining / total, accent);
            _notice.text = !Ctx.State.Online ? Loc.Get("ui.campaign.disconnected") :
                Blocked ? Loc.Get("ui.campaign.waiting") :
                _tending && IslandCorePresenter.HqBusy(Ctx.State) ? T("Nhà chính đang nâng cấp.", "Headquarters are upgrading.") : "";
            _notice.gameObject.SetActive(_notice.text.Length > 0);
            _last.text = IslandCorePresenter.Result(core.LastResult, Loc.Current) ?? T("Nhật ký phòng thủ", "Defence record");
            _last.color = core.LastResult == "won" ? Tokens.SuccessText :
                core.LastResult == "lost" || core.LastResult == "missed" ? Tokens.Warning : Tokens.Info;
            _stats.text = T($"Chăm lõi {core.Tended}  ·  Thắng {core.Defended}\nTrú bão {core.Sheltered}  ·  Bỏ lỡ {core.Missed}",
                $"Tended {core.Tended}  ·  Won {core.Defended}\nSheltered {core.Sheltered}  ·  Missed {core.Missed}");
        }

        void Roster(IslandState s, bool forming, long now)
        {
            _leader.gameObject.SetActive(_tending);
            if (_tending)
            {
                _title.text = T("Ai sẽ chăm lõi?", "Who will tend the core?");
                _choice.text = T("Chọn một rồng đã ăn và còn sức, hoặc tự chăm lõi.",
                    "Choose a fed dragon with energy, or tend the core yourself.");
                _leader.SetLabel((_tender == null ? "✓  " : "") + T("Tự chăm", "Tend it myself") +
                    "  ·  " + Duration(IslandCoreState.LeaderSeconds));
                _leader.SetSelected(_tender == null);
            }
            else
            {
                _title.text = forming ? T("Đội phòng thủ", "Defence team") + $"  {_team.Count}/{PveCatalog.TeamMax}" :
                    T("Đội hình trên đảo", "Island roster");
                var stage = Ctx.Rules.Pve.Get(s.Core.StageId) ??
                    Ctx.Rules.Pve.Stages[Mathf.Min(s.Core.Defended, Ctx.Rules.Pve.Stages.Count - 1)];
                _choice.text = T($"Đợt {stage.Number}  ·  Gợi ý {stage.RecTeam} rồng cấp {stage.RecLevel}",
                    $"Wave {stage.Number}  ·  Suggested team of {stage.RecTeam} at level {stage.RecLevel}");
            }
            foreach (string id in new List<string>(_rows.Keys))
            {
                if (s.Dragon(id) != null) continue;
                var old = _rows[id].pick;
                old.GetComponent<UxId>().Value = null;
                old.transform.parent.gameObject.SetActive(false);
                Destroy(old.transform.parent.gameObject);
                _rows.Remove(id);
            }
            foreach (var d in s.Dragons)
            {
                string id = d.Id;
                if (!_rows.TryGetValue(id, out var row))
                {
                    var parent = Ui.Node("Dragon", _roster);
                    Ui.Row(parent, Tokens.Space2);
                    row.portrait = Ui.Image(parent, "Portrait", Color.clear);
                    row.portrait.preserveAspect = true;
                    Ui.Size(row.portrait, 56, 56);
                    row.pick = Ui.Button(parent, ButtonKind.Secondary, "", "core.pick." + id);
                    Ui.Size(row.pick, width: Tokens.TouchMin, height: 60, flexW: 1);
                    row.pick.Clicked += () => Pick(id);
                }
                var recipe = new PortraitRecipe { SpeciesId = d.SpeciesId, Element = d.ElementPrimary, Rarity = d.Rarity, SizePx = 160 };
                if (row.key != recipe.Key)
                {
                    row.key = recipe.Key;
                    Ctx.Portraits.Request(recipe, row.portrait);
                    _rows[id] = row;
                }
                bool selected = _tending ? _tender == id : forming && _team.Contains(id);
                string reason = IslandCorePresenter.Unavailable(d, _tending, now, Loc.Current);
                string marker = !selected ? "" : _tending ? "✓  " : (_team.IndexOf(id) + 1) + ".  ";
                string details = reason ?? Loc.Get("element." + d.ElementPrimary) + " · " +
                    Loc.Format("ui.hud.level", ("n", d.Level.ToString())) + " · " +
                    (_tending ? Duration(IslandCoreState.TendSeconds) : T("Máu ", "HP ") + d.Health + "%");
                string label = marker + DragonPresenter.DisplayName(d, Loc.Current) + "\n" + details;
                if (row.pick.Label.text != label) row.pick.SetLabel(label);
                row.pick.SetSelected(selected);
                if (!_tending && !forming) reason = T("Chọn đội khi có cảnh báo bão.", "Pick your team when the storm warning starts.");
                else if (forming && !selected && _team.Count >= PveCatalog.TeamMax)
                    reason = T("Đội đã đủ. Chạm một rồng đã chọn để đổi.", "Team full. Tap a selected dragon to swap it out.");
                row.pick.SetEnabled(reason == null || selected, reason);
            }
        }

        void Pick(string id)
        {
            if (!_rows.TryGetValue(id, out var row) || !CanUse(row.pick)) return;
            var s = Ctx.State;
            var phase = s.Core.Phase(s, Ctx.Now);
            if (s.Core.StormAt != _storm || s.Dragon(id) == null) return;
            if (_tending && phase == CorePhase.Calm) _tender = id;
            else if (!_tending && (phase == CorePhase.Warning || phase == CorePhase.Storm))
            {
                if (!_team.Remove(id) && _team.Count < PveCatalog.TeamMax) _team.Add(id);
                _confirm = false;
            }
            Refresh();
        }

        string Payload(string action) => Blocked ? null :
            IslandCorePresenter.Payload(Ctx.State, Ctx.Now, action, _tender, _team);

        static void Retire(UiButton button)
        {
            if (button == null) return;
            button.GetComponent<UxId>().Value = null;
            button.gameObject.SetActive(false);
            Destroy(button.gameObject);
        }

        void Actions(CorePhase phase)
        {
            bool storm = phase == CorePhase.Storm;
            _shelter.gameObject.SetActive(storm);
            _shelter.SetLabel(_confirm ? T("Hủy", "Cancel") : T("Trú bão", "Shelter"));
            _shelter.SetEnabled(storm && !Blocked, Loc.Get("ui.campaign.waiting"));
            if (!storm && !_tending && phase != CorePhase.Warning)
            {
                Retire(_submit);
                _submit = null;
                return;
            }
            string action = _tending ? "core.tend" : _confirm ? "core.shelter" : "core.defend";
            string payload = Payload(action);
            // Never turn a held press on a different team, an earlier storm, or a disabled action into consent.
            string label = _tending ? T("Chăm lõi", "Tend core") + "  ·  " +
                Duration(_tender == null ? IslandCoreState.LeaderSeconds : IslandCoreState.TendSeconds) :
                _confirm ? T("Xác nhận trú bão", "Confirm shelter") :
                T("Phòng thủ", "Defend") + $"  ·  {_team.Count}/{PveCatalog.TeamMax}";
            var binding = (action, payload, _storm, label);
            if (_submit == null || _bound != binding)
            {
                Retire(_submit);
                _bound = binding;
                var button = _submit = Ui.Button(_chrome.PrimaryHost, ButtonKind.Primary, label, "core.submit");
                button.Clicked += () =>
                {
                    if (_submit != button || !CanUse(button) || payload == null || payload != Payload(action)) return;
                    Send(action, payload);
                };
            }
            string reason = Blocked ? Loc.Get("ui.campaign.waiting") :
                _tending && IslandCorePresenter.HqBusy(Ctx.State) ? Loc.Get("error.BUSY") :
                phase == CorePhase.Warning ? T("Chờ bão đến để xuất trận.", "Wait for the storm to arrive.") :
                !_tending && _team.Count == 0 ? Loc.Get("ui.prep.need_one") : Loc.Get("error.DRAGON_INELIGIBLE");
            _submit.SetEnabled(payload != null, reason);
        }

        void Send(string action, string payload)
        {
            string previous = Ctx.State.Core.LastId;
            Ctx.Bus.Send(action, null, "core.order", receipt =>
            {
                if (this == null || !isActiveAndEnabled || !Available || !receipt.Accepted) return;
                Refresh();
                if (action == "core.defend" && _lastId != null && _lastId != previous && CanUse(_replay))
                    Ctx.Root.Open("battle_replay?storm=" + _lastId);
            }, payload);
        }

        void BindReplay(IslandCoreState core)
        {
            string id = IslandCorePresenter.Replay(Ctx.State, core.LastId) != null ? core.LastId : null;
            if (_lastId == id) return;
            Retire(_replay);
            _lastId = id;
            if (id == null) return;
            var button = _replay = Ui.Button(_chrome.TopRight, ButtonKind.Secondary,
                T("Xem trận gần nhất", "Last defence") + "  ·  " +
                Loc.Get(core.LastBattle.Win ? "ui.result.win" : "ui.result.lose"), "core.replay");
            button.Clicked += () =>
            {
                if (button == _replay && CanUse(button) && IslandCorePresenter.Replay(Ctx.State, id) != null)
                    Ctx.Root.Open("battle_replay?storm=" + id);
            };
        }
    }
}
#endif
