#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using Dravio.Core.Text;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Navigation
{
    public sealed partial class RealmPanel
    {
        // Canonical wire phrases stay compatible with old servers/clients.
        static readonly string[] Phrases = { "Xin chào!", "Cùng tập kết nhé!", "Tôi sẵn sàng!", "Cảm ơn!" };
        static readonly string[] PhraseKeys = { "ui.realm.preset.hello", "ui.realm.preset.rally", "ui.realm.preset.ready", "ui.realm.preset.thanks" };
        static string LocalPhrase(string wire)
        {
            int index = Array.IndexOf(Phrases, wire);
            return index < 0 ? wire : Loc.Get(PhraseKeys[index]);
        }
        bool Joined => !string.IsNullOrEmpty(_frame.guildId);
        bool HasInvite => !string.IsNullOrEmpty(_frame.incoming);
        string _composer;
        InputField _field;
        Text _clock;
        bool _ready;

        // Do not replace an active text field when another player sends a message.
        void Compose()
        {
            string mode = null;
            if (_frame != null && _frame.hq >= 5)
            {
                if (_page == Page.Guild && !Joined) mode = "create";
                if (_page == Page.Chat && Joined) mode = _frame.freeChat ? "chat" : "preset";
            }
            if (_composer == mode)
            {
                if (_field != null && mode == "chat" && _draft == "") _field.text = "";
                return;
            }
            _composer = mode;
            _field = null;
            Clear(_footer);
            _footer.gameObject.SetActive(mode != null);
            int height = mode == "preset" ? 104 : 48;
            Band(_footer, 26, height, true);
            _area.offsetMin = new Vector2(0, mode == null ? 26 : 34 + height);
            if (mode == null) return;

            if (mode == "preset")
            {
                for (int i = 0; i < Phrases.Length; i++)
                {
                    string phrase = Phrases[i];
                    var b = Button(_footer, LocalPhrase(phrase), "preset." + i, () => Send(new ChatRequest { op = "chat", text = phrase }), false);
                    var r = (RectTransform)b.transform;
                    Band(r, i / 2 * 56, 48);
                    r.anchorMin = new Vector2(i % 2 * .5f, 1);
                    r.anchorMax = new Vector2(i % 2 * .5f + .5f, 1);
                    r.offsetMin += new Vector2(3, 0);
                    r.offsetMax -= new Vector2(3, 0);
                }
                return;
            }

            bool chat = mode == "chat";
            var box = Ui.Image(_footer, "Input", Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            Ui.Stretch(box.rectTransform, 0, 140);
            UxId.Tag(box.gameObject, "realm." + mode + ".field");
            var label = Ui.Text(box.transform, "Text", "", Tokens.TypeBody, Tokens.TextPrimary);
            string hint = chat ? T("Tin nhắn liên minh", "Alliance message") : T("Tên liên minh, 3–24 ký tự", "Alliance name, 3–24 characters");
            var prompt = Ui.Text(box.transform, "Prompt", hint, Tokens.TypeBody, Tokens.TextSecondary);
            Fit(prompt);
            Ui.Stretch(prompt.rectTransform, 10, 10);
            Ui.Stretch(label.rectTransform, 10, 10);
            _field = box.gameObject.AddComponent<InputField>();
            _field.textComponent = label;
            _field.placeholder = prompt;
            _field.lineType = InputField.LineType.SingleLine;
            _field.characterLimit = chat ? 200 : 24;
            _field.text = chat ? _draft : _newGuild;
            _field.onValueChanged.AddListener(value => { if (chat) _draft = value; else _newGuild = value; });
            var submit = Button(_footer, chat ? T("Gửi", "Send") : T("Thành lập", "Create"), mode, () =>
            {
                if (string.IsNullOrWhiteSpace(_field.text))
                {
                    _field.ActivateInputField();
                    return;
                }
                if (chat) Send(new ChatRequest { op = "chat", text = _draft });
                else Send(new CreateRequest { op = "create", name = _newGuild });
            });
            Ui.Place((RectTransform)submit.transform, Ui.MiddleRight, Vector2.zero, new Vector2(132, 48));
        }

        bool NeedsGuild()
        {
            if (_frame.hq < 5)
            {
                Line(_list, T("Nâng Nhà chính lên cấp 5 để mở liên minh, trò chuyện và tập kết.",
                              "Upgrade your HQ to level 5 for alliances, chat and rallies."), true);
                return true;
            }
            if (Joined || _page == Page.Guild) return false;
            Line(_list, T("Hãy tìm đồng đội hoặc lập liên minh của bạn.", "Find allies or form your own alliance."), true);
            Button(_list, T("Xem liên minh", "Find an alliance"), "browse", () => SelectPage(Page.Guild));
            return true;
        }

        void GuildView()
        {
            if (NeedsGuild()) return;
            if (_frame.blocked.Length > 0)
            {
                Line(_list, Loc.Get("ui.realm.blocked_chat"), true);
                foreach (string target in _frame.blocked)
                {
                    var row = Card(_list);
                    var member = Array.Find(_frame.members, m => m.id == target);
                    Line(row, member?.name ?? Loc.Get("ui.realm.blocked_player"));
                    Button(row, Loc.Get("ui.realm.unblock"), "unblock." + target, () => Send("unblock", target), false);
                }
            }
            if (Joined)
            {
                var heading = Card(_list);
                Line(heading, _frame.guildName + "   •   " + _frame.members.Length + "/30", true);
                if (_confirmLeave)
                {
                    Button(heading, T("Ở lại", "Stay"), "cancel", () => { _confirmLeave = false; Refresh(); }, false);
                    Button(heading, T("Rời nhóm", "Leave"), "confirm", () => Send("leave")).SetDanger(true);
                    Line(_list, T("Rời liên minh sẽ buộc bạn chờ 24 giờ trước khi gia nhập hoặc tạo liên minh mới.",
                                  "After leaving, you must wait 24 hours to join or create another alliance."));
                }
                else Button(heading, T("Rời nhóm", "Leave"), "leave", () => { _confirmLeave = true; Refresh(); }, false);
                foreach (var member in _frame.members)
                {
                    var row = Ui.Node("Member", _list);
                    Ui.Row(row, 8);
                    bool online = PlayerById(member.id) != null;
                    Line(row, member.name + (member.id == _frame.me ? T(" (bạn)", " (you)") : ""), true);
                    var presence = Line(row, online ? T("Trực tuyến", "Online") : T("Vắng mặt", "Away"));
                    presence.alignment = TextAnchor.MiddleRight;
                    if (member.id != _frame.me && Array.IndexOf(_frame.blocked, member.id) < 0)
                        Button(row, Loc.Get("ui.realm.block_chat"), "block." + member.id, () => Send("block", member.id), false);
                    if (online) presence.color = Tokens.On(Tokens.BgPanelOpaque, Tokens.SuccessText);
                }
                if (_frame.guildLog.Length > 0)
                {
                    Line(_list, Loc.Get("ui.realm.guild_log"), true);
                    foreach (var entry in _frame.guildLog)
                    {
                        string verb = entry.action == "create" ? Loc.Get("ui.realm.log.create") :
                            entry.action == "join" ? Loc.Get("ui.realm.log.join") :
                            entry.action == "leave" ? Loc.Get("ui.realm.log.leave") : "";
                        if (verb.Length > 0) Line(_list, DateStamp(entry.at) + " · " + entry.name + " · " + verb);
                    }
                }
                return;
            }
            Line(_list, T("Gia nhập liên minh hoặc nhập tên để lập nhóm mới.", "Join an alliance or enter a name to create one."), true);
            if (_frame.guilds.Length == 0)
                Line(_list, T("Chưa có liên minh tại đây.", "No alliances in this kingdom yet."));
            int index = 0;
            foreach (var guild in _frame.guilds)
            {
                var row = Card(_list);
                Line(row, guild.name + "   •   " + guild.count + "/30", true);
                Button(row, T("Gia nhập", "Join"), "join." + index++, () => Send("join", guild.id))
                    .SetEnabled(guild.count < 30, T("Liên minh đã đủ thành viên", "Alliance is full"));
            }
        }

        static string DateStamp(long unix) => unix < 0 || unix > 253402300799L ? "" :
            DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime.ToString("g");

        static string TicketCaption(string category)
        {
            switch (category)
            {
                case "account": return Loc.Get("ui.realm.cs.account");
                case "progress": return Loc.Get("ui.realm.cs.progress");
                case "connection": return Loc.Get("ui.realm.cs.connection");
                case "other": return Loc.Get("ui.realm.cs.other");
                default: return Loc.Get("ui.realm.cs.other");
            }
        }

        void SupportView()
        {
            Line(_list, Loc.Get("ui.realm.cs.title"), true);
            if (!_frame.supportAvailable)
            {
                Line(_list, Loc.Get("ui.realm.cs.unavailable"));
                return;
            }
            Line(_list, Loc.Get("ui.realm.cs.privacy"));
            foreach (var category in new[] { "account", "progress", "connection", "other" })
            {
                string chosen = category;
                Button(_list, TicketCaption(chosen), "ticket." + chosen, () =>
                {
                    // Re-use the same request after a broken connection and
                    // lost ACK. The server scopes the key to this account.
                    if (_ticketDraft == null || _ticketDraft.category != chosen)
                        _ticketDraft = new TicketRequest { op = "ticket", id = Guid.NewGuid().ToString("N"), category = chosen };
                    Send(_ticketDraft);
                }, false);
            }
            Line(_list, Loc.Get("ui.realm.cs.recent"), true);
            foreach (var ticket in _frame.tickets)
            {
                var row = Card(_list, false);
                Line(row, TicketCaption(ticket.category) + " · " + DateStamp(ticket.at), true);
                Line(row, ticket.id);
                Button(row, Loc.Get("ui.set.copy"), "ticket.copy." + ticket.id, () => GUIUtility.systemCopyBuffer = ticket.id, false);
            }
        }

        void ChatView()
        {
            if (NeedsGuild()) return;
            Line(_list, _frame.guildName + "   •   " + (_frame.freeChat
                ? T("Giữ kín thông tin cá nhân. Mỗi tin cách nhau 5 giây.", "Keep personal details private. Wait 5 seconds between messages.")
                : T("Chọn câu có sẵn. Mỗi tin cách nhau 5 giây.", "Use a quick reply. Wait 5 seconds between messages.")));
            foreach (var entry in _frame.chat)
            {
                var bubble = Card(_list, false);
                var sender = Line(bubble, entry.name + "    " + Stamp(entry.at), true);
                sender.color = Tokens.On(Tokens.BgRaised, Tokens.Info);
                Line(bubble, LocalPhrase(entry.text)).color = Tokens.TextPrimary;
                if (!string.IsNullOrEmpty(entry.id) && entry.sender != _frame.me)
                    Button(bubble, Loc.Get("ui.realm.report"), "report." + entry.id, () => Send("report", entry.id), false);
            }
        }

        static string Stamp(long unix) => unix < 0 || unix > 253402300799L ? "" :
            DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime.ToString("HH:mm");

        void BeaconView()
        {
            var contest = _frame.contest;
            if (contest == null) return;
            var card = Card(_list);
            Line(card, T("Hải đăng Mầm Xanh · Tranh điểm thử nghiệm", "Sprout Beacon · Test contest"), true);
            Line(card, T("Mỗi vòng 5 phút, đăng ký một đội từ hồ sơ máy chủ. Liên minh nhiều đội nhất thắng; không điều rồng thật, không có thưởng.",
                "Five-minute rounds, one server-snapshot team per account. Most teams wins; no real deployment or rewards."));
            if (contest.closed)
            {
                // Include the date: the next window can be tomorrow or later.
                string opens = contest.nextOpensAt > 0 && contest.nextOpensAt <= 253402300799L
                    ? DateTimeOffset.FromUnixTimeSeconds(contest.nextOpensAt).LocalDateTime.ToString("g") : "—";
                Line(card, Loc.Format("ui.realm.beacon.closed", Loc.Current, ("time", opens)), true);
                return;
            }
            Line(card, T("Kết thúc lúc ", "Ends at ") + Stamp(contest.endsAt));
            if (!string.IsNullOrEmpty(contest.winner))
                Line(card, T("Vòng trước: ", "Previous round: ") + contest.winner, true);
            foreach (var score in contest.scores)
                Line(card, score.name + "   •   " + score.count + T(" đội", " teams"), score.id == _frame.guildId);
            if (contest.joined) Line(card, T("Đã gửi đội trong vòng này.", "Team submitted this round."), true);
            else Button(card, T("Đăng ký đội giữ điểm", "Register a team"), "beacon", () => Send("beacon", contest.id))
                .SetEnabled(contest.endsAt > Now, T("Chờ đồng bộ vòng mới", "Waiting for the next round"));
        }

        void RallyReports()
        {
            if (_frame.rallyReports.Length == 0) return;
            Line(_list, Loc.Get("ui.realm.raid_reports.title"), true);
            foreach (var report in _frame.rallyReports)
            {
                var card = Card(_list, false);
                string result = report.turns == 0 ? Loc.Get("ui.realm.raid_reports.shield") : report.win
                    ? Loc.Format("ui.realm.raid_reports.win", Loc.Current, ("n", report.turns.ToString()))
                    : Loc.Format("ui.realm.raid_reports.loss", Loc.Current, ("n", report.hp.ToString()));
                var title = Line(card, result, true);
                UxId.Tag(title.gameObject, "realm.raid_report." + report.id);
                string date = report.at > 0 && report.at <= 253402300799L
                    ? DateTimeOffset.FromUnixTimeSeconds(report.at).LocalDateTime.ToString("g") : "—";
                Line(card, Loc.Format("ui.realm.raid_reports.meta", Loc.Current, ("time", date), ("n", report.teams.ToString())));
            }
        }

        void RallyView()
        {
            _clock = null;
            if (NeedsGuild()) { RallyReports(); return; }
            BeaconView();
            Line(_list, _frame.guildName + T("   •   Công phá pháo đài", "   •   Fortress assault"), true);
            Line(_list, T("Tập kết trong 60 giây. Cần ít nhất hai đội với tổng lực chiến từ 450. Không mất tài nguyên, không có thưởng.",
                          "Rally for 60 seconds. Bring at least two teams with 450 combined power. No cost or rewards."));
            var raid = _frame.rally;
            if (raid == null || raid.finished)
            {
                if (raid != null) Line(Card(_list, false), raid.result, true);
                Button(_list, T("Kêu gọi tập kết", "Start rally"), "rally", () => Send("rally"));
                RallyReports();
                return;
            }
            var card = Card(_list);
            _clock = Line(card, "", true);
            _ready = raid.endsAt <= Now;
            if (_ready) Button(card, T("Xem kết quả", "Resolve"), "resolve", () => Send("resolve", raid.id));
            else if (raid.joined) Line(card, T("Đã tham gia", "Joined")).alignment = TextAnchor.MiddleRight;
            else Button(card, T("Tham gia", "Join rally"), "support", () => Send("support", raid.id));
            Countdown();
            RallyReports();
        }

        long _clockSecond = -1;
        void Countdown()
        {
            if (_clock == null || _frame.rally == null) return;
            var raid = _frame.rally;
            long left = Math.Max(0L, (long)Math.Ceiling(raid.endsAt - Now));
            if (left == 0 && !_ready)
            {
                _signature = null;
                Refresh();
                return;
            }
            if (left == _clockSecond && _clock.text.Length > 0) return;
            _clockSecond = left;
            _clock.text = raid.count + T(" đội   •   ", " teams   •   ") +
                (left == 0 ? T("Đã xuất kích", "Deployed") : left + T(" giây", "s"));
        }
    }
}
#endif
