using WingsToLight.Core.Text;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.IslandServer;

namespace WingsToLight.QA.Playtester;

// Exercise the normal tutorial on a new QA island. Only this test process has a virtual clock.
internal static class P1Battle
{
    internal static void Prepare(string directory, string[] features)
    {
        if (!Path.IsPathFullyQualified(directory) || Path.Exists(directory))
            throw new IOException("The QA profile must be a new absolute path.");
        long now = DateTimeOffset.UtcNow.AddDays(-3).ToUnixTimeSeconds();
        using var session = new IslandSession(directory, () => now, expeditions: false, survival: false,
            research: false, decorations: false, genetics: false, story: false, evolution: false, achievements: false,
            events: false, forge: false, scrolls: false, weekly: false, festivals: false, layouts: false,
            mastery: false, statuses: false, secondForms: false, history: false, skillSets: false, memories: false, thirdForms: false, formRewards: false, branches: false);
        var current = session.Handle(new IslandRequest());
        var state = current.State;
        // Every feature simulated by the launcher needs a check, even when it defaults to off.
        var enabled = new Dictionary<string, bool>
        {
            ["expeditions"] = state.World.Enabled, ["survival"] = state.Core.Enabled,
            ["research"] = state.Research.Enabled, ["decorations"] = state.Decor.Enabled,
            ["genetics"] = state.Genome.Enabled, ["story"] = state.StoryEnabled,
            ["evolution"] = state.Evolution.Enabled, ["achievements"] = state.AchievementsEnabled,
            ["events"] = state.EventsEnabled, ["forge"] = state.Forge.Enabled,
            ["scrolls"] = state.ScrollsEnabled, ["weekly"] = state.MoreWeekly,
            ["festivals"] = state.Festival.Enabled, ["layouts"] = state.Layouts.Enabled,
            ["mastery"] = state.Mastery.Enabled, ["statuses"] = state.StatusesEnabled,
            ["evolution_e2"] = state.Evolution.SecondEnabled, ["history"] = state.History.Enabled,
            ["skill_sets"] = state.SkillSets.Enabled, ["memories"] = state.Memories.Enabled, ["evolution_e3"] = state.Evolution.ThirdEnabled,
            ["evolution_rewards"] = state.Evolution.RewardsEnabled, ["evolution_branch"] = state.Evolution.BranchEnabled
        };
        foreach (string name in features)
            if (!enabled.ContainsKey(name))
                throw new InvalidOperationException($"Missing P1 battle check for {name}.");
        foreach (var (name, active) in enabled)
            if (active)
                throw new InvalidOperationException($"P1 battle setup inherited {name}.");
        foreach (var step in TutorialPresenter.Steps)
        {
            var prompt = TutorialPresenter.Current(current.State, now, 15, Lang.Vi, P1Rules.Default);
            if (prompt?.Def.Id != step.Id) throw new InvalidOperationException(step.Id);
            now += prompt.SecondsLeft;
            current = session.Handle(new IslandRequest
            {
                Id = Guid.NewGuid().ToString("N"), Uid = current.State.Account.Uid, Sequence = current.Sequence + 1,
                Endpoint = step.Endpoint, Target = prompt.TargetId,
                Payload = step.Endpoint == LeaderCreatePresenter.Endpoint ? "template=f&name=Mộc Lan" : prompt.Payload
            });
            if (current.Receipt?.Accepted != true)
                throw new InvalidOperationException($"{step.Id}: {current.Error ?? current.Receipt?.ErrorCode}");
        }
        if (!current.State.Account.TutorialDone || current.State.Dragons.Count != 1 || current.State.Pve.History.Count != 0)
            throw new InvalidOperationException("Expected a single founder before the first battle.");
    }
}
