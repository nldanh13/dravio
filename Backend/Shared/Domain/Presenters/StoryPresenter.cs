using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Hành trình đảo (S27, H05 §7): 5 chương × 5 nhiệm vụ. Không bắt buộc để nâng Nhà chính; chương gợi ý Nhà chính cao
    /// hơn chỉ mờ, vẫn mở được. Nhiệm vụ sau khóa tới khi nhận nhiệm vụ trước ("Sau: {tên}"). Nhận không cần hộp xác nhận
    /// (S27 §5 chốt D21.39).
    /// </summary>
    public static class StoryPresenter
    {
        public const int BubbleMax = 60;

        public static long Progress(IslandState s, StoryQuestDef q)
        {
            switch (q.Event)
            {
                case "hq_level": return s.Account.HqLevel;
                // Tính cả màn đã thắng trước (retroactive).
                case "pve_first_wins": return Math.Max(s.Pve.FirstWins.Count, Get(s.Quests.Lifetime, q.Event));
                default: return Get(s.Quests.Lifetime, q.Event);
            }
        }

        static long Get(Dictionary<string, long> d, string k) => d.TryGetValue(k, out var v) ? v : 0;

        public static bool Claimed(IslandState s, string questId) => questId != null && s.Quests.Claimed.ContainsKey(questId);

        public static QuestRowState State(IslandState s, StoryQuestDef q)
        {
            if (Claimed(s, q.Id)) return QuestRowState.Claimed;
            if (!s.Account.TutorialDone) return QuestRowState.Locked;
            if (q.Previous != null && !Claimed(s, q.Previous)) return QuestRowState.Locked;
            return Progress(s, q) >= q.Threshold ? QuestRowState.Claimable : QuestRowState.Active;
        }

        public static bool ChapterDone(IslandState s, StoryChapterDef c) => Array.TrueForAll(c.QuestIds, id => Claimed(s, id));

        public static int ClaimableCount(IslandState s, StoryCatalog cat)
        {
            int n = 0;
            foreach (var c in cat.Chapters)
                foreach (var id in c.QuestIds)
                    if (State(s, cat.Get(id)) == QuestRowState.Claimable) n++;
            return n;
        }

        /// <summary>Chương đang theo: chương đầu tiên chưa nhận hết.</summary>
        public static StoryChapterDef Current(IslandState s, StoryCatalog cat) =>
            cat.Chapters.Find(c => !ChapterDone(s, c)) ?? cat.Chapters[cat.Chapters.Count - 1];

        /// <summary>Cắt thoại theo câu, mỗi bong bóng ≤ 60 ký tự (H05 §7 story.bubble).</summary>
        public static List<string> Bubbles(string text)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list;
            var sentences = new List<string>();
            int start = 0;
            for (int i = 0; i < text.Length; i++)
                if ((text[i] == '.' || text[i] == '!' || text[i] == '?') && (i + 1 == text.Length || text[i + 1] == ' '))
                {
                    sentences.Add(text.Substring(start, i + 1 - start).Trim());
                    start = i + 1;
                }
            if (start < text.Length && text.Substring(start).Trim().Length > 0) sentences.Add(text.Substring(start).Trim());
            string cur = "";
            foreach (var sen in sentences)
            {
                if (cur.Length > 0 && cur.Length + 1 + sen.Length > BubbleMax) { list.Add(cur); cur = ""; }
                cur = cur.Length == 0 ? sen : cur + " " + sen;
            }
            if (cur.Length > 0) list.Add(cur);
            return list;
        }

        public static StoryScreenVM Screen(IslandState s, string chapterId, string questId, long now, Lang lang, P1Rules rules)
        {
            var cat = rules.Story;
            var ch = cat.Chapter(chapterId) ?? Current(s, cat);
            int hq = s.Account.HqLevel;
            var vm = new StoryScreenVM
            {
                TitleText = Loc.Get("ui.story.title", lang),
                ChapterText = Loc.Format("ui.story.chapter", lang, ("n", ch.Number.ToString()), ("max", cat.Chapters.Count.ToString())),
                ChapterId = ch.Id,
                NpcText = ch.Npc,
                ChapterNameText = ch.Name,
                SummaryText = ch.Summary,
            };
            foreach (var c in cat.Chapters)
            {
                bool dim = hq < c.RecommendedHq;
                var x = new StoryChapterVM
                {
                    ChapterId = c.Id,
                    NumberText = Loc.Format("ui.story.chapter_n", lang, ("n", c.Number.ToString())),
                    NameText = c.Name,
                    Done = ChapterDone(s, c),
                    Dim = dim,
                    SuggestText = dim ? Loc.Format("ui.story.suggest_hq", lang, ("n", c.RecommendedHq.ToString())) : null,
                    Selected = c == ch,
                    Dot = Array.Exists(c.QuestIds, id => State(s, cat.Get(id)) == QuestRowState.Claimable),
                };
                vm.Chapters.Add(x);
            }
            if (hq < ch.RecommendedHq) vm.SuggestText = Loc.Format("ui.story.suggest_hq", lang, ("n", ch.RecommendedHq.ToString()));

            StoryQuestDef firstOpen = null;
            foreach (var id in ch.QuestIds)
            {
                var q = cat.Get(id);
                var row = Row(s, q, now, lang, rules);
                vm.Rows.Add(row);
                if (firstOpen == null && row.State != QuestRowState.Claimed && row.State != QuestRowState.Locked) firstOpen = q;
            }
            // Mặc định chọn nhiệm vụ đang mở; không có thì nhiệm vụ cuối của chương.
            var selected = Array.IndexOf(ch.QuestIds, questId) >= 0 ? cat.Get(questId) : firstOpen ?? cat.Get(ch.QuestIds[ch.QuestIds.Length - 1]);
            vm.SelectedQuestId = selected.Id;
            var st = State(s, selected);
            if (st != QuestRowState.Locked)
            {
                vm.BubbleSpeaker = ch.Npc;
                vm.Bubbles.AddRange(Bubbles(st == QuestRowState.Claimed ? selected.DialogueComplete : selected.DialogueStart));
                if (st == QuestRowState.Claimed && !string.IsNullOrEmpty(selected.DialogueCompanion))
                {
                    // Cốt truyện chỉ có tiếng Việt nên tên người nói cũng lấy bản tiếng Việt.
                    vm.CompanionSpeaker = SpeciesCatalog.P1.Get(TutorialPresenter.FirstSpecies).Name.Vi;
                    vm.CompanionBubbles.AddRange(Bubbles(selected.DialogueCompanion));
                }
            }
            return vm;
        }

        public static QuestRowVM Row(IslandState s, StoryQuestDef q, long now, Lang lang, P1Rules rules)
        {
            var state = State(s, q);
            long p = Math.Min(Progress(s, q), q.Threshold);
            var row = new QuestRowVM
            {
                QuestId = q.Id,
                State = state,
                NameText = q.Name,
                DescText = q.Description,
                Progress01 = state == QuestRowState.Claimed ? 1f : (float)p / Math.Max(1, q.Threshold),
                ProgressText = Fmt.Number(state == QuestRowState.Claimed ? q.Threshold : p, NumberStyle.Full, lang) + "/" + Fmt.Number(q.Threshold, NumberStyle.Full, lang),
                Kind = QuestPresenter.Kind(q.Event),
            };
            if (state == QuestRowState.Locked)
                row.LockText = !s.Account.TutorialDone ? Loc.Get("ui.quest.locked_tutorial", lang)
                    : Loc.Format("ui.story.after", lang, ("name", rules.Story.Get(q.Previous)?.Name ?? q.Previous));
            foreach (var r in q.Rewards) row.Rewards.Add(QuestPresenter.Reward(r, lang, rules.Quests));
            if (state == QuestRowState.Claimable)
            {
                row.Claim = DragonPresenter.WriteAction(s, lang, "story.row.claim", StoryCatalog.ClaimEndpoint,
                    Loc.Get("ui.quest.claim", lang), "story:" + q.Id, null);
                row.Claim.TargetId = q.Id;
                row.Claim.Payload = "story_quest_id=" + q.Id;
            }
            else if (state == QuestRowState.Active)
            {
                string target = QuestPresenter.Target(s, q.Event, now, rules);
                if (target != null) row.Go = new ActionVM { UxId = "story.row.go", LabelText = Loc.Get("ui.quest.go", lang), Target = target };
            }
            return row;
        }
    }
}
