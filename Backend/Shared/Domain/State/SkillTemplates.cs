using System;
using System.Collections.Generic;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// Two saved skill loadouts for each dragon, combat and work (D10.29, S34). Only the slots in use have any effect:
    /// saving copies skill ids and applying puts them back in one step, free, on the island. A battle or job that already
    /// started keeps its own snapshot.
    /// </summary>
    public sealed class SkillTemplates
    {
        public const string SaveEndpoint = "skill.template_save", ApplyEndpoint = "skill.template_apply";
        public static readonly string[] Names = { "combat", "work" };

        /// <summary>"combat/dragon id" to the skill in each slot, empty text for an empty slot.</summary>
        public readonly Dictionary<string, string[]> Items = new Dictionary<string, string[]>(StringComparer.Ordinal);
        public bool Enabled { get; internal set; }

        public static string Key(string template, string dragon) => template + "/" + dragon;

        internal static bool Handles(string endpoint) => endpoint is SaveEndpoint or ApplyEndpoint;

        internal string Execute(IslandState s, string endpoint, string target, string payload, long now)
        {
            if (!Enabled || !s.Account.TutorialDone) return "FEATURE_LOCKED";
            var d = string.IsNullOrEmpty(target) ? null : s.Dragon(target);
            if (d == null) return "NOT_OWNED";
            string template = Array.Find(Names, n => payload == "template=" + n || payload != null && payload.StartsWith("template=" + n + "&", StringComparison.Ordinal));
            if (template == null) return "TARGET_INVALID";
            string key = Key(template, d.Id);
            if (endpoint == SaveEndpoint)
            {
                string head = "template=" + template + "&skill_ids=";
                if (!payload.StartsWith(head, StringComparison.Ordinal)) return "TARGET_INVALID";
                string[] ids = payload.Substring(head.Length).Split(',');
                string error = Fault(d, ids);
                if (error != null) return error;
                if (Array.TrueForAll(ids, string.IsNullOrEmpty)) return "TARGET_INVALID";
                Items[key] = ids;
                return null;
            }
            if (payload != "template=" + template || !Items.TryGetValue(key, out var saved)) return "TARGET_INVALID";
            string problem = Fault(d, saved);
            if (problem != null) return problem;
            if (SkillsPresenter.Busy(d, now, false)) return "DRAGON_BUSY";
            foreach (var k in d.Skills) k.Slot = Array.IndexOf(saved, k.Id) + 1;
            return null;
        }

        /// <summary>Slots opened since the set was saved stay empty.</summary>
        static string Fault(DragonState d, string[] ids)
        {
            if (ids.Length > SkillCatalog.SlotsAt(d.Level)) return "SLOT_CAP";
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i].Length == 0) continue;
                if (!d.Skills.Exists(k => k.Id == ids[i])) return "SKILL_NOT_LEARNED";
                if (Array.IndexOf(ids, ids[i]) != i) return "DUPLICATE_SKILL";
            }
            return null;
        }

        internal void Forget(string dragon)
        {
            foreach (string name in Names) Items.Remove(Key(name, dragon));
        }

        internal void Check(IslandState s)
        {
            foreach (var item in Items)
            {
                int cut = item.Key.IndexOf('/');
                if (cut < 0 || Array.IndexOf(Names, item.Key.Substring(0, cut)) < 0 || s.AnyDragon(item.Key.Substring(cut + 1)) == null ||
                    item.Value == null || item.Value.Length == 0 || item.Value.Length > SkillCatalog.SlotMax || Array.Exists(item.Value, id => id == null))
                    throw new System.IO.InvalidDataException();
            }
        }
    }
}
