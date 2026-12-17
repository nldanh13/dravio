using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    public enum LocalQuestDestination { Collect, Feed, Upgrade, Build, Jobs }

    // D20.41 and quests.visibility. Support both earned-only fixtures and
    // 014_quest_progress. Directions are separate from the published cards.
    // Never synthesize progress, a period, an entitlement or a command to send.
    public sealed class LocalQuestGuide
    {
        public QuestDef Quest { get; }
        public LocalQuestDestination Destination { get; }
        // Build opens the catalog definition. Every other target is a published instance.
        public string TargetId { get; }

        LocalQuestGuide(QuestDef quest, LocalQuestDestination destination, string targetId)
        {
            Quest = quest;
            Destination = destination;
            TargetId = targetId;
        }

        // Each P1 lifetime event has one chain. A pending claim stops the
        // chain, including when several later thresholds were already met.
        static QuestDef Next(IEnumerable<QuestDef> chain, ILookup<string, SliceSnapshot.QuestRow> rows)
        {
            QuestDef next = null;
            string previous = null;
            foreach (var step in chain.OrderBy(q => q.Threshold))
            {
                if (step.Previous != previous) return null;
                previous = step.Id;
                var matches = rows[step.Id];
                var row = matches.FirstOrDefault();
                if (row == null)
                {
                    next ??= step;
                    continue;
                }
                if (next != null || matches.Skip(1).Any() || row.PeriodId != "lifetime" || row.Claimable ||
                    row.Progress < 0 || row.Progress > step.Threshold || row.Claimed != (row.Progress == step.Threshold))
                    return null;
                if (!row.Claimed) next = step;
            }
            return next;
        }

        static bool DistinctIds(IEnumerable<string> ids)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            return ids.All(id => !string.IsNullOrWhiteSpace(id) && seen.Add(id));
        }

        public static LocalQuestGuide[] Build(SliceSnapshot read)
        {
            if (read?.ServerReady != true || read.ConfigVersion != 1 || read.CompletedSteps?.Length != 11 ||
                read.Quests == null || read.Quests.Any(q => string.IsNullOrWhiteSpace(q?.Id)) ||
                read.Wallet == null || !DistinctIds(read.Wallet.Select(w => w?.Id)) ||
                read.Buildings == null || !DistinctIds(read.Buildings.Select(b => b?.Id)) ||
                read.ActiveDragons == null || !DistinctIds(read.ActiveDragons.Select(d => d?.Id)) ||
                read.Jobs == null || !DistinctIds(read.Jobs.Select(j => j?.Id)))
                return Array.Empty<LocalQuestGuide>();

            var halls = read.Buildings.Where(b => b.DefinitionId == BuildingCatalog.Hq).ToArray();
            if (halls.Length != 1 || halls[0].Level != read.HqLevel || read.HqLevel < 1 || read.HqLevel > 25)
                return Array.Empty<LocalQuestGuide>();

            var rows = read.Quests.ToLookup(q => q.Id);
            var jobs = read.Jobs.Where(j => j.Kind == "build" && j.State == "started" && !string.IsNullOrWhiteSpace(j.TargetId))
                .OrderBy(j => j.HasEndAt ? j.EndAtMilliseconds : long.MaxValue).ThenBy(j => j.Id, StringComparer.Ordinal).ToArray();
            var producers = LocalProductionOverview.Build(read);
            var result = new List<LocalQuestGuide>();
            // Only events advanced by VS1 014_manual_care.sql p1_lifetime_rights
            // and actions available after tutorial in the local Editor.
            foreach (var chain in QuestCatalog.P1.Main.GroupBy(q => q.Event))
            {
                var quest = Next(chain, rows);
                if (quest == null) continue;
                void Offer(LocalQuestDestination destination, string id) =>
                    result.Add(new LocalQuestGuide(quest, destination, id));

                switch (quest.Event)
                {
                    case "collect_food":
                    case "collect_gold":
                    case "collect_wood":
                    case "collect_stone":
                        string resource = quest.Event.Substring("collect_".Length);
                        var ready = producers.FirstOrDefault(p => p.HasStoredUnits && p.Row.BufferResource == resource);
                        if (ready != null) Offer(LocalQuestDestination.Collect, ready.Row.Id);
                        else
                        {
                            // An empty buffer is not grounds to suggest a duplicate building.
                            var def = BuildingCatalog.P1.All.FirstOrDefault(d => d.Produces == resource);
                            if (def != null && !read.Buildings.Any(b => b.DefinitionId == def.TypeId) && CanBuild(read, def))
                                Offer(LocalQuestDestination.Build, def.TypeId);
                        }
                        break;
                    case "feed_food":
                        var id = read.TutorialState?.StarterDragonId;
                        if (read.ActiveDragons.Any(d => d.Id == id && d.SpeciesId == "DRG_001" && d.Activity == "idle") &&
                            LocalDragonCarePresentation.Cost(read, 1).Enough)
                            Offer(LocalQuestDestination.Feed, id);
                        break;
                    case "hq_level":
                        if (quest.Threshold != read.HqLevel + 1) break;
                        var upgrade = jobs.FirstOrDefault(j => j.TargetId == halls[0].Id);
                        if (upgrade != null) Offer(LocalQuestDestination.Jobs, upgrade.Id);
                        else if (CanUpgrade(read, halls[0])) Offer(LocalQuestDestination.Upgrade, halls[0].Id);
                        break;
                    case "build_steps":
                        // A job counts only on completion. Prefer inspecting an
                        // existing job over opening a new paid construction.
                        if (jobs.Length != 0) Offer(LocalQuestDestination.Jobs, jobs[0].Id);
                        else
                        {
                            var target = read.Buildings.OrderBy(b => b.Id, StringComparer.Ordinal)
                                .FirstOrDefault(b => CanUpgrade(read, b));
                            if (target != null) Offer(LocalQuestDestination.Upgrade, target.Id);
                            else
                            {
                                var choice = BuildingCatalog.P1.All.OrderBy(d => d.TypeId, StringComparer.Ordinal)
                                    .FirstOrDefault(d => CanBuild(read, d));
                                if (choice != null) Offer(LocalQuestDestination.Build, choice.TypeId);
                            }
                        }
                        break;
                }
            }
            return result.OrderBy(g => g.Destination).ThenBy(g => g.Quest.Id, StringComparer.Ordinal).ToArray();
        }

        static bool CanUpgrade(SliceSnapshot read, SliceSnapshot.BuildingRow row)
        {
            if (string.IsNullOrEmpty(row.DefinitionId) || (row.DefinitionId != BuildingCatalog.Hq && row.Level >= read.HqLevel))
                return false;
            var draft = LocalP1Command.At(read, LocalP1Action.UpgradeBuilding, row.Id);
            return LocalBuildingQuote.TryGet(read, draft, out var quote) && LocalConstructionPresentation.CanAfford(read, quote);
        }

        static bool CanBuild(SliceSnapshot read, BuildingDef definition)
        {
            if (definition.Prebuilt) return false;
            var draft = LocalP1Command.At(read, LocalP1Action.CreateBuilding);
            draft.DefinitionId = definition.TypeId;
            return LocalBuildingQuote.TryGet(read, draft, out var quote) && LocalConstructionPresentation.CanAfford(read, quote) &&
                LocalBuildPlacement.TrySuggest(read, definition.TypeId, 0, out _, out _);
        }
    }
}
