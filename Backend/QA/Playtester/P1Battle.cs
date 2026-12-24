using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.IslandServer;

namespace Dravio.QA.Playtester;

// Exercise the normal tutorial on a new QA island. Only this test process has a virtual clock.
internal static class P1Battle
{
    internal static void Prepare(string directory)
    {
        if (!Path.IsPathFullyQualified(directory) || Path.Exists(directory))
            throw new IOException("The QA profile must be a new absolute path.");
        long now = DateTimeOffset.UtcNow.AddDays(-3).ToUnixTimeSeconds();
        using var session = new IslandSession(directory, () => now, expeditions: false, survival: false,
            research: false, decorations: false, genetics: false, story: false, evolution: false, achievements: false,
            events: false, forge: false, scrolls: false, weekly: false, festivals: false, layouts: false, mastery: false);
        var current = session.Handle(new IslandRequest());
        var state = current.State;
        if (state.World.Enabled || state.Core.Enabled || state.Research.Enabled || state.Decor.Enabled ||
            state.Genome.Enabled || state.StoryEnabled || state.Evolution.Enabled || state.AchievementsEnabled ||
            state.EventsEnabled || state.Forge.Enabled || state.ScrollsEnabled || state.MoreWeekly ||
            state.Festival.Enabled || state.Layouts.Enabled || state.Mastery.Enabled)
            throw new InvalidOperationException("P1 battle setup inherited an optional feature.");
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
