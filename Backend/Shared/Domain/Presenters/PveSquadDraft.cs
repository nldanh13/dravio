using System;
using System.Collections.Generic;
using System.Globalization;
using WingsToLight.Core.Navigation;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>Local S41 choices. Only an accepted battle updates the saved team.</summary>
    public sealed class PveSquadDraft
    {
        readonly string[] _slots = new string[PveCatalog.TeamMax];
        BattleRecord _record;
        public string RecordNoticeKey { get; private set; }
        public string MissingDragons { get; private set; }
        public string FocusId { get; }
        public string Tactics { get; private set; }
        public string StageId { get; }
        public string At(int slot) => _slots[slot];

        public static string FamilyLink(string stageId, string childId, string parentId) =>
            new DeepLink("pve_prep", new Dictionary<string, string>
            {
                { "stage", stageId }, { "dragon", childId }, { "parent", parentId },
            }).ToString();

        // For a labeled "Fight with <name>" action only. Opening a link never
        // chooses a partner on the player's behalf or substitutes another one.
        public static DragonState AvailableParent(IslandState state, DragonState child, long now)
        {
            if (child?.ParentIds == null || Available(state, now, child.Id) != child) return null;
            foreach (string id in child.ParentIds)
                if (id != child.Id && Available(state, now, id) is DragonState parent) return parent;
            return null;
        }

        public PveSquadDraft(IslandState state, DeepLink link, long now, P1Rules rules)
        {
            StageId = (rules.Pve.Get(link.Arg("stage")) ?? PvePresenter.NextStage(state, rules.Pve)).Id;
            string record = link.Arg("record");
            FocusId = record == null ? link.Arg("dragon") : null;
            Tactics = KnownTactics(state.Pve.Tactics);
            if (record != null && StageId == link.Arg("stage") &&
                long.TryParse(record, NumberStyles.None, CultureInfo.InvariantCulture, out long seq) && seq > 0)
                _record = state.Pve.History.Find(r => r.Sequence == seq && r.Outcome?.StageId == StageId);
            if (link.Arg("draft") == "1")
            {
                // A settings rebuild must preserve manual removals and slot order.
                Tactics = KnownTactics(link.Arg("tactics"));
                for (int i = 0; i < _slots.Length; i++)
                    SetIfAvailable(state, now, i, link.Arg("slot" + i));
            }
            else if (record != null)
            {
                // An expired or mismatched link must never load the last team.
                if (_record?.Outcome.Portraits == null || _record.Outcome.Team.Count == 0)
                {
                    RecordNoticeKey = "ui.prep.record_stale";
                    _record = null;
                    return;
                }
                Tactics = KnownTactics(_record.Tactics);
                foreach (string id in _record.Outcome.Team)
                {
                    int slot = _record.Outcome.Portraits.Get(id)?.Slot ?? -1;
                    if (slot >= 0 && slot < _slots.Length && _slots[slot] == null)
                        SetIfAvailable(state, now, slot, id);
                }
            }
            else if (FocusId == null) FillLast(state, now);
            else
            {
                // A stale link opens an empty draft, never an unrelated saved team.
                var child = Available(state, now, FocusId);
                if (child == null) return;
                var parentId = link.Arg("parent");
                if (parentId == null) _slots[0] = child.Id;
                else if (parentId != child.Id && child.ParentIds != null &&
                    Array.IndexOf(child.ParentIds, parentId) >= 0 && Available(state, now, parentId) != null)
                {
                    _slots[0] = parentId;
                    _slots[3] = child.Id;
                }
            }
        }

        public DeepLink RebuildLink()
        {
            var args = new Dictionary<string, string> { { "stage", StageId }, { "draft", "1" }, { "tactics", Tactics } };
            if (FocusId != null) args.Add("dragon", FocusId);
            if (_record != null) args.Add("record", _record.Sequence.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < _slots.Length; i++) if (_slots[i] != null) args.Add("slot" + i, _slots[i]);
            return new DeepLink("pve_prep", args);
        }

        // The two-screen navigation stack may replace preparation with the
        // training screen. Carry only its local draft, never a mutation payload.
        public DeepLink TrainingLink(IslandState state, int slot, string expectedId)
        {
            if (slot < 0 || slot >= _slots.Length || string.IsNullOrEmpty(expectedId) ||
                _slots[slot] != expectedId || state.Dragon(expectedId) == null ||
                state.Account?.TutorialDone != true || state.Pending.Count != 0) return null;
            return new DeepLink("skills", new Dictionary<string, string>
            {
                { "id", expectedId }, { "from", "pve_prep" }, { "return", RebuildLink().ToString() },
            });
        }

        // Do not accept a general navigation target embedded in a deep link.
        // The return destination must be a PvE draft containing this dragon.
        // The draft constructor revalidates ownership, eligibility and stage
        // against the latest snapshot (including a roster transfer while away).
        public static DeepLink TrainingReturn(DeepLink training, P1Rules rules)
        {
            if (training == null || training.ScreenId != "skills" ||
                training.Arg("from") != "pve_prep" || string.IsNullOrEmpty(training.Arg("id"))) return null;
            string raw = training.Arg("return");
            if (string.IsNullOrEmpty(raw)) return null;
            DeepLink draft;
            try { draft = DeepLink.Parse(raw); }
            catch (ArgumentException) { return null; }
            catch (FormatException) { return null; }
            if (draft.ScreenId != "pve_prep" || draft.Arg("draft") != "1" ||
                rules.Pve.Get(draft.Arg("stage")) == null) return null;
            int matches = 0;
            for (int i = 0; i < PveCatalog.TeamMax; i++)
                if (draft.Arg("slot" + i) == training.Arg("id")) matches++;
            if (matches != 1) return null;
            // Return links are local and only carry recognized preparation arguments.
            var args = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string key in new[] { "stage", "draft", "tactics", "dragon", "record", "slot0", "slot1", "slot2", "slot3", "slot4" })
                if (draft.Arg(key) is string value) args.Add(key, value);
            return new DeepLink("pve_prep", args);
        }

        /// <summary>Read-only equipped-slot counts for preparation; no skill ranking or auto-equip.</summary>
        public static (int combat, int work, int empty, int unknown) Loadout(DragonState dragon, P1Rules rules)
        {
            int combat = 0, work = 0, empty = 0, unknown = 0;
            foreach (string id in SkillsPresenter.SlotIds(dragon))
            {
                if (id == null) { empty++; continue; }
                var def = rules.Skills.Get(id);
                if (def == null) unknown++;
                else if (SkillsPresenter.IsWork(def)) work++;
                else if (SkillsPresenter.NoCombat(def)) unknown++;
                else combat++;
            }
            return (combat, work, empty, unknown);
        }

        static string KnownTactics(string value) =>
            Array.IndexOf(PvePresenter.Tactics, value) >= 0 ? value : PvePresenter.Tactics[0];

        static DragonState Available(IslandState state, long now, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var d = state.Dragon(id);
            return d != null && PvePresenter.Ineligible(d, now) == null ? d : null;
        }

        void SetIfAvailable(IslandState state, long now, int index, string id)
        {
            if (Available(state, now, id) != null && Array.IndexOf(_slots, id) < 0)
                _slots[index] = id;
        }

        public void FillLast(IslandState state, long now)
        {
            _record = null;
            RecordNoticeKey = null;
            MissingDragons = null;
            Array.Clear(_slots, 0, _slots.Length);
            var saved = state.Pve.LastLineup;
            for (int i = 0; i < saved.Length && i < _slots.Length; i++)
                SetIfAvailable(state, now, i, saved[i]);
            Tactics = KnownTactics(state.Pve.Tactics);
        }

        /// <summary>
        /// Suggest only additions to empty slots, up to the stage's recommended team size.
        /// No combat simulation, equipment change, network request, or saved-lineup write.
        /// Reuse the same eligibility and matchup as the preparation screen.
        /// </summary>
        public string[] SuggestedAdditions(IslandState state, long now, P1Rules rules)
        {
            var additions = new string[_slots.Length];
            var stage = rules.Pve.Get(StageId);
            if (stage == null || PvePresenter.LockReason(state, stage, Lang.Vi) != null ||
                state.Pending.Contains("battle")) return additions;
            int selected = 0;
            foreach (string id in _slots)
            {
                if (id == null) continue;
                // Do not steer around blocked members; the player must explicitly remove them.
                if (Available(state, now, id) == null) return additions;
                selected++;
            }
            int missing = Math.Min(_slots.Length, Math.Max(1, stage.RecTeam)) - selected;
            if (missing <= 0) return additions;
            var enemy = PvePresenter.MainEnemy(stage, rules.Pve);
            if (enemy == null) return additions;
            var candidates = new List<DragonState>();
            foreach (var dragon in state.Dragons)
                if (Available(state, now, dragon.Id) == dragon && Array.IndexOf(_slots, dragon.Id) < 0)
                    candidates.Add(dragon);

            // A dragon at/above the recommended level is preferred. Within
            // that tier prefer its matchup; below it prefer higher level first.
            // Final ties are stable even if the roster arrives in another order.
            candidates.Sort((a, b) =>
            {
                bool readyA = a.Level >= stage.RecLevel, readyB = b.Level >= stage.RecLevel;
                int cmp = readyB.CompareTo(readyA);
                if (cmp != 0) return cmp;
                if (!readyA && (cmp = b.Level.CompareTo(a.Level)) != 0) return cmp;
                cmp = PvePresenter.Match(b, enemy, rules.Pve).CompareTo(PvePresenter.Match(a, enemy, rules.Pve));
                if (cmp != 0) return cmp;
                cmp = b.Level.CompareTo(a.Level);
                if (cmp != 0) return cmp;
                cmp = b.Health.CompareTo(a.Health);
                return cmp != 0 ? cmp : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });
            int index = 0;
            for (int i = 0; i < _slots.Length && index < candidates.Count && index < missing; i++)
                if (_slots[i] == null) additions[i] = candidates[index++].Id;
            return additions;
        }

        // Apply precisely the preview shown before the tap. If the authoritative
        // roster or draft changed, refresh rather than silently replacing a dragon.
        public bool ApplySuggestedAdditions(IslandState state, long now, P1Rules rules, string[] shown)
        {
            if (shown == null || shown.Length != _slots.Length) return false;
            var current = SuggestedAdditions(state, now, rules);
            if (!Array.Exists(current, id => id != null)) return false;
            for (int i = 0; i < current.Length; i++)
                if (current[i] != shown[i]) return false;
            for (int i = 0; i < current.Length; i++)
                if (current[i] != null) _slots[i] = current[i];
            return true;
        }

        public void CycleTactics()
        {
            var choices = PvePresenter.Tactics;
            Tactics = choices[(Array.IndexOf(choices, Tactics) + 1) % choices.Length];
        }

        public void Remove(int slot, string expectedId)
        {
            if (_slots[slot] == expectedId) _slots[slot] = null;
        }

        public bool Swap(int from, string expectedId, int to)
        {
            if (from < 0 || to < 0 || from >= _slots.Length || to >= _slots.Length ||
                from == to || string.IsNullOrEmpty(expectedId) || _slots[from] != expectedId) return false;
            _slots[from] = _slots[to];
            _slots[to] = expectedId;
            return true;
        }

        public string Toggle(IslandState state, long now, string id)
        {
            if (string.IsNullOrEmpty(id)) return "error.LINEUP_INVALID";
            int slot = Array.IndexOf(_slots, id);
            if (slot >= 0) { _slots[slot] = null; return null; }
            var d = state.Dragon(id);
            if (d == null) return "error.DRAGON_INELIGIBLE";
            string reason = PvePresenter.Ineligible(d, now);
            if (reason != null) return reason;
            int free = Array.IndexOf(_slots, null);
            if (free < 0) return "ui.arena.full";
            _slots[free] = id;
            return null;
        }

        public DragonState SelectedParent(IslandState state)
        {
            if (string.IsNullOrEmpty(FocusId) || Array.IndexOf(_slots, FocusId) < 0) return null;
            var child = state.Dragon(FocusId);
            if (child?.ParentIds != null)
                foreach (var id in child.ParentIds)
                    if (!string.IsNullOrEmpty(id) && id != FocusId && Array.IndexOf(_slots, id) >= 0 &&
                        state.Dragon(id) is DragonState parent) return parent;
            return null;
        }

        void UpdateRecordNotice(IslandState state, long now, Lang lang)
        {
            MissingDragons = null;
            if (_record == null)
            {
                if (RecordNoticeKey != null && Array.Exists(_slots, id => id != null)) RecordNoticeKey = null;
                return;
            }
            int filled = 0;
            foreach (string member in _slots) if (member != null) filled++;
            bool same = _record.Tactics == Tactics && filled == _record.Outcome.Team.Count;
            foreach (string id in _record.Outcome.Team)
            {
                var portrait = _record.Outcome.Portraits?.Get(id);
                if (portrait == null || portrait.Slot < 0 || portrait.Slot >= _slots.Length)
                {
                    RecordNoticeKey = "ui.prep.record_stale";
                    return;
                }
                int slot = portrait.Slot;
                if (_slots[slot] == id) continue;
                same = false;
                if (_slots[slot] == null && Available(state, now, id) == null)
                    MissingDragons += "\n" + (slot + 1) + " · " + portrait.Name.Get(lang);
            }
            RecordNoticeKey = MissingDragons != null ? "ui.prep.record_missing" : same ? "ui.prep.record" : null;
        }

        public PrepScreenVM Preview(IslandState state, long now, Lang lang, P1Rules rules)
        {
            // A moved dragon has no visible tile to remove. Drop its opaque ID too.
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i] != null && state.Dragon(_slots[i]) == null) _slots[i] = null;
            UpdateRecordNotice(state, now, lang);
            var vm = PvePresenter.Prep(state, StageId, _slots, Tactics, now, lang, rules);
            var locked = PvePresenter.LockReason(state, rules.Pve.Get(StageId), lang);
            if (locked != null && vm.Fight.Enabled)
            {
                vm.Fight.Enabled = false;
                vm.Fight.DisabledReasonText = locked;
            }
            return vm;
        }

        public static string Skills(DragonState d, Lang lang, P1Rules rules)
        {
            var labels = new List<string>();
            foreach (string id in SkillsPresenter.SlotIds(d))
            {
                var def = rules.Skills.Get(id);
                if (def == null || SkillsPresenter.NoCombat(def)) continue;
                var skill = d.Skills.Find(x => x.Id == id);
                labels.Add(def.Name.Get(lang) + " " + Loc.Format("ui.hud.level", lang, ("n", skill.Level.ToString())));
            }
            return labels.Count == 0 ? Loc.Get("ui.prep.no_skills", lang) : string.Join("  ·  ", labels);
        }

        public static string Progress(BattleOutcome outcome, string id, Lang lang)
        {
            if (!outcome.Progress.TryGetValue(id, out var g)) return null;
            string level = g.after > g.before
                ? Loc.Format("ui.result.level_up", lang, ("before", g.before.ToString()), ("after", g.after.ToString()))
                : Loc.Format("ui.hud.level", lang, ("n", g.after.ToString()));
            string credit = "+" + Fmt.Number(g.xp, NumberStyle.Full, lang) + " XP";
            return credit + "  ·  " + level;
        }
    }
}
