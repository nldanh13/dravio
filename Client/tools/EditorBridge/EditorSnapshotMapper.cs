using System;
using System.Linq;
using System.Text.Json;
using Dravio.Core.Network;
using Dravio.Integration.SliceWire;

namespace Dravio.LocalEditorBridge
{
    public static class EditorSnapshotMapper
    {
        public static SliceSnapshot Map(TutorialReadView v)
        {
            if (v == null) throw new ArgumentNullException(nameof(v));
            var t = v.TutorialState;
            return new SliceSnapshot
            {
                Uid = v.Uid, Epoch = v.Epoch, ConfigVersion = v.ConfigVersion, Revision = v.Revision,
                AsOfMilliseconds = v.AsOf.ToUnixTimeMilliseconds(), ServerReady = v.ServerReady,
                HqLevel = v.HqLevel, OwnedCount = v.OwnedCount, PreservedCount = v.PreservedCount,
                CompletedSteps = v.CompletedSteps.ToArray(),
                Wallet = v.Wallet.Select(w => new SliceSnapshot.WalletRow
                { Id = w.Id, Amount = w.Amount, Reserved = w.Reserved }).ToArray(),
                Buildings = v.Buildings.Select(b => new SliceSnapshot.BuildingRow
                { Id = b.Id, DefinitionId = b.DefinitionId, Level = b.Level, X = b.X, Y = b.Y,
                  Rotation = b.Rotation, BufferAmount = b.BufferAmount, BufferResource = b.BufferResource }).ToArray(),
                ActiveDragons = v.ActiveDragons.Select(d => new SliceSnapshot.DragonRow
                { Id = d.Id, SpeciesId = d.SpeciesId, Level = d.Level, Age = d.Age, Activity = d.Activity,
                  SatietyMilli = d.SatietyMilli, EnergyMilli = d.EnergyMilli, HealthMilli = d.HealthMilli,
                  EquippedSkillIds = d.EquippedSkillIds.ToArray() }).ToArray(),
                Eggs = v.Eggs.Select(e => new SliceSnapshot.EggRow { Id = e.Id, SpeciesId = e.SpeciesId }).ToArray(),
                Jobs = v.Jobs.Select(j => new SliceSnapshot.JobRow
                { Id = j.Id, Kind = j.Kind, State = j.State, TargetId = j.TargetId,
                  HasEndAt = j.EndAt.HasValue, EndAtMilliseconds = j.EndAt?.ToUnixTimeMilliseconds() ?? 0 }).ToArray(),
                Quests = v.Quests.Select(q => new SliceSnapshot.QuestRow
                { Id = q.Id, PeriodId = q.PeriodId, Progress = q.Progress, Claimable = q.Claimable, Claimed = q.Claimed }).ToArray(),
                TutorialState = new SliceSnapshot.TutorialRow
                {
                    HasLeader = t.Leader != null, LeaderName = t.Leader?.Name, LeaderTemplate = t.Leader?.Template,
                    HasIntroStartedAt = t.IntroStartedAt.HasValue, IntroStartedAtMilliseconds = t.IntroStartedAt?.ToUnixTimeMilliseconds() ?? 0,
                    StarterEggId = t.StarterEggId, StarterHatchJobId = t.StarterHatchJobId,
                    StarterDragonId = t.StarterDragonId, StarterFarmId = t.StarterFarmId
                }
            };
        }

        public static string Serialize(LocalTransportFrame frame) =>
            JsonSerializer.Serialize(frame, new JsonSerializerOptions { IncludeFields = true });
    }
}
