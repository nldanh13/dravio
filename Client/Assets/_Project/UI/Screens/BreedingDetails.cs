using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.Screens
{
    /// <summary>Names and disclosed traits shared by the pair, nest and receipt views.</summary>
    internal static class BreedingDetails
    {
        public static string Pair(GameContext ctx, string[] ids)
        {
            if (ids?.Length != 2) return null;
            string Name(string id)
            {
                var d = ctx.State.AnyDragon(id);
                return d == null ? Loc.Get("ui.gene.released") : DragonPresenter.DisplayName(d, Loc.Current);
            }
            return Name(ids[0]) + "  ×  " + Name(ids[1]);
        }

        public static void ParentLine(RectTransform host, GameContext ctx, string[] ids, string uxId)
        {
            var pair = Pair(ctx, ids);
            if (pair == null) return;
            var text = Ui.Text(host, "Parents", Loc.Get("ui.gene.parents") + "  ·  " + pair,
                Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UxId.Tag(text.gameObject, uxId);
        }

        public static void ParentTraits(RectTransform host, GameContext ctx, string a, string b)
        {
            bool hasHeader = false;
            foreach (string id in new[] { a, b })
            {
                var d = ctx.State.Dragon(id);
                if (d == null) continue;
                var traits = DragonTabsPresenter.Appearance(d, Loc.Current);
                if (traits.Count == 0) continue;
                if (!hasHeader) Pve.Header(host, Loc.Get("ui.breed.traits"), null);
                hasHeader = true;
                Ui.Text(host, "Parent", DragonPresenter.DisplayName(d, Loc.Current), Tokens.TypeBody,
                    Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
                Traits(host, traits, "breed.trait");
            }
        }

        public static void Offspring(RectTransform host, GameContext ctx, DragonState dragon)
        {
            if (dragon.ParentIds?.Length != 2) return;
            ParentLine(host, ctx, dragon.ParentIds, "reveal.parents");
            var traits = DragonTabsPresenter.Appearance(dragon, Loc.Current);
            if (traits.Count == 0) return;
            Pve.Header(host, Loc.Get("ui.breed.inherited"), Loc.Format("ui.breed.known_genes", ("n", traits.Count.ToString())));
            Traits(host, traits, "reveal.trait");
        }

        // Keep the receipt short. The complete set is available on the Genes tab.
        static void Traits(RectTransform host, List<GeneChipVM> traits, string uxId)
        {
            for (int i = 0; i < traits.Count && i < 3; i++)
            {
                var chip = traits[i];
                var text = Ui.Text(host, "Trait", chip.NameText + "  ·  " + chip.ValueText,
                    Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                UxId.Tag(text.gameObject, uxId);
            }
        }

#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
        public static void AddDemoSkip(RectTransform host, GameContext ctx, string jobId, string uxId)
        {
            if (!ctx.BreedingDemo || !ctx.CanSkipDemoJob(jobId)) return;
            var skip = Ui.Button(host, ButtonKind.Secondary, Loc.Get("ui.breed.demo_skip"), uxId);
            Ui.Size(skip, null, Tokens.TouchMin);
            skip.Clicked += () => ctx.SkipDemoJob(jobId);
        }
#endif
    }
}
