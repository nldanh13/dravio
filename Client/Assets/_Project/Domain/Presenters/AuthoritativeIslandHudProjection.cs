using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Navigation;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    // Navigation supported by the host, independent of permission to mutate.
    // A cached checkpoint can still be inspected while commands are blocked.
    [Flags]
    public enum IslandHudCapabilities
    {
        None = 0, Overview = 1, Wallet = 2, Build = 4, Jobs = 8,
        Quests = 16, Dragons = 32, Settings = 64, Pve = 128
    }

    // The same HUD VM as Demo, populated only from the accepted read model.
    // No IslandState adapter, worker capacity, leader XP, production estimates,
    // mutation dispatch or inferred completion belongs in this projection.
    public static class AuthoritativeIslandHudProjection
    {
        public static IslandHudVM Build(GameState state, long? serverNowMilliseconds,
            Lang lang, IslandHudCapabilities caps)
        {
            var vm = new IslandHudVM { TutorialMode = true };
            var snapshot = state?.Snapshot;
            if (snapshot == null) return vm;
            // The authoritative host does not populate the Demo GameContext's
            // Rules field. Use the same existing P1 display policy as Demo;
            // only the accepted read supplies balances, levels and job rows.
            var rules = P1Rules.Default;

            bool tutorialDone = snapshot.CompletedSteps.Length == 11;
            vm.TutorialMode = !tutorialDone;
            if (snapshot.TutorialState.HasLeader)
            {
                vm.LeaderName = snapshot.TutorialState.LeaderName;
                vm.LeaderTemplate = snapshot.TutorialState.LeaderTemplate;
                if (Has(caps, IslandHudCapabilities.Overview)) vm.AvatarTarget = "island";
            }
            if (Has(caps, IslandHudCapabilities.Wallet)) vm.ResourceTarget = "resource_ledger";
            // LevelText and HasXp stay absent. HQ remains a separate field in
            // the overview; the wire has no leader level or XP information.
            // Connection/recovery UI uses LocalConnectionPresenter, not Online.

            foreach (string id in rules.ResourceOrder)
            {
                if (id == "crystal" && snapshot.HqLevel < rules.CrystalVisibleFromHq) continue;
                if (!tutorialDone && id != "gold" && id != "food") continue;
                var row = snapshot.Wallet.FirstOrDefault(w => w.Id == id);
                if (row == null) continue;
                vm.Resources.Add(new ResourceChipVM {
                    UxId = "island.hud.res." + id, ResourceId = id,
                    AmountExact = row.Amount, AmountText = Fmt.Number(row.Amount, NumberStyle.Hud, lang),
                    ReservedExact = row.Reserved,
                    ReservedText = row.Reserved > 0 ? Loc.Format("ui.auth_island.reserved", lang,
                        ("n", Fmt.Number(row.Reserved, NumberStyle.Full, lang))) : null,
                    NameText = Loc.Get("res." + id, lang)
                });
            }

            // The clock estimate must come from ReadPresentationClock. Even a
            // formerly valid estimate stops being usable after a failed read.
            long? now = state.CanWrite && state.HasServerTime && !state.Pending && !state.StorageBlocked &&
                !state.TakeoverRequired && !state.CanRecoverTakeover &&
                serverNowMilliseconds >= state.ServerTimeMilliseconds ? serverNowMilliseconds : null;
            foreach (var job in snapshot.Jobs)
            {
                AuthoritativeIslandPresentation.Timing(job, now, out var remaining);
                vm.Builders.Add(new JobSlotVM {
                    UxId = "island.builder.slot[" + (vm.Builders.Count + 1) + "]", JobId = job.Id,
                    State = job.State == "ready" ? SlotState.Done : SlotState.Running,
                    TitleText = AuthoritativeIslandPresentation.JobKind(job.Kind, lang) + " · " +
                        AuthoritativeIslandPresentation.JobTarget(snapshot, job, lang),
                    DetailText = AuthoritativeIslandPresentation.JobTime(job, now, lang),
                    RemainingSeconds = remaining,
                    Target = Has(caps, IslandHudCapabilities.Overview) ? DeepLink.IslandFocus("job", job.Id) : null
                });
            }

            if (!tutorialDone) return vm;
            Add(vm.Side, caps, IslandHudCapabilities.Quests, "island.side.quest", "ui.hud.side.quest", "quest", "quest", lang,
                snapshot.Quests.Count(q => q.Claimable && !q.Claimed));
            Add(vm.Side, caps, IslandHudCapabilities.Settings, "island.side.settings", "ui.hud.side.settings", "settings", "settings", lang);
            Add(vm.Main, caps, IslandHudCapabilities.Build, "island.main.build", "ui.hud.main.build", "build", "build_catalog", lang);
            Add(vm.Main, caps, IslandHudCapabilities.Pve, "island.main.pve", "ui.hud.main.pve", "pve", "pve", lang);
            Add(vm.Main, caps, IslandHudCapabilities.Dragons, "island.main.dragons", "ui.hud.main.dragons", "dragons", "dragon_list", lang);
            Add(vm.Main, caps, IslandHudCapabilities.Jobs, "island.main.todo", "ui.auth_island.jobs", "todo", "todo", lang,
                snapshot.Jobs.Length);
            return vm;
        }

        static bool Has(IslandHudCapabilities caps, IslandHudCapabilities capability) => (caps & capability) != 0;

        static void Add(List<HudButtonVM> buttons, IslandHudCapabilities caps, IslandHudCapabilities capability,
            string uxId, string labelKey, string icon, string target, Lang lang, int badge = 0)
        {
            if (!Has(caps, capability)) return;
            buttons.Add(new HudButtonVM { UxId = uxId, LabelText = Loc.Get(labelKey, lang), Icon = icon,
                Target = target, BadgeCount = badge });
        }
    }
}
