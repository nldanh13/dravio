using System;
using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    public sealed partial class WorldMapScreen
    {
        readonly List<string> _team = new List<string>();
        readonly Dictionary<string, UiButton> _fleet = new Dictionary<string, UiButton>();
        ScrollRect _panelScroll;
        RectTransform _panel;
        UiButton _send;
        (string label, string target, string confirmation, bool waiting) _actionKey;
        Text _clock;
        bool _resetPanel = true;
        string _quoteId, _recallId, _phase, _tracking;
        Action _submit;

        void BuildFlightPanel()
        {
            var body = Ui.Node("Dispatch", _detail);
            Ui.Stretch(body, 12, 12, 12, Tokens.TouchPrimary + 18);
            _panel = Ui.ScrollV(body, Tokens.Space2, out _panelScroll);
            _panelScroll.scrollSensitivity = 24;
        }

        // Unity routes a release to the object that received pointer-down. A
        // server reply must never turn a held preview press into launch consent.
        // Preserve the object for ordinary refreshes of the same action.
        void BindAction(string label, string confirmation)
        {
            var key = (label, _selected, confirmation, confirmation != null && Blocked);
            if (_send != null)
            {
                if (_actionKey == key) return;
                _send.GetComponent<UxId>().Value = null;
                _send.gameObject.SetActive(false);
                Destroy(_send.gameObject);
            }
            _actionKey = key;
            var button = _send = Ui.Button(_detail, ButtonKind.Primary, label, "world.send");
            Ui.Place((RectTransform)button.transform, Ui.BottomCenter, new Vector2(0, 8),
                new Vector2(DetailW - 24, Tokens.TouchPrimary));
            button.Clicked += () =>
            {
                if (isActiveAndEnabled && button == _send && button.isActiveAndEnabled &&
                    button.Interactable && !Blocked && WorldMapPresenter.Available(Ctx.State))
                    _submit?.Invoke();
            };
        }

        bool Blocked => Ctx.CampaignBusy || !Ctx.State.Online || Ctx.State.Syncing;

        Text Line(string key, string text, Color tint, bool bold = false)
        {
            var label = Ui.Text(_panel, key, text, bold ? Tokens.TypeBody : Tokens.TypeCaption,
                tint, TextAnchor.MiddleLeft, true, bold ? FontStyle.Bold : FontStyle.Normal);
            UxId.Tag(label.gameObject, "world.detail." + key);
            return label;
        }

        void ActionBar(string text, Action submit, string reason = null, string confirmation = null)
        {
            BindAction(text, confirmation);
            _submit = submit;
            _send.SetEnabled(submit != null && !Blocked, Blocked ? Loc.Get("ui.campaign.waiting") : reason);
        }

        Expedition CurrentQuote()
        {
            var quote = Ctx.State.World.Preview;
            if (_quoteId == null || quote?.Id != _quoteId || quote.PoiId != _selected ||
                quote.DragonIds.Length != _team.Count) return null;
            for (int i = 0; i < _team.Count; i++) if (_team[i] != quote.DragonIds[i]) return null;
            return quote;
        }

        void RefreshFlightPlan()
        {
            if (_resetPanel)
            {
                _panelScroll.StopMovement();
                _panel.anchoredPosition = Vector2.zero;
                _resetPanel = false;
            }
            Pve.Clear(_panel);
            _clock = null;
            _fleet.Clear();
            _tracking = null;
            var s = Ctx.State;
            var w = s.World;
            var poi = Catalog.Get(_selected);
            var d = _vm.Detail;
            Line("name", d.NameText, Tokens.TextPrimary, true);
            if (poi.Id == WorldMapPresenter.HomeId)
            {
                BuildHarbour();
                return;
            }

            Line("kind", d.KindText, Tokens.TextSecondary);
            var active = w.Missions.Find(m => m.PoiId == _selected);
            if (active != null)
            {
                Track(active);
                return;
            }
            _recallId = null;
            if (w.LastReturn?.PoiId == poi.Id) Report(w.LastReturn);
            string mode = WorldMapPresenter.MissionType(s, poi);
            if (mode == null)
            {
                Line("gate", poi.MinHq > s.Account.HqLevel ? d.Lines[d.Lines.Count - 1] :
                    poi.Type == "resource" ? T("Cần nghiên cứu thăm dò.", "Exploration research required.") :
                    T("Đã ghi vào hải đồ.", "Charted."), Tokens.Warning);
                HarbourAction();
                return;
            }

            string purpose = mode == "scout" ? T("Trinh sát", "Scout") : mode == "gather" ?
                T("Khai thác", "Gather") : T("Săn quái", "Hunt");
            if (mode == "combat")
                Line("practice", T("Giao đấu luyện tập, không nhận thưởng.", "Practice battle without rewards."), Tokens.Info);
            string block = Unavailable(mode);
            if (block != null)
            {
                Line("unavailable", block, Tokens.Warning);
                HarbourAction();
                return;
            }

            _team.RemoveAll(id => !Expeditions.Eligible(s.Dragon(id), Ctx.Now));
            var quote = CurrentQuote();
            if (quote != null)
            {
                BuildQuote(quote, purpose);
                return;
            }
            if (d.Lines.Count > 1)
                Line("range", string.Join(" · ", d.Lines.GetRange(0, d.Lines.Count - 1)), Tokens.TextSecondary);
            int limit = mode == "scout" ? 1 : mode == "combat" ? PveCatalog.TeamMax : Expeditions.TeamLimit(s.Account.HqLevel);
            Line("team", purpose + $"  ·  {_team.Count}/{limit}", Tokens.Info, true);
            int ready = 0;
            foreach (var dragon in s.Dragons) if (Expeditions.Eligible(dragon, Ctx.Now)) ready++;
            if (ready == 0)
                Line("empty", T("Cần rồng rảnh từ tuổi thiếu niên, ít nhất 40 sức khỏe và 40 năng lượng.",
                    "Choose an idle juvenile or adult with 40+ health and energy."), Tokens.Warning);
            foreach (var dragon in s.Dragons)
            {
                string id = dragon.Id;
                bool selected = _team.Contains(id);
                if (!Expeditions.Eligible(dragon, Ctx.Now)) continue;
                var pick = Ui.Button(_panel, ButtonKind.Flat,
                    (selected ? "✓  " : "") + DragonPresenter.DisplayName(dragon, Loc.Current) + " · " +
                    Loc.Format("ui.hud.level", ("n", dragon.Level.ToString())) + "\n" +
                    Loc.Get("ui.bio.energy") + " " + dragon.Energy, "world.pick." + id);
                pick.SetSelected(selected);
                pick.SetEnabled(selected || _team.Count < limit || limit == 1, T("Đoàn đã đủ rồng.", "Team is full."));
                pick.Clicked += () =>
                {
                    if (Blocked || !pick.isActiveAndEnabled || !pick.Interactable) return;
                    if (!_team.Remove(id))
                    {
                        if (limit == 1) _team.Clear();
                        if (_team.Count < limit) _team.Add(id);
                    }
                    Redraw();
                };
            }
            Action preview = () => Send("mission.preview", poi.Id,
                "poi_id=" + poi.Id + "&dragon_ids=" + string.Join(",", _team) + "&mission_type=" + mode);
            ActionBar(T("Xem lộ trình", "Plan flight"), _team.Count > 0 ? preview : null,
                T("Chọn rồng trước.", "Choose a dragon first."));
        }

        string Unavailable(string mode)
        {
            var s = Ctx.State;
            var flights = s.World.Missions;
            if (mode == "gather")
            {
                if (s.World.Stock(_selected, Ctx.Now) <= 0)
                {
                    _waitingOnNode = true;
                    return T("Mỏ đang hồi phục.", "This resource node is replenishing.");
                }
                if (flights.FindAll(m => m.Resource != null).Count >= Expeditions.Slots(s.Account.HqLevel))
                    return T("Đã dùng hết lượt điều đoàn khai thác.", "All gathering slots are in use.");
            }
            if (mode == "combat" && flights.Exists(m => m.StageId != null))
                return T("Đã có đoàn săn quái.", "A hunt is underway.");
            if (mode == "scout" && flights.Exists(m => m.Resource == null && m.StageId == null))
                return T("Rồng trinh sát đang làm nhiệm vụ.", "Your scout is away.");
            return null;
        }

        string Team(Expedition f)
        {
            var names = new List<string>();
            foreach (string id in f.DragonIds)
            {
                var dragon = Ctx.State.Dragon(id);
                if (dragon != null) names.Add(DragonPresenter.DisplayName(dragon, Loc.Current));
            }
            return string.Join(", ", names);
        }

        static string Cargo(Expedition f, long count) =>
            Fmt.Number(count, NumberStyle.Full, Loc.Current) + " " + Loc.Get("res." + f.Resource);

        void BuildQuote(Expedition q, string purpose)
        {
            Line("party", purpose + " · " + Team(q), Tokens.TextPrimary, true);
            Line("cost", T("Năng lượng mỗi rồng", "Energy per dragon") + "  " + q.EnergyCost, Tokens.Warning);
            Line("travel", T("Bay đến", "Outbound") + "  " + Fmt.Duration(q.ArriveAt - q.StartAt, Loc.Current) +
                " · " + T("Cả chuyến", "Round trip") + "  " + Fmt.Duration(q.HomeAt - q.StartAt, Loc.Current), Tokens.TextPrimary);
            if (q.Resource != null)
                Line("cargo", T("Dự kiến mang về ", "Expected cargo  ") + Cargo(q, q.Cargo), Tokens.SuccessText, true);
            var edit = Ui.Button(_panel, ButtonKind.Secondary, T("Đổi đội", "Edit team"), "world.edit");
            edit.Clicked += () => { if (!Blocked) { _quoteId = null; _resetPanel = true; Redraw(); } };
            ActionBar(T("Cất cánh", "Launch"), () => Send("mission.start", q.Id, "preview_id=" + q.Id),
                confirmation: q.Id);
        }

        void Send(string endpoint, string id, string payload)
        {
            if (Blocked || !Ctx.Campaign || !WorldMapPresenter.Available(Ctx.State)) return;
            string poi = _selected;
            Ctx.Bus.Send(endpoint, id, "world.dispatch", receipt =>
            {
                if (this == null || !isActiveAndEnabled || poi != _selected) return;
                _quoteId = receipt.Accepted && endpoint == "mission.preview" ? Ctx.State.World.Preview?.Id : null;
                _recallId = null;
                if (endpoint == "mission.start" && receipt.Accepted) _team.Clear();
                _resetPanel = true;
                Redraw();
            }, payload);
        }

        void HarbourAction() => ActionBar(T("Về bến", "Harbour"), () => Select(WorldMapPresenter.HomeId, true));

        void BuildHarbour()
        {
            var w = Ctx.State.World;
            Line("fleet", T("Đoàn đang bay", "Active trips") + " · " + w.Missions.Count, Tokens.Info, true);
            foreach (var flight in w.Missions)
            {
                string target = flight.PoiId;
                var row = Ui.Button(_panel, ButtonKind.Secondary, "", "world.trip." + flight.Id);
                row.Clicked += () => Select(target, true);
                _fleet.Add(flight.Id, row);
            }
            if (w.LastReturn != null) Report(w.LastReturn);
            if (w.Missions.Count == 0)
                Line("hint", T("Chạm vùng mây có dấu hỏi để cử rồng trinh sát. Khi thấy mỏ, chọn lại để khai thác.",
                    "Tap a cloud to scout it. Select a discovered resource node to gather."), Tokens.TextSecondary);
            ActionBar(T("Trở lại đảo", "Back to island"), Ctx.Root.CloseAllScreens);
            UpdateTimers();
        }

        void Report(Expedition f)
        {
            var node = _vm.Nodes.Find(n => n.Id == f.PoiId);
            string result = f.Resource != null ? Cargo(f, f.Cargo) :
                f.StageId != null ? (f.Won ? Loc.Get("ui.result.win") : Loc.Get("ui.result.lose")) :
                f.ReturnAt < f.ArriveAt ? T("Đã gọi về", "Recalled") : T("Đã khám phá", "Charted");
            Line("return", T("Vừa về bến", "Last return") + " · " + node.NameText + "\n" + result, Tokens.SuccessText);
            if (f.Battle?.Log.Count > 0)
            {
                var replay = Ui.Button(_panel, ButtonKind.Secondary, Loc.Get("ui.history.play"), "world.replay");
                replay.Clicked += () =>
                {
                    if (replay.isActiveAndEnabled && Ctx.State.World.LastReturn?.Id == f.Id)
                        Ctx.Root.Open("battle_replay?flight=" + f.Id);
                };
            }
        }

        void Track(Expedition f)
        {
            _tracking = f.Id;
            _phase = f.Phase(Ctx.Now);
            Line("party", Team(f), Tokens.TextPrimary, true);
            _clock = Line("clock", "", Tokens.Info, true);
            if (f.Resource != null) Line("deposit", T("Hàng tự nhập kho khi về đảo.",
                "Cargo is deposited on return."), Tokens.TextSecondary);
            if (_phase == "returning" || _phase == "completed") HarbourAction();
            else if (_recallId == f.Id)
            {
                Line("confirm", T("Gọi về ngay sẽ kết thúc nhiệm vụ sớm.", "Recall ends the mission early."), Tokens.Warning);
                var cancel = Ui.Button(_panel, ButtonKind.Secondary, T("Tiếp tục chuyến", "Keep flying"), "world.cancel");
                cancel.Clicked += () => { _recallId = null; Redraw(); };
                ActionBar(T("Xác nhận gọi về", "Confirm recall"), () => Send("mission.recall", f.Id, "mission_id=" + f.Id),
                    confirmation: f.Id);
            }
            else ActionBar(T("Gọi về", "Recall"), () => { _recallId = f.Id; _resetPanel = true; Redraw(); });
            UpdateTimers();
        }

        void UpdateTimers()
        {
            long now = Ctx.Now;
            foreach (var flight in Ctx.State.World.Missions)
            {
                string phase = flight.Phase(now);
                if (_tracking == flight.Id && _phase != phase) { Redraw(); return; }
                string status = phase == "outbound" ? T("Đang bay", "Outbound") :
                    phase == "working" ? T("Đang khai thác", "Gathering") :
                    phase == "returning" ? T("Đang về", "Returning") : T("Chờ cập nhật", "Awaiting update");
                string eta = Fmt.Countdown(flight.HomeAt - now, Loc.Current);
                if (_tracking == flight.Id && _clock != null)
                {
                    string detail = status;
                    if (phase == "outbound") detail += "  " + Fmt.Countdown(flight.ArriveAt - now, Loc.Current);
                    if (flight.Resource != null) detail += "\n" + Cargo(flight, flight.Gathered(now));
                    _clock.text = detail + "\n" + T("Về bến sau ", "Home in ") + eta;
                }
                if (_fleet.TryGetValue(flight.Id, out var row))
                    row.SetLabel(_vm.Nodes.Find(n => n.Id == flight.PoiId).NameText + "\n" + status + " · " + eta);
            }
        }
    }
}
