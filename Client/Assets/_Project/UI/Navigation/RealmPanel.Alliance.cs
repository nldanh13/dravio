#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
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

        bool Governed => _frame?.governance?.enabled == true;
        static string RankName(int rank) => "R" + rank + " · " + Loc.Get(rank switch
        {
            5 => "ui.realm.gov.leader", 4 => "ui.realm.gov.officer", 3 => "ui.realm.gov.elite",
            2 => "ui.realm.gov.member", _ => "ui.realm.gov.recruit"
        });
        static bool HasPermission(int mask, int bit) => (mask & bit) != 0;
        void SendGov(string op, string target = null, int value = 0)
        {
            string key = op + "/" + target + "/" + value;
            if (_govDraft == null || _govKey != key)
            {
                _govKey = key;
                _govDraft = op == "set_rank" ? new GovRank { id = target, rank = value } :
                    op == "set_mask" ? new GovMask { id = target, mask = value } :
                    op == "kick" || op == "transfer" ? new GovConfirmTarget { id = target, confirmed = true } :
                    op == "disband" ? new GovConfirm { confirmed = true } : new GovRequest();
                _govDraft.op = op;
                _govDraft.requestId = Guid.NewGuid().ToString("N");
            }
            if (Send(_govDraft)) { _govConfirm = null; _signature = null; Refresh(); }
        }
        void ConfirmGov(RectTransform parent, string label, string op, string target = null, bool danger = true)
        {
            string key = op + "/" + target;
            if (_govConfirm == key)
            {
                Button(parent, Loc.Get("ui.realm.gov.confirm") + " · " + label, "gov.confirm." + key,
                    () => SendGov(op, target), false).SetDanger(danger);
                Button(parent, Loc.Get("ui.realm.gov.cancel"), "gov.cancel." + key, () =>
                { _govConfirm = null; _signature = null; Refresh(); }, false);
            }
            else Button(parent, label, "gov." + key, () =>
            { _govConfirm = key; _signature = null; Refresh(); }, false).SetDanger(danger);
        }
        void GovernanceHeading(RectTransform parent)
        {
            var g = _frame.governance;
            if (!Governed) return;
            Line(parent, RankName(g.rank), true);
            if (g.leaderAway) Line(parent, Loc.Get("ui.realm.gov.leader_away"));
            if (g.dormant) Line(parent, Loc.Get("ui.realm.gov.dormant"));
            if (g.rank == 4)
            {
                Line(parent, Loc.Format("ui.realm.gov.quota", Loc.Current,
                    ("me", g.kicksLeft.ToString()), ("guild", g.guildKicksLeft.ToString())));
                if (g.probationUntil > Now)
                    Line(parent, Loc.Format("ui.realm.gov.probation_until", Loc.Current, ("time", DateStamp(g.probationUntil))));
            }
            if (g.disbandAt > 0)
            {
                Line(parent, Loc.Format("ui.realm.gov.disband_at", Loc.Current, ("time", DateStamp(g.disbandAt))));
                if (g.rank == 5) Button(parent, Loc.Get("ui.realm.gov.cancel_disband"), "gov.cancel_disband", () => SendGov("cancel_disband"), false);
            }
            else if (g.rank == 5) ConfirmGov(parent, Loc.Get("ui.realm.gov.disband"), "disband");
        }
        void GovernanceMember(Player member, RectTransform row)
        {
            if (!Governed || member.id == _frame.me) return;
            var g = _frame.governance;
            bool leader = g.rank == 5;
            bool canKick = leader || (g.rank == 4 && HasPermission(g.mask, 1) && member.rank < 4);
            if (!leader && !canKick) return;
            Button(row, Loc.Get("ui.realm.gov.manage"), "gov.manage." + member.id, () =>
            {
                _govSelected = _govSelected == member.id ? null : member.id;
                _govConfirm = null;
                _signature = null;
                Refresh();
            }, false);
            if (_govSelected != member.id) return;
            var card = Card(_list, false);
            Line(card, member.name + " · " + RankName(member.rank));
            if (leader)
            {
                if (member.rank < 4) Button(card, Loc.Get("ui.realm.gov.promote"), "gov.up." + member.id,
                    () => SendGov("set_rank", member.id, member.rank + 1), false);
                if (member.rank > 1 && member.rank < 5) Button(card, Loc.Get("ui.realm.gov.demote"), "gov.down." + member.id,
                    () => SendGov("set_rank", member.id, member.rank - 1), false);
                if (member.rank == 4)
                {
                    Button(card, Loc.Get(HasPermission(member.mask, 1) ? "ui.realm.gov.revoke_kick" : "ui.realm.gov.grant_kick"),
                        "gov.mask.kick." + member.id, () => SendGov("set_mask", member.id, member.mask ^ 1), false);
                    Button(card, Loc.Get(HasPermission(member.mask, 2) ? "ui.realm.gov.revoke_rally" : "ui.realm.gov.grant_rally"),
                        "gov.mask.rally." + member.id, () => SendGov("set_mask", member.id, member.mask ^ 2), false);
                    if (member.seasoned) ConfirmGov(card, Loc.Get("ui.realm.gov.transfer"), "transfer", member.id);
                }
            }
            if (canKick && member.rank < 5)
            {
                if (leader || (g.probationUntil <= Now && g.kicksLeft > 0 && g.guildKicksLeft > 0))
                    ConfirmGov(card, Loc.Get("ui.realm.gov.kick"), "kick", member.id);
                else Line(card, Loc.Get(g.probationUntil > Now ? "ui.realm.gov.probation" : "ui.realm.gov.quota_error"));
            }
        }
        void GovernanceAudit()
        {
            if (!Governed || _frame.governance.rank < 4 || _frame.governanceAudit.Length == 0) return;
            Line(_list, Loc.Get("ui.realm.gov.audit"), true);
            foreach (var entry in _frame.governanceAudit)
            {
                string verb = entry.action switch
                {
                    "set_rank" => Loc.Get("ui.realm.gov.audit_rank") + " R" + entry.detail,
                    "set_mask" => Loc.Get("ui.realm.gov.audit_mask"),
                    "kick" => Loc.Get("ui.realm.gov.kick"),
                    "transfer" => Loc.Get("ui.realm.gov.transfer"),
                    "disband" => Loc.Get("ui.realm.gov.disband"),
                    "cancel_disband" => Loc.Get("ui.realm.gov.cancel_disband"),
                    "auto_successor" => Loc.Get("ui.realm.gov.auto_successor"),
                    "dormant" => Loc.Get("ui.realm.gov.dormant"),
                    "wake" => Loc.Get("ui.realm.gov.wake"),
                    _ => ""
                };
                if (verb.Length > 0) Line(_list, DateStamp(entry.at) + " · " +
                    (entry.actor ?? Loc.Get("ui.realm.gov.system")) + " · " + verb + (string.IsNullOrEmpty(entry.target) ? "" : " · " + entry.target));
            }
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
                GovernanceHeading(heading);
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
                    Line(row, member.name + (member.id == _frame.me ? T(" (bạn)", " (you)") : "") +
                        (Governed ? " · R" + member.rank : ""), true);
                    var presence = Line(row, online ? T("Trực tuyến", "Online") : T("Vắng mặt", "Away"));
                    presence.alignment = TextAnchor.MiddleRight;
                    if (member.id != _frame.me && Array.IndexOf(_frame.blocked, member.id) < 0)
                        Button(row, Loc.Get("ui.realm.block_chat"), "block." + member.id, () => Send("block", member.id), false);
                    if (online) presence.color = Tokens.On(Tokens.BgPanelOpaque, Tokens.SuccessText);
                    GovernanceMember(member, row);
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
                GovernanceAudit();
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
            MailLines();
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
                Button(_list, T("Kêu gọi tập kết", "Start rally"), "rally", () => Send("rally"))
                    .SetEnabled(!Governed || _frame.governance.rank == 5 ||
                        (_frame.governance.rank == 4 && HasPermission(_frame.governance.mask, 2)), Loc.Get("ui.realm.gov.denied"));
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
            // Người chơi để máy trên bàn canh đếm ngược tập kết: giữ sáng màn hình để không mất kết nối.
            if (left > 0) Dravio.Core.ScreenWake.Request(Time.unscaledTime, "rally_countdown");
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
