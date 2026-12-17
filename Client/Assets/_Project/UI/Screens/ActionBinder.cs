using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;

namespace Dravio.UI.Screens
{
    /// <summary>Gắn ActionVM vào UiButton: nhãn, khóa + lý do, chờ; chạm thì điều hướng hoặc gửi lệnh qua CommandBus.</summary>
    public static class ActionBinder
    {
        public static void Apply(UiButton b, ActionVM a)
        {
            b.SetLabel(a.LabelText);
            b.SetEnabled(a.Enabled, a.DisabledReasonText);
            b.SetPending(a.Pending);
            UxId.Tag(b.gameObject, a.UxId);
        }

        public static void Run(GameContext ctx, ActionVM a, System.Action<int> onAccepted = null, UnityEngine.Component source = null)
        {
            if (a == null) return;
            if (a.Target != null)
            {
                ctx.Root.Open(a.Target);
                return;
            }
            if (a.Endpoint == null) return;
            UnityEngine.Vector3? from = source != null ? RewardPopup.CenterOf(source) : (UnityEngine.Vector3?)null;
            ctx.Bus.Send(a.Endpoint, a.TargetId, a.PendingKey ?? a.Endpoint, r =>
            {
                if (!r.Accepted) return;
                // Only animate confirmed collected amounts, including harvest-all; no predicted buffer values.
                foreach (var collected in r.CollectedMilli)
                {
                    var building = ctx.State.Building(collected.Key);
                    var resource = building == null ? null : ctx.Rules.Buildings.Get(building.TypeId)?.Produces;
                    if (resource != null) ctx.Root.PlayHarvest(collected.Key, resource, collected.Value / 1000);
                }
                // Feed feedback only for dragons the receipt actually fed.
                if (r.SatietyAfter.Count > 0) ctx.Root.PlayFed(r.SatietyAfter.Keys);
                if (r.QuestRewards != null && r.QuestRewards.Length > 0)
                    RewardPopup.Show(ctx, r.QuestRewards, from);
                if (r.SkillLearned != null)
                    ctx.Root.Toast(Loc.Format("ui.toast.skill_learned", ("skill", ctx.Rules.Skills.Get(r.SkillLearned)?.Name.Get(Loc.Current) ?? r.SkillLearned)),
                        ToastKind.Success);
                if (r.SkillUpgraded != null)
                    ctx.Root.Toast(Loc.Format("ui.toast.skill_up", ("skill", ctx.Rules.Skills.Get(r.SkillUpgraded)?.Name.Get(Loc.Current) ?? r.SkillUpgraded),
                        ("n", r.SkillLevel.ToString())), ToastKind.Success);
                if (r.LinkedProvider != null) ctx.Root.Toast(Loc.Get("ui.acc.linked"), ToastKind.Success);
                if (r.CraftRecipe != null)
                {
                    var rec = ctx.Rules.Craft.Get(r.CraftRecipe);
                    ctx.Root.Toast(Loc.Format("ui.toast.crafted", ("item", CraftPresenter.OutputName(rec, ctx.Rules).Get(Loc.Current)),
                        ("n", (rec.OutQty * r.CraftQty).ToString())), ToastKind.Success);
                }
                if (r.GearEnhanced != null)
                    ctx.Root.Toast(r.GearEnhanceOk ? Loc.Format("ui.toast.gear_enh_ok", ("n", r.GearLevel.ToString())) : Loc.Get("ui.toast.gear_enh_fail"),
                        r.GearEnhanceOk ? ToastKind.Success : ToastKind.Info);
                if (r.SatietyAfter.Count > 0 && a.TargetId == null)
                    ctx.Root.Toast(Loc.Format("ui.toast.fed_all", ("n", r.SatietyAfter.Count.ToString())), ToastKind.Success);
                else if (r.CollectedResource != null && r.BuildingsCollected == 1 && a.TargetId != null)
                    ctx.Root.Toast(Loc.Format("ui.toast.collected_n",
                        ("n", Fmt.Number(r.CollectedAmount, NumberStyle.Full, Loc.Current)), ("res", Loc.Get("res." + r.CollectedResource))),
                        ToastKind.Success);
                else if (r.BuildingsCollected > 0)
                    ctx.Root.Toast(Loc.Get("ui.toast.collected"), ToastKind.Success);
                else if (r.StartedJob != null && r.StartedJob.Kind == JobKind.Breed)
                    ctx.Root.Toast(Loc.Get("ui.toast.breed_started"), ToastKind.Success);
                else if (r.StartedJob != null && r.StartedJob.Kind == JobKind.Incubate)
                    ctx.Root.Toast(Loc.Format("ui.toast.hatch_started",
                        ("species", HatchPresenter.EggName(r.StartedJob.SpeciesId, Loc.Current, ctx.Rules.Species))), ToastKind.Success);
                else if (r.StartedJob != null)
                    ctx.Root.Toast(Loc.Format("ui.toast.upgrade_started",
                        ("building", r.StartedJob.BuildingName.Get(Loc.Current)), ("n", r.StartedJob.TargetLevel.ToString())),
                        ToastKind.Success);
                onAccepted?.Invoke(r.SatietyAfter.Count);
            }, a.Payload);
        }
    }
}
