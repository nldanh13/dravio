#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using UnityEngine;
using Dravio.Core.Text;
using Dravio.UI.Theme;

namespace Dravio.UI.Navigation
{
    public sealed partial class RealmPanel
    {
        // Use operation-specific payloads. No local power, timers, outcome,
        // player identity or roster are accepted by the realm.
        [Serializable] class ActionRequest { public string op; }
        [Serializable] sealed class TargetRequest : ActionRequest { public string id; }
        [Serializable] sealed class CreateRequest : ActionRequest { public string name; }
        [Serializable] sealed class ChatRequest : ActionRequest { public string text; }
        [Serializable] sealed class TicketRequest : ActionRequest { public string id, category; }
        TicketRequest _ticketDraft;
        [Serializable] class GovRequest : ActionRequest { public string requestId; }
        [Serializable] class GovTarget : GovRequest { public string id; }
        [Serializable] sealed class GovRank : GovTarget { public int rank; }
        [Serializable] sealed class GovMask : GovTarget { public int mask; }
        [Serializable] sealed class GovConfirmTarget : GovTarget { public bool confirmed; }
        [Serializable] sealed class GovConfirm : GovRequest { public bool confirmed; }
        GovRequest _govDraft;
        string _govKey, _govConfirm, _govSelected;

        [Serializable] sealed class WatchRequest : ActionRequest { public int x, y; }

#pragma warning disable 0649 // JsonUtility reads server-owned projections.
        [Serializable] sealed class Player { public string id, name; public int power, hq, rank, mask; public bool seasoned; public long probationUntil; }
        [Serializable] sealed class Guild { public string id, name; public int count; }
        [Serializable] sealed class Message { public string id, sender, name, text; public long at; }
        [Serializable] sealed class RallyReport { public string id; public long at; public bool win; public int turns, hp, teams; }
        [Serializable] sealed class GuildEvent { public string name, action; public long at; }
        [Serializable] sealed class Governance
        {
            public bool enabled, leaderAway, dormant;
            public int rank, mask, kicksLeft, guildKicksLeft;
            public long probationUntil, disbandAt;
        }
        [Serializable] sealed class GovernanceEvent
        {
            public string id, actor, target, action;
            public int detail;
            public long at;
        }
        [Serializable] sealed class Ticket { public string id, category; public long at; }
        [Serializable] sealed class Rally
        {
            public string id, result;
            public int count;
            public long endsAt;
            public bool joined, finished;
        }
        [Serializable] sealed class Contest
        {
            public string id, winner;
            public long endsAt, nextOpensAt;
            public bool joined, closed;
            public Guild[] scores;
        }
        [Serializable] sealed class Duel
        {
            public string id, enemy;
            public bool win;
            public long at;
            public Round[] rounds;
        }
        [Serializable] sealed class Round { public int left, right; }
        [Serializable] sealed class Site
        {
            public string name, type, resource;
            public int x, y;
            public long stock;
        }
        [Serializable] sealed class Actor
        {
            public string name;
            public bool npc;
            public float x, y, toX, toY;
            public long startAt, endAt;
        }
        [Serializable] sealed class Frame
        {
            public string op, ack, me, text, code, incoming, outgoing, guildId, guildName;
            public long now;
            public WatchRequest watch;
            public int hq, unread;
            public bool freeChat, supportAvailable;
            public string ticketReceipt;
            public Ticket[] tickets;
            public ConfigBeat config;
            public Mail[] mail;
            public GuildEvent[] guildLog;
            public Governance governance;
            public GovernanceEvent[] governanceAudit;
            public Player[] players;
            public Guild[] guilds;
            public Player[] members;
            public Message[] chat;
            public string[] blocked;
            public Rally rally;
            public RallyReport[] rallyReports;
            public Contest contest;
            public Duel duel;
            public Actor[] actors;
            public Site[] sites;
        }
#pragma warning restore 0649

        string ContentKey()
        {
            var visible = new Frame { hq = _frame.hq, guildId = _frame.guildId, guildName = _frame.guildName };
            switch (_page)
            {
                case Page.Sea:
                    visible.actors = _frame.actors;
                    visible.sites = _frame.sites;
                    break;
                case Page.Duel:
                    visible.players = _frame.players;
                    visible.incoming = _frame.incoming;
                    visible.outgoing = _frame.outgoing;
                    visible.duel = _frame.duel;
                    break;
                case Page.Guild:
                    visible.blocked = _frame.blocked;
                    if (Joined) { visible.members = _frame.members; visible.players = _frame.players; visible.guildLog = _frame.guildLog; visible.governance = _frame.governance; visible.governanceAudit = _frame.governanceAudit; }
                    else visible.guilds = _frame.guilds;
                    break;
                case Page.Chat:
                    visible.blocked = _frame.blocked;
                    visible.freeChat = _frame.freeChat;
                    visible.chat = _frame.chat;
                    break;
                case Page.Support:
                    visible.supportAvailable = _frame.supportAvailable;
                    visible.tickets = _frame.tickets;
                    break;
                case Page.Rally:
                    visible.rally = _frame.rally;
                    visible.governance = _frame.governance;
                    visible.rallyReports = _frame.rallyReports;
                    visible.contest = _frame.contest;
                    break;
            }
            return JsonUtility.ToJson(visible) + _confirmLeave + _govConfirm + _govSelected + "/" + _x + "/" + _y;
        }

        void Receive(string json)
        {
            Frame next;
            try { next = JsonUtility.FromJson<Frame>(json); }
            catch (ArgumentException) { _wire.Dispose(); return; }
            if (next?.op == "error")
            {
                if (next.ack == _pending?.op)
                {
                    if (_pending is GovRequest) { _govDraft = null; _govKey = null; _govConfirm = null; }
                    _pending = null;
                }
                if (next.code == "CONFIG_UPDATE_REQUIRED")
                {
                    // The realm retired this balance version; switch and reconnect.
                    ObserveConfig(next.config);
                    ForceConfig();
                    Notice(Loc.Get("ui.realm.config_updated"));
                    return;
                }
                if (next.code == "CLIENT_UPDATE_REQUIRED")
                {
                    _updateRequired = true;
                    _retries = 4;
                    Notice(Loc.Get("ui.realm.update_required"), true);
                }
                else
                {
                    string key = next.code == "ERR_PROBATION_ACTIVE" ? "ui.realm.gov.probation" :
                        next.code == "ERR_DAILY_KICK_QUOTA" ? "ui.realm.gov.quota_error" :
                        next.code == "ERR_ALLIANCE_PERMISSION" ? "ui.realm.gov.denied" : null;
                    Notice(key == null ? next.text : Loc.Get(key), true);
                }
                if (_frame == null) _wire.Dispose();
                return;
            }
            if (next?.op != "state" || string.IsNullOrEmpty(next.me) || next.now <= 0 ||
                (_frame != null && next.me != _frame.me))
            {
                _wire.Dispose();
                return;
            }

            next.players ??= Array.Empty<Player>();
            next.guilds ??= Array.Empty<Guild>();
            next.members ??= Array.Empty<Player>();
            next.chat ??= Array.Empty<Message>();
            next.guildLog ??= Array.Empty<GuildEvent>();
            next.governanceAudit ??= Array.Empty<GovernanceEvent>();
            next.rallyReports ??= Array.Empty<RallyReport>();
            next.tickets ??= Array.Empty<Ticket>();
            next.mail ??= Array.Empty<Mail>();
            ObserveConfig(next.config);
            next.blocked ??= Array.Empty<string>();
            next.actors ??= Array.Empty<Actor>();
            next.sites ??= Array.Empty<Site>();
            if (next.watch != null) { _x = next.watch.x; _y = next.watch.y; }
            if (string.IsNullOrEmpty(next.contest?.id)) next.contest = null;
            else next.contest.scores ??= Array.Empty<Guild>();
            if (string.IsNullOrEmpty(next.rally?.id)) next.rally = null;
            if (string.IsNullOrEmpty(next.duel?.id)) next.duel = null;
            if (_pending != null && next.ack == _pending.op)
            {
                if (_pending is ChatRequest chat && _draft == chat.text)
                {
                    _draft = "";
                    if (_composer == "chat" && _field != null) _field.text = "";
                }
                if (_pending is CreateRequest && !string.IsNullOrEmpty(next.guildId)) _newGuild = "";
                if (_pending.op == "report") Notice(Loc.Get("ui.realm.report_sent"));
                if (_pending is TicketRequest && !string.IsNullOrEmpty(next.ticketReceipt))
                {
                    _ticketDraft = null;
                    Notice(Loc.Format("ui.realm.cs.sent", Loc.Current, ("id", next.ticketReceipt)));
                }
                if (_pending is GovRequest) { _govDraft = null; _govKey = null; _govConfirm = null; }
                if (_pending.op == "chat") _nextMessage = Time.unscaledTime + 5f;
                _pending = null;
            }
            if (_lastGuild != next.guildId)
            {
                _lastGuild = next.guildId;
                _draft = "";
                _confirmLeave = false;
                _govConfirm = null;
                _govSelected = null;
            }
            bool newFight = next.duel != null && _frame != null && next.duel.id != _frame.duel?.id;
            if (newFight)
            {
                if (_page == Page.Duel) _list.anchoredPosition = Vector2.zero;
                _replayAt = DisplaySettings.ReducedMotion ? -1 : Time.unscaledTime;
                Notice(T("Đã có kết quả giao hữu", "Friendly duel finished"));
            }
            if (!string.IsNullOrEmpty(next.incoming) && next.incoming != _frame?.incoming)
            {
                if (_page == Page.Duel) _list.anchoredPosition = Vector2.zero;
                Notice(T("Có lời mời giao hữu", "New duel invitation"));
            }
            _frame = next;
            _lastSync = Time.unscaledTime;
            _retries = 0;
            Refresh();
        }
    }
}
#endif
