#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Navigation
{
    public sealed partial class RealmPanel
    {
        Text _result, _ourHp, _enemyHp;
        Image _green, _red;
        UiButton _replay;
        float _replayAt = -1;
        int _round = -1, _firstRival;
        const int RivalsPerPage = 10;

        Player PlayerById(string id) => Array.Find(_frame.players, player => player.id == id);

        void Duels()
        {
            _result = null;
            Line(_list, T("Đấu giao hữu khi hai bên đồng ý. Máy chủ chọn tối đa 5 rồng đủ điều kiện. Không mất tài nguyên, không có thưởng.",
                          "Both players must accept. The server selects up to 5 eligible dragons. No cost or rewards."));
            if (HasInvite)
            {
                string id = _frame.incoming;
                var row = Card(_list);
                Line(row, (PlayerById(id)?.name ?? T("Đối thủ", "Rival")) + T(" mời bạn đấu", " invites you"), true);
                Button(row, T("Từ chối", "Decline"), "decline", () => Send("decline", id), false);
                Button(row, T("Nhận lời", "Accept"), "accept", () => Send("accept", id));
            }
            bool sent = !string.IsNullOrEmpty(_frame.outgoing);
            if (sent)
            {
                var invitation = Card(_list);
                Line(invitation, T("Đã gửi lời mời tới ", "Invitation sent to ") +
                    (PlayerById(_frame.outgoing)?.name ?? T("đối thủ", "opponent")), true);
                Button(invitation, T("Thu hồi", "Withdraw"), "withdraw", () => Send("decline", _frame.outgoing), false);
            }
            if (_frame.duel?.rounds?.Length > 0) DuelReport();
            var me = PlayerById(_frame.me);
            Line(_list, T("Lực chiến của bạn   ", "Your power   ") + (me?.power ?? 0), true);
            int count = _frame.players.Length - (me == null ? 0 : 1);
            if (_firstRival >= count) _firstRival = 0;
            if (count > RivalsPerPage)
            {
                var pager = Ui.Node("Rivals", _list);
                Ui.Row(pager, 8);
                Line(pager, (_firstRival + 1) + "–" + Math.Min(_firstRival + RivalsPerPage, count) + " / " + count);
                if (_firstRival > 0)
                    Button(pager, T("Trước", "Previous"), "prev", () => MoveRivals(-RivalsPerPage), false);
                if (_firstRival + RivalsPerPage < count)
                    Button(pager, T("Sau", "Next"), "next", () => MoveRivals(RivalsPerPage), false);
            }
            int index = 0;
            foreach (var player in _frame.players)
            {
                if (player.id == _frame.me) continue;
                if (index >= _firstRival + RivalsPerPage) break;
                if (index < _firstRival) { index++; continue; }
                var row = Card(_list);
                Line(row, player.name + "   •   HQ " + player.hq + T("   •   Lực chiến ", "   •   Power ") + player.power, true);
                var challenge = Button(row, T("Mời đấu", "Invite"), "challenge." + index++, () => Send("challenge", player.id));
                if (sent || HasInvite)
                    challenge.SetEnabled(false, T("Đang chờ phản hồi", "Invitation pending"));
                else if (player.power <= 0 || me?.power <= 0)
                    challenge.SetEnabled(false, T("Cả hai bên cần có rồng đủ điều kiện", "Both teams need eligible dragons"));
            }
            if (index == 0) Line(_list, T("Chưa có đối thủ trực tuyến.", "No rivals online yet."));
        }

        void MoveRivals(int by)
        {
            _firstRival += by;
            _signature = null;
            Refresh();
        }

        void DuelReport()
        {
            var report = Card(_list, false);
            var top = Ui.Node("Header", report);
            Ui.Row(top, 8);
            _result = Line(top, "", true);
            UxId.Tag(_result.gameObject, "realm.duel.outcome");
            _replay = Button(top, "", "replay", () =>
            {
                _replayAt = _replayAt < 0 ? Time.unscaledTime : -1;
                _round = -1;
                AnimateDuel();
            }, false);
            _ourHp = HealthBar(report, Tokens.SuccessText, out _green);
            _enemyHp = HealthBar(report, Tokens.DangerText, out _red);
            _round = -1;
            AnimateDuel();
        }

        static Text HealthBar(RectTransform box, Color tint, out Image bar)
        {
            var row = Ui.Node("Health", box);
            Ui.Size(row, height: 26);
            var hp = Ui.Text(row, "Amount", "", Tokens.TypeBody, Tokens.TextPrimary);
            Ui.Stretch(hp.rectTransform);
            hp.rectTransform.anchorMax = new Vector2(.43f, 1);
            Fit(hp);
            var track = Ui.Image(row, "Track", Tokens.BgPanelOpaque, Tokens.RadiusS);
            Ui.Stretch(track.rectTransform, 6, 0, 6, 6);
            track.rectTransform.anchorMin = new Vector2(.43f, 0);
            bar = Ui.Image(track.transform, "Remaining", tint, Tokens.RadiusS);
            Ui.Stretch(bar.rectTransform);
            return hp;
        }

        void AnimateDuel()
        {
            Round[] rounds = _frame.duel?.rounds;
            if (_result == null || rounds == null || rounds.Length == 0) return;
            int last = rounds.Length - 1;
            int turn = _replayAt < 0 ? last : Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime - _replayAt) * 2.5f), 0, last);
            if (_round == turn) return;
            _round = turn;
            var duel = _frame.duel;
            if (turn == last)
            {
                _replayAt = -1;
                _result.text = Stamp(duel.at) + "   •   " + (duel.win ? T("Chiến thắng", "Victory") : T("Thất bại", "Defeat")) +
                    T(" sau ", " in ") + last + T(" lượt", " turns");
            }
            else _result.text = T("Lượt ", "Turn ") + turn + "/" + last;
            _replay.SetLabel(turn == last ? T("Xem lại", "Replay") : T("Bỏ qua", "Skip"));
            var pair = rounds[turn];
            _ourHp.text = T("Bạn   ", "You   ") + pair.left + " HP";
            _enemyHp.text = duel.enemy + "   " + pair.right + " HP";
            _green.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(pair.left / (float)Math.Max(1, rounds[0].left)), 1);
            _red.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(pair.right / (float)Math.Max(1, rounds[0].right)), 1);
        }
    }
}
#endif
