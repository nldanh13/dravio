using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    public enum WorkPreviewBlock { None, Unavailable, Busy, Hungry, Tired, Full, Upgrading }

    // D05.14–17, D06.08, D11.19–24. A species/age reference for a
    // rehearsal, never a multiplier for actual production or an assignment.
    public sealed class LocalDragonWork
    {
        public int Stars { get; }
        public int BonusPermille { get; }
        public WorkPreviewBlock Block { get; }

        LocalDragonWork(int stars, int bonus, WorkPreviewBlock block)
        {
            Stars = stars;
            BonusPermille = bonus;
            Block = block;
        }

        public string Potential(Lang lang) => Loc.Format("ui.work.potential", lang,
            ("stars", Fmt.Number(Stars, NumberStyle.Full, lang)), ("bonus", Fmt.Percent(BonusPermille / 10.0, lang)));

        // Do not display "25%" next to a refusal when the wire says 24.999%.
        public static string Meter(int value, int minimum, Lang lang)
        {
            string text = AuthoritativeIslandPresentation.Stat(value, lang);
            return value < minimum * 1000 && text == Fmt.Percent(minimum, lang) ? "<" + text : text;
        }

        public static string Vitals(SliceSnapshot.DragonRow dragon, Lang lang) =>
            Loc.Format("ui.work.vitals", lang,
                ("satiety", Meter(dragon.SatietyMilli, P1Rules.Default.HungerNormalMin, lang)),
                ("energy", Meter(dragon.EnergyMilli, P1Rules.Default.EnergyStopBelow, lang)));

        public static LocalDragonWork Inspect(SliceSnapshot read, SliceSnapshot.DragonRow dragon)
        {
            if (read?.ConfigVersion != 1 || !read.ServerReady || read.CompletedSteps?.Length != 11 ||
                read.ActiveDragons == null || string.IsNullOrWhiteSpace(dragon?.Id) ||
                Array.IndexOf(read.ActiveDragons, dragon) < 0 || read.ActiveDragons.Count(d => d?.Id == dragon.Id) != 1 ||
                dragon.EnergyMilli < 0 || dragon.EnergyMilli > 100000 ||
                dragon.SatietyMilli < 0 || dragon.SatietyMilli > 100000 ||
                dragon.HealthMilli < 0 || dragon.HealthMilli > 100000 ||
                !LocalProductionAptitude.TryGet(dragon.SpeciesId, dragon.Age, out int stars, out int bonus))
                return null;

            // Never round a value up to the admission boundary. The battle
            // health threshold and automatic rotation threshold don't apply.
            var rules = P1Rules.Default;
            var block = dragon.Activity != "idle" ? WorkPreviewBlock.Busy :
                dragon.SatietyMilli < rules.HungerNormalMin * 1000 ? WorkPreviewBlock.Hungry :
                dragon.EnergyMilli < rules.EnergyStopBelow * 1000 ? WorkPreviewBlock.Tired : WorkPreviewBlock.None;
            return new LocalDragonWork(stars, bonus, block);
        }

        public WorkPreviewBlock At(LocalProductionOverview site)
        {
            if (site == null) return WorkPreviewBlock.Unavailable;
            if (Block != WorkPreviewBlock.None) return Block;
            if (site.Upgrading) return WorkPreviewBlock.Upgrading;
            return site.Production.Full ? WorkPreviewBlock.Full : WorkPreviewBlock.None;
        }
    }
}
