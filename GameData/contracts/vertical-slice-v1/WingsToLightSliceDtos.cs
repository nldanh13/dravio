// GENERATED from vertical-slice-wire-v1 + pinned V4. DO NOT EDIT.
// Local integration DTO shape only; validate raw JSON, enums, ranges and semantics before use.
#nullable enable
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace WingsToLight.Contracts.SliceV1
{
public sealed class SessionBootstrapRequest
{
    [JsonPropertyName("protocol_version")]
    public long ProtocolVersion { get; set; }
    [JsonPropertyName("app_version")]
    public string AppVersion { get; set; } = default!;
}

public sealed class SessionBootstrapResponseReadySnapshotWalletItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
    [JsonPropertyName("reserved")]
    public long Reserved { get; set; }
}

public sealed class SessionBootstrapResponseReadySnapshotBuildingsItem
{
    [JsonPropertyName("building_id")]
    public string BuildingId { get; set; } = default!;
    [JsonPropertyName("def_id")]
    public string DefId { get; set; } = default!;
    [JsonPropertyName("level")]
    public long Level { get; set; }
    [JsonPropertyName("x")]
    public long X { get; set; }
    [JsonPropertyName("y")]
    public long Y { get; set; }
    [JsonPropertyName("rotation")]
    public long Rotation { get; set; }
    [JsonPropertyName("buffer_amount")]
    public long BufferAmount { get; set; }
    [JsonPropertyName("buffer_resource")]
    public string? BufferResource { get; set; }
}

public sealed class SessionBootstrapResponseReadySnapshotActiveDragonsItem
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("species_id")]
    public string SpeciesId { get; set; } = default!;
    [JsonPropertyName("level")]
    public long Level { get; set; }
    [JsonPropertyName("age")]
    public string Age { get; set; } = default!;
    [JsonPropertyName("satiety_milli")]
    public long SatietyMilli { get; set; }
    [JsonPropertyName("energy_milli")]
    public long EnergyMilli { get; set; }
    [JsonPropertyName("health_milli")]
    public long HealthMilli { get; set; }
    [JsonPropertyName("activity")]
    public string Activity { get; set; } = default!;
    [JsonPropertyName("equipped_skill_ids")]
    public List<string> EquippedSkillIds { get; set; } = default!;
}

public sealed class SessionBootstrapResponseReadySnapshotEggsItem
{
    [JsonPropertyName("egg_id")]
    public string EggId { get; set; } = default!;
    [JsonPropertyName("species_id")]
    public string SpeciesId { get; set; } = default!;
}

public sealed class SessionBootstrapResponseReadySnapshotJobsItem
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
    [JsonPropertyName("kind")]
    public string Kind { get; set; } = default!;
    [JsonPropertyName("state")]
    public string State { get; set; } = default!;
    [JsonPropertyName("target_id")]
    public string TargetId { get; set; } = default!;
    [JsonPropertyName("end_at")]
    public string? EndAt { get; set; }
}

public sealed class SessionBootstrapResponseReadySnapshotQuestsItem
{
    [JsonPropertyName("quest_id")]
    public string QuestId { get; set; } = default!;
    [JsonPropertyName("period_id")]
    public string PeriodId { get; set; } = default!;
    [JsonPropertyName("progress")]
    public long Progress { get; set; }
    [JsonPropertyName("claimable")]
    public bool Claimable { get; set; }
    [JsonPropertyName("claimed")]
    public bool Claimed { get; set; }
}

public sealed class SessionBootstrapResponseReadySnapshotTutorialStateLeader
{
    [JsonPropertyName("template")]
    public string Template { get; set; } = default!;
    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;
}

public sealed class SessionBootstrapResponseReadySnapshotTutorialState
{
    [JsonPropertyName("leader")]
    public SessionBootstrapResponseReadySnapshotTutorialStateLeader? Leader { get; set; }
    [JsonPropertyName("intro_started_at")]
    public string? IntroStartedAt { get; set; }
    [JsonPropertyName("starter_egg_id")]
    public string? StarterEggId { get; set; }
    [JsonPropertyName("starter_hatch_job_id")]
    public string? StarterHatchJobId { get; set; }
    [JsonPropertyName("starter_dragon_id")]
    public string? StarterDragonId { get; set; }
    [JsonPropertyName("starter_farm_id")]
    public string? StarterFarmId { get; set; }
}

public sealed class SessionBootstrapResponseReadySnapshot
{
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("as_of")]
    public string AsOf { get; set; } = default!;
    [JsonPropertyName("tutorial_completed")]
    public List<string> TutorialCompleted { get; set; } = default!;
    [JsonPropertyName("hq_level")]
    public long HqLevel { get; set; }
    [JsonPropertyName("wallet")]
    public List<SessionBootstrapResponseReadySnapshotWalletItem> Wallet { get; set; } = default!;
    [JsonPropertyName("buildings")]
    public List<SessionBootstrapResponseReadySnapshotBuildingsItem> Buildings { get; set; } = default!;
    [JsonPropertyName("active_dragons")]
    public List<SessionBootstrapResponseReadySnapshotActiveDragonsItem> ActiveDragons { get; set; } = default!;
    [JsonPropertyName("owned_count")]
    public long OwnedCount { get; set; }
    [JsonPropertyName("preserved_count")]
    public long PreservedCount { get; set; }
    [JsonPropertyName("eggs")]
    public List<SessionBootstrapResponseReadySnapshotEggsItem> Eggs { get; set; } = default!;
    [JsonPropertyName("jobs")]
    public List<SessionBootstrapResponseReadySnapshotJobsItem> Jobs { get; set; } = default!;
    [JsonPropertyName("quests")]
    public List<SessionBootstrapResponseReadySnapshotQuestsItem> Quests { get; set; } = default!;
    [JsonPropertyName("tutorial_state")]
    public SessionBootstrapResponseReadySnapshotTutorialState TutorialState { get; set; } = default!;
}

public sealed class SessionBootstrapResponseReady
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("snapshot")]
    public SessionBootstrapResponseReadySnapshot Snapshot { get; set; } = default!;
}

public sealed class SessionBootstrapResponseSyncingSnapshotWalletItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
    [JsonPropertyName("reserved")]
    public long Reserved { get; set; }
}

public sealed class SessionBootstrapResponseSyncingSnapshotBuildingsItem
{
    [JsonPropertyName("building_id")]
    public string BuildingId { get; set; } = default!;
    [JsonPropertyName("def_id")]
    public string DefId { get; set; } = default!;
    [JsonPropertyName("level")]
    public long Level { get; set; }
    [JsonPropertyName("x")]
    public long X { get; set; }
    [JsonPropertyName("y")]
    public long Y { get; set; }
    [JsonPropertyName("rotation")]
    public long Rotation { get; set; }
    [JsonPropertyName("buffer_amount")]
    public long BufferAmount { get; set; }
    [JsonPropertyName("buffer_resource")]
    public string? BufferResource { get; set; }
}

public sealed class SessionBootstrapResponseSyncingSnapshotActiveDragonsItem
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("species_id")]
    public string SpeciesId { get; set; } = default!;
    [JsonPropertyName("level")]
    public long Level { get; set; }
    [JsonPropertyName("age")]
    public string Age { get; set; } = default!;
    [JsonPropertyName("satiety_milli")]
    public long SatietyMilli { get; set; }
    [JsonPropertyName("energy_milli")]
    public long EnergyMilli { get; set; }
    [JsonPropertyName("health_milli")]
    public long HealthMilli { get; set; }
    [JsonPropertyName("activity")]
    public string Activity { get; set; } = default!;
    [JsonPropertyName("equipped_skill_ids")]
    public List<string> EquippedSkillIds { get; set; } = default!;
}

public sealed class SessionBootstrapResponseSyncingSnapshotEggsItem
{
    [JsonPropertyName("egg_id")]
    public string EggId { get; set; } = default!;
    [JsonPropertyName("species_id")]
    public string SpeciesId { get; set; } = default!;
}

public sealed class SessionBootstrapResponseSyncingSnapshotJobsItem
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
    [JsonPropertyName("kind")]
    public string Kind { get; set; } = default!;
    [JsonPropertyName("state")]
    public string State { get; set; } = default!;
    [JsonPropertyName("target_id")]
    public string TargetId { get; set; } = default!;
    [JsonPropertyName("end_at")]
    public string? EndAt { get; set; }
}

public sealed class SessionBootstrapResponseSyncingSnapshotQuestsItem
{
    [JsonPropertyName("quest_id")]
    public string QuestId { get; set; } = default!;
    [JsonPropertyName("period_id")]
    public string PeriodId { get; set; } = default!;
    [JsonPropertyName("progress")]
    public long Progress { get; set; }
    [JsonPropertyName("claimable")]
    public bool Claimable { get; set; }
    [JsonPropertyName("claimed")]
    public bool Claimed { get; set; }
}

public sealed class SessionBootstrapResponseSyncingSnapshotTutorialStateLeader
{
    [JsonPropertyName("template")]
    public string Template { get; set; } = default!;
    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;
}

public sealed class SessionBootstrapResponseSyncingSnapshotTutorialState
{
    [JsonPropertyName("leader")]
    public SessionBootstrapResponseSyncingSnapshotTutorialStateLeader? Leader { get; set; }
    [JsonPropertyName("intro_started_at")]
    public string? IntroStartedAt { get; set; }
    [JsonPropertyName("starter_egg_id")]
    public string? StarterEggId { get; set; }
    [JsonPropertyName("starter_hatch_job_id")]
    public string? StarterHatchJobId { get; set; }
    [JsonPropertyName("starter_dragon_id")]
    public string? StarterDragonId { get; set; }
    [JsonPropertyName("starter_farm_id")]
    public string? StarterFarmId { get; set; }
}

public sealed class SessionBootstrapResponseSyncingSnapshot
{
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("as_of")]
    public string AsOf { get; set; } = default!;
    [JsonPropertyName("tutorial_completed")]
    public List<string> TutorialCompleted { get; set; } = default!;
    [JsonPropertyName("hq_level")]
    public long HqLevel { get; set; }
    [JsonPropertyName("wallet")]
    public List<SessionBootstrapResponseSyncingSnapshotWalletItem> Wallet { get; set; } = default!;
    [JsonPropertyName("buildings")]
    public List<SessionBootstrapResponseSyncingSnapshotBuildingsItem> Buildings { get; set; } = default!;
    [JsonPropertyName("active_dragons")]
    public List<SessionBootstrapResponseSyncingSnapshotActiveDragonsItem> ActiveDragons { get; set; } = default!;
    [JsonPropertyName("owned_count")]
    public long OwnedCount { get; set; }
    [JsonPropertyName("preserved_count")]
    public long PreservedCount { get; set; }
    [JsonPropertyName("eggs")]
    public List<SessionBootstrapResponseSyncingSnapshotEggsItem> Eggs { get; set; } = default!;
    [JsonPropertyName("jobs")]
    public List<SessionBootstrapResponseSyncingSnapshotJobsItem> Jobs { get; set; } = default!;
    [JsonPropertyName("quests")]
    public List<SessionBootstrapResponseSyncingSnapshotQuestsItem> Quests { get; set; } = default!;
    [JsonPropertyName("tutorial_state")]
    public SessionBootstrapResponseSyncingSnapshotTutorialState TutorialState { get; set; } = default!;
}

public sealed class SessionBootstrapResponseSyncing
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("snapshot")]
    public SessionBootstrapResponseSyncingSnapshot Snapshot { get; set; } = default!;
    [JsonPropertyName("retry_after_ms")]
    public long RetryAfterMs { get; set; }
}

public sealed class SessionBootstrapResponseTakeoverRequired
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("expected_previous_epoch")]
    public long ExpectedPreviousEpoch { get; set; }
}

public sealed class SessionBootstrapResponseRejectedErrorParams
{

}

public sealed class SessionBootstrapResponseRejected
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public SessionBootstrapResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class SessionTakeoverRequest
{
    [JsonPropertyName("protocol_version")]
    public long ProtocolVersion { get; set; }
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_previous_epoch")]
    public long ExpectedPreviousEpoch { get; set; }
    [JsonPropertyName("confirm")]
    public bool Confirm { get; set; }
}

public sealed class SessionTakeoverResponseCommitted
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
}

public sealed class SessionTakeoverResponseRejectedErrorParams
{

}

public sealed class SessionTakeoverResponseRejected
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public SessionTakeoverResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class SessionDeltaRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("since_revision")]
    public long SinceRevision { get; set; }
}

public sealed class SessionDeltaResponseDeltaChangesItemWalletItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
    [JsonPropertyName("reserved")]
    public long Reserved { get; set; }
}

public sealed class SessionDeltaResponseDeltaChangesItemBuildingsUpsertItem
{
    [JsonPropertyName("building_id")]
    public string BuildingId { get; set; } = default!;
    [JsonPropertyName("def_id")]
    public string DefId { get; set; } = default!;
    [JsonPropertyName("level")]
    public long Level { get; set; }
    [JsonPropertyName("x")]
    public long X { get; set; }
    [JsonPropertyName("y")]
    public long Y { get; set; }
    [JsonPropertyName("rotation")]
    public long Rotation { get; set; }
    [JsonPropertyName("buffer_amount")]
    public long BufferAmount { get; set; }
    [JsonPropertyName("buffer_resource")]
    public string? BufferResource { get; set; }
}

public sealed class SessionDeltaResponseDeltaChangesItemDragonsUpsertItem
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("species_id")]
    public string SpeciesId { get; set; } = default!;
    [JsonPropertyName("level")]
    public long Level { get; set; }
    [JsonPropertyName("age")]
    public string Age { get; set; } = default!;
    [JsonPropertyName("satiety_milli")]
    public long SatietyMilli { get; set; }
    [JsonPropertyName("energy_milli")]
    public long EnergyMilli { get; set; }
    [JsonPropertyName("health_milli")]
    public long HealthMilli { get; set; }
    [JsonPropertyName("activity")]
    public string Activity { get; set; } = default!;
    [JsonPropertyName("equipped_skill_ids")]
    public List<string> EquippedSkillIds { get; set; } = default!;
}

public sealed class SessionDeltaResponseDeltaChangesItemEggsUpsertItem
{
    [JsonPropertyName("egg_id")]
    public string EggId { get; set; } = default!;
    [JsonPropertyName("species_id")]
    public string SpeciesId { get; set; } = default!;
}

public sealed class SessionDeltaResponseDeltaChangesItemJobsUpsertItem
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
    [JsonPropertyName("kind")]
    public string Kind { get; set; } = default!;
    [JsonPropertyName("state")]
    public string State { get; set; } = default!;
    [JsonPropertyName("target_id")]
    public string TargetId { get; set; } = default!;
    [JsonPropertyName("end_at")]
    public string? EndAt { get; set; }
}

public sealed class SessionDeltaResponseDeltaChangesItemQuestsUpsertItem
{
    [JsonPropertyName("quest_id")]
    public string QuestId { get; set; } = default!;
    [JsonPropertyName("period_id")]
    public string PeriodId { get; set; } = default!;
    [JsonPropertyName("progress")]
    public long Progress { get; set; }
    [JsonPropertyName("claimable")]
    public bool Claimable { get; set; }
    [JsonPropertyName("claimed")]
    public bool Claimed { get; set; }
}

public sealed class SessionDeltaResponseDeltaChangesItemQuestsRemovedItem
{
    [JsonPropertyName("quest_id")]
    public string QuestId { get; set; } = default!;
    [JsonPropertyName("period_id")]
    public string PeriodId { get; set; } = default!;
}

public sealed class SessionDeltaResponseDeltaChangesItemTutorialStateLeader
{
    [JsonPropertyName("template")]
    public string Template { get; set; } = default!;
    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;
}

public sealed class SessionDeltaResponseDeltaChangesItemTutorialState
{
    [JsonPropertyName("leader")]
    public SessionDeltaResponseDeltaChangesItemTutorialStateLeader? Leader { get; set; }
    [JsonPropertyName("intro_started_at")]
    public string? IntroStartedAt { get; set; }
    [JsonPropertyName("starter_egg_id")]
    public string? StarterEggId { get; set; }
    [JsonPropertyName("starter_hatch_job_id")]
    public string? StarterHatchJobId { get; set; }
    [JsonPropertyName("starter_dragon_id")]
    public string? StarterDragonId { get; set; }
    [JsonPropertyName("starter_farm_id")]
    public string? StarterFarmId { get; set; }
}

public sealed class SessionDeltaResponseDeltaChangesItem
{
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("as_of")]
    public string AsOf { get; set; } = default!;
    [JsonPropertyName("hq_level")]
    public long HqLevel { get; set; }
    [JsonPropertyName("tutorial_completed")]
    public List<string> TutorialCompleted { get; set; } = default!;
    [JsonPropertyName("wallet")]
    public List<SessionDeltaResponseDeltaChangesItemWalletItem> Wallet { get; set; } = default!;
    [JsonPropertyName("owned_count")]
    public long OwnedCount { get; set; }
    [JsonPropertyName("preserved_count")]
    public long PreservedCount { get; set; }
    [JsonPropertyName("buildings_upsert")]
    public List<SessionDeltaResponseDeltaChangesItemBuildingsUpsertItem> BuildingsUpsert { get; set; } = default!;
    [JsonPropertyName("buildings_removed")]
    public List<string> BuildingsRemoved { get; set; } = default!;
    [JsonPropertyName("dragons_upsert")]
    public List<SessionDeltaResponseDeltaChangesItemDragonsUpsertItem> DragonsUpsert { get; set; } = default!;
    [JsonPropertyName("dragons_removed")]
    public List<string> DragonsRemoved { get; set; } = default!;
    [JsonPropertyName("eggs_upsert")]
    public List<SessionDeltaResponseDeltaChangesItemEggsUpsertItem> EggsUpsert { get; set; } = default!;
    [JsonPropertyName("eggs_removed")]
    public List<string> EggsRemoved { get; set; } = default!;
    [JsonPropertyName("jobs_upsert")]
    public List<SessionDeltaResponseDeltaChangesItemJobsUpsertItem> JobsUpsert { get; set; } = default!;
    [JsonPropertyName("jobs_removed")]
    public List<string> JobsRemoved { get; set; } = default!;
    [JsonPropertyName("quests_upsert")]
    public List<SessionDeltaResponseDeltaChangesItemQuestsUpsertItem> QuestsUpsert { get; set; } = default!;
    [JsonPropertyName("quests_removed")]
    public List<SessionDeltaResponseDeltaChangesItemQuestsRemovedItem> QuestsRemoved { get; set; } = default!;
    [JsonPropertyName("tutorial_state")]
    public SessionDeltaResponseDeltaChangesItemTutorialState TutorialState { get; set; } = default!;
}

public sealed class SessionDeltaResponseDelta
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("from_revision")]
    public long FromRevision { get; set; }
    [JsonPropertyName("changes")]
    public List<SessionDeltaResponseDeltaChangesItem> Changes { get; set; } = default!;
}

public sealed class SessionDeltaResponseReadySnapshotWalletItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
    [JsonPropertyName("reserved")]
    public long Reserved { get; set; }
}

public sealed class SessionDeltaResponseReadySnapshotBuildingsItem
{
    [JsonPropertyName("building_id")]
    public string BuildingId { get; set; } = default!;
    [JsonPropertyName("def_id")]
    public string DefId { get; set; } = default!;
    [JsonPropertyName("level")]
    public long Level { get; set; }
    [JsonPropertyName("x")]
    public long X { get; set; }
    [JsonPropertyName("y")]
    public long Y { get; set; }
    [JsonPropertyName("rotation")]
    public long Rotation { get; set; }
    [JsonPropertyName("buffer_amount")]
    public long BufferAmount { get; set; }
    [JsonPropertyName("buffer_resource")]
    public string? BufferResource { get; set; }
}

public sealed class SessionDeltaResponseReadySnapshotActiveDragonsItem
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("species_id")]
    public string SpeciesId { get; set; } = default!;
    [JsonPropertyName("level")]
    public long Level { get; set; }
    [JsonPropertyName("age")]
    public string Age { get; set; } = default!;
    [JsonPropertyName("satiety_milli")]
    public long SatietyMilli { get; set; }
    [JsonPropertyName("energy_milli")]
    public long EnergyMilli { get; set; }
    [JsonPropertyName("health_milli")]
    public long HealthMilli { get; set; }
    [JsonPropertyName("activity")]
    public string Activity { get; set; } = default!;
    [JsonPropertyName("equipped_skill_ids")]
    public List<string> EquippedSkillIds { get; set; } = default!;
}

public sealed class SessionDeltaResponseReadySnapshotEggsItem
{
    [JsonPropertyName("egg_id")]
    public string EggId { get; set; } = default!;
    [JsonPropertyName("species_id")]
    public string SpeciesId { get; set; } = default!;
}

public sealed class SessionDeltaResponseReadySnapshotJobsItem
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
    [JsonPropertyName("kind")]
    public string Kind { get; set; } = default!;
    [JsonPropertyName("state")]
    public string State { get; set; } = default!;
    [JsonPropertyName("target_id")]
    public string TargetId { get; set; } = default!;
    [JsonPropertyName("end_at")]
    public string? EndAt { get; set; }
}

public sealed class SessionDeltaResponseReadySnapshotQuestsItem
{
    [JsonPropertyName("quest_id")]
    public string QuestId { get; set; } = default!;
    [JsonPropertyName("period_id")]
    public string PeriodId { get; set; } = default!;
    [JsonPropertyName("progress")]
    public long Progress { get; set; }
    [JsonPropertyName("claimable")]
    public bool Claimable { get; set; }
    [JsonPropertyName("claimed")]
    public bool Claimed { get; set; }
}

public sealed class SessionDeltaResponseReadySnapshotTutorialStateLeader
{
    [JsonPropertyName("template")]
    public string Template { get; set; } = default!;
    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;
}

public sealed class SessionDeltaResponseReadySnapshotTutorialState
{
    [JsonPropertyName("leader")]
    public SessionDeltaResponseReadySnapshotTutorialStateLeader? Leader { get; set; }
    [JsonPropertyName("intro_started_at")]
    public string? IntroStartedAt { get; set; }
    [JsonPropertyName("starter_egg_id")]
    public string? StarterEggId { get; set; }
    [JsonPropertyName("starter_hatch_job_id")]
    public string? StarterHatchJobId { get; set; }
    [JsonPropertyName("starter_dragon_id")]
    public string? StarterDragonId { get; set; }
    [JsonPropertyName("starter_farm_id")]
    public string? StarterFarmId { get; set; }
}

public sealed class SessionDeltaResponseReadySnapshot
{
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("as_of")]
    public string AsOf { get; set; } = default!;
    [JsonPropertyName("tutorial_completed")]
    public List<string> TutorialCompleted { get; set; } = default!;
    [JsonPropertyName("hq_level")]
    public long HqLevel { get; set; }
    [JsonPropertyName("wallet")]
    public List<SessionDeltaResponseReadySnapshotWalletItem> Wallet { get; set; } = default!;
    [JsonPropertyName("buildings")]
    public List<SessionDeltaResponseReadySnapshotBuildingsItem> Buildings { get; set; } = default!;
    [JsonPropertyName("active_dragons")]
    public List<SessionDeltaResponseReadySnapshotActiveDragonsItem> ActiveDragons { get; set; } = default!;
    [JsonPropertyName("owned_count")]
    public long OwnedCount { get; set; }
    [JsonPropertyName("preserved_count")]
    public long PreservedCount { get; set; }
    [JsonPropertyName("eggs")]
    public List<SessionDeltaResponseReadySnapshotEggsItem> Eggs { get; set; } = default!;
    [JsonPropertyName("jobs")]
    public List<SessionDeltaResponseReadySnapshotJobsItem> Jobs { get; set; } = default!;
    [JsonPropertyName("quests")]
    public List<SessionDeltaResponseReadySnapshotQuestsItem> Quests { get; set; } = default!;
    [JsonPropertyName("tutorial_state")]
    public SessionDeltaResponseReadySnapshotTutorialState TutorialState { get; set; } = default!;
}

public sealed class SessionDeltaResponseReady
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("snapshot")]
    public SessionDeltaResponseReadySnapshot Snapshot { get; set; } = default!;
}

public sealed class SessionDeltaResponseSyncingSnapshotWalletItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
    [JsonPropertyName("reserved")]
    public long Reserved { get; set; }
}

public sealed class SessionDeltaResponseSyncingSnapshotBuildingsItem
{
    [JsonPropertyName("building_id")]
    public string BuildingId { get; set; } = default!;
    [JsonPropertyName("def_id")]
    public string DefId { get; set; } = default!;
    [JsonPropertyName("level")]
    public long Level { get; set; }
    [JsonPropertyName("x")]
    public long X { get; set; }
    [JsonPropertyName("y")]
    public long Y { get; set; }
    [JsonPropertyName("rotation")]
    public long Rotation { get; set; }
    [JsonPropertyName("buffer_amount")]
    public long BufferAmount { get; set; }
    [JsonPropertyName("buffer_resource")]
    public string? BufferResource { get; set; }
}

public sealed class SessionDeltaResponseSyncingSnapshotActiveDragonsItem
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("species_id")]
    public string SpeciesId { get; set; } = default!;
    [JsonPropertyName("level")]
    public long Level { get; set; }
    [JsonPropertyName("age")]
    public string Age { get; set; } = default!;
    [JsonPropertyName("satiety_milli")]
    public long SatietyMilli { get; set; }
    [JsonPropertyName("energy_milli")]
    public long EnergyMilli { get; set; }
    [JsonPropertyName("health_milli")]
    public long HealthMilli { get; set; }
    [JsonPropertyName("activity")]
    public string Activity { get; set; } = default!;
    [JsonPropertyName("equipped_skill_ids")]
    public List<string> EquippedSkillIds { get; set; } = default!;
}

public sealed class SessionDeltaResponseSyncingSnapshotEggsItem
{
    [JsonPropertyName("egg_id")]
    public string EggId { get; set; } = default!;
    [JsonPropertyName("species_id")]
    public string SpeciesId { get; set; } = default!;
}

public sealed class SessionDeltaResponseSyncingSnapshotJobsItem
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
    [JsonPropertyName("kind")]
    public string Kind { get; set; } = default!;
    [JsonPropertyName("state")]
    public string State { get; set; } = default!;
    [JsonPropertyName("target_id")]
    public string TargetId { get; set; } = default!;
    [JsonPropertyName("end_at")]
    public string? EndAt { get; set; }
}

public sealed class SessionDeltaResponseSyncingSnapshotQuestsItem
{
    [JsonPropertyName("quest_id")]
    public string QuestId { get; set; } = default!;
    [JsonPropertyName("period_id")]
    public string PeriodId { get; set; } = default!;
    [JsonPropertyName("progress")]
    public long Progress { get; set; }
    [JsonPropertyName("claimable")]
    public bool Claimable { get; set; }
    [JsonPropertyName("claimed")]
    public bool Claimed { get; set; }
}

public sealed class SessionDeltaResponseSyncingSnapshotTutorialStateLeader
{
    [JsonPropertyName("template")]
    public string Template { get; set; } = default!;
    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;
}

public sealed class SessionDeltaResponseSyncingSnapshotTutorialState
{
    [JsonPropertyName("leader")]
    public SessionDeltaResponseSyncingSnapshotTutorialStateLeader? Leader { get; set; }
    [JsonPropertyName("intro_started_at")]
    public string? IntroStartedAt { get; set; }
    [JsonPropertyName("starter_egg_id")]
    public string? StarterEggId { get; set; }
    [JsonPropertyName("starter_hatch_job_id")]
    public string? StarterHatchJobId { get; set; }
    [JsonPropertyName("starter_dragon_id")]
    public string? StarterDragonId { get; set; }
    [JsonPropertyName("starter_farm_id")]
    public string? StarterFarmId { get; set; }
}

public sealed class SessionDeltaResponseSyncingSnapshot
{
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("as_of")]
    public string AsOf { get; set; } = default!;
    [JsonPropertyName("tutorial_completed")]
    public List<string> TutorialCompleted { get; set; } = default!;
    [JsonPropertyName("hq_level")]
    public long HqLevel { get; set; }
    [JsonPropertyName("wallet")]
    public List<SessionDeltaResponseSyncingSnapshotWalletItem> Wallet { get; set; } = default!;
    [JsonPropertyName("buildings")]
    public List<SessionDeltaResponseSyncingSnapshotBuildingsItem> Buildings { get; set; } = default!;
    [JsonPropertyName("active_dragons")]
    public List<SessionDeltaResponseSyncingSnapshotActiveDragonsItem> ActiveDragons { get; set; } = default!;
    [JsonPropertyName("owned_count")]
    public long OwnedCount { get; set; }
    [JsonPropertyName("preserved_count")]
    public long PreservedCount { get; set; }
    [JsonPropertyName("eggs")]
    public List<SessionDeltaResponseSyncingSnapshotEggsItem> Eggs { get; set; } = default!;
    [JsonPropertyName("jobs")]
    public List<SessionDeltaResponseSyncingSnapshotJobsItem> Jobs { get; set; } = default!;
    [JsonPropertyName("quests")]
    public List<SessionDeltaResponseSyncingSnapshotQuestsItem> Quests { get; set; } = default!;
    [JsonPropertyName("tutorial_state")]
    public SessionDeltaResponseSyncingSnapshotTutorialState TutorialState { get; set; } = default!;
}

public sealed class SessionDeltaResponseSyncing
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("snapshot")]
    public SessionDeltaResponseSyncingSnapshot Snapshot { get; set; } = default!;
    [JsonPropertyName("retry_after_ms")]
    public long RetryAfterMs { get; set; }
}

public sealed class SessionDeltaResponseRejectedErrorParams
{

}

public sealed class SessionDeltaResponseRejected
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public SessionDeltaResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class RegionProfileConfirmRequestPayload
{

}

public sealed class RegionProfileConfirmRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public RegionProfileConfirmRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
}

public sealed class RegionProfileConfirmResponseCommittedResult
{
    [JsonPropertyName("step_id")]
    public string StepId { get; set; } = default!;
}

public sealed class RegionProfileConfirmResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public RegionProfileConfirmResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class RegionProfileConfirmResponseRejectedErrorParams
{

}

public sealed class RegionProfileConfirmResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public RegionProfileConfirmResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class IntroCompleteOrSkipRequestPayload
{
    [JsonPropertyName("mode")]
    public string Mode { get; set; } = default!;
}

public sealed class IntroCompleteOrSkipRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public IntroCompleteOrSkipRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
}

public sealed class IntroCompleteOrSkipResponseCommittedResult
{
    [JsonPropertyName("step_id")]
    public string StepId { get; set; } = default!;
}

public sealed class IntroCompleteOrSkipResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public IntroCompleteOrSkipResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class IntroCompleteOrSkipResponseRejectedErrorParams
{

}

public sealed class IntroCompleteOrSkipResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public IntroCompleteOrSkipResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class LeaderCreateRequestPayload
{
    [JsonPropertyName("template")]
    public string Template { get; set; } = default!;
    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;
}

public sealed class LeaderCreateRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public LeaderCreateRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
}

public sealed class LeaderCreateResponseCommittedResultLeader
{
    [JsonPropertyName("template")]
    public string Template { get; set; } = default!;
    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;
}

public sealed class LeaderCreateResponseCommittedResult
{
    [JsonPropertyName("step_id")]
    public string StepId { get; set; } = default!;
    [JsonPropertyName("leader")]
    public LeaderCreateResponseCommittedResultLeader Leader { get; set; } = default!;
}

public sealed class LeaderCreateResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public LeaderCreateResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class LeaderCreateResponseRejectedErrorParams
{

}

public sealed class LeaderCreateResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public LeaderCreateResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class TutorialFindEggRequestPayload
{

}

public sealed class TutorialFindEggRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public TutorialFindEggRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
}

public sealed class TutorialFindEggResponseCommittedResult
{
    [JsonPropertyName("step_id")]
    public string StepId { get; set; } = default!;
    [JsonPropertyName("egg_id")]
    public string EggId { get; set; } = default!;
}

public sealed class TutorialFindEggResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public TutorialFindEggResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class TutorialFindEggResponseRejectedErrorParams
{

}

public sealed class TutorialFindEggResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public TutorialFindEggResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class TutorialPlaceEggRequestPayload
{
    [JsonPropertyName("egg_id")]
    public string EggId { get; set; } = default!;
    [JsonPropertyName("nest_id")]
    public string NestId { get; set; } = default!;
}

public sealed class TutorialPlaceEggRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public TutorialPlaceEggRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
}

public sealed class TutorialPlaceEggResponseCommittedResult
{
    [JsonPropertyName("step_id")]
    public string StepId { get; set; } = default!;
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
    [JsonPropertyName("end_at")]
    public string EndAt { get; set; } = default!;
}

public sealed class TutorialPlaceEggResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public TutorialPlaceEggResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class TutorialPlaceEggResponseRejectedErrorParams
{

}

public sealed class TutorialPlaceEggResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public TutorialPlaceEggResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class TutorialHatchCompleteRequestPayload
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
}

public sealed class TutorialHatchCompleteRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public TutorialHatchCompleteRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
}

public sealed class TutorialHatchCompleteResponseCommittedResult
{
    [JsonPropertyName("step_id")]
    public string StepId { get; set; } = default!;
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("species_id")]
    public string SpeciesId { get; set; } = default!;
}

public sealed class TutorialHatchCompleteResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public TutorialHatchCompleteResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class TutorialHatchCompleteResponseRejectedErrorParams
{

}

public sealed class TutorialHatchCompleteResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public TutorialHatchCompleteResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class TutorialDragonSeenRequestPayload
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
}

public sealed class TutorialDragonSeenRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public TutorialDragonSeenRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
}

public sealed class TutorialDragonSeenResponseCommittedResult
{
    [JsonPropertyName("step_id")]
    public string StepId { get; set; } = default!;
}

public sealed class TutorialDragonSeenResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public TutorialDragonSeenResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class TutorialDragonSeenResponseRejectedErrorParams
{

}

public sealed class TutorialDragonSeenResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public TutorialDragonSeenResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class TutorialBuildFarmRequestPayload
{

}

public sealed class TutorialBuildFarmRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public TutorialBuildFarmRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
}

public sealed class TutorialBuildFarmResponseCommittedResult
{
    [JsonPropertyName("step_id")]
    public string StepId { get; set; } = default!;
    [JsonPropertyName("building_id")]
    public string BuildingId { get; set; } = default!;
    [JsonPropertyName("def_id")]
    public string DefId { get; set; } = default!;
    [JsonPropertyName("initial_buffer_food")]
    public long InitialBufferFood { get; set; }
}

public sealed class TutorialBuildFarmResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public TutorialBuildFarmResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class TutorialBuildFarmResponseRejectedErrorParams
{

}

public sealed class TutorialBuildFarmResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public TutorialBuildFarmResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class TutorialFeedRequestPayload
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
}

public sealed class TutorialFeedRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public TutorialFeedRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
}

public sealed class TutorialFeedResponseCommittedResult
{
    [JsonPropertyName("step_id")]
    public string StepId { get; set; } = default!;
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("consumed_food")]
    public long ConsumedFood { get; set; }
    [JsonPropertyName("level")]
    public long Level { get; set; }
    [JsonPropertyName("age")]
    public string Age { get; set; } = default!;
}

public sealed class TutorialFeedResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public TutorialFeedResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class TutorialFeedResponseRejectedErrorParams
{

}

public sealed class TutorialFeedResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public TutorialFeedResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class TutorialCompleteRequestPayload
{

}

public sealed class TutorialCompleteRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public TutorialCompleteRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
}

public sealed class TutorialCompleteResponseCommittedResult
{
    [JsonPropertyName("step_id")]
    public string StepId { get; set; } = default!;
    [JsonPropertyName("tutorial_done")]
    public bool TutorialDone { get; set; }
}

public sealed class TutorialCompleteResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public TutorialCompleteResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class TutorialCompleteResponseRejectedErrorParams
{

}

public sealed class TutorialCompleteResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public TutorialCompleteResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class DragonFeedRequestPayload
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("food_qty")]
    public long FoodQty { get; set; }
}

public sealed class DragonFeedRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public DragonFeedRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long? ExpectedRevision { get; set; }
}

public sealed class DragonFeedResponseCommittedResult
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("consumed_food")]
    public long ConsumedFood { get; set; }
    [JsonPropertyName("satiety_before_milli")]
    public long SatietyBeforeMilli { get; set; }
    [JsonPropertyName("satiety_after_milli")]
    public long SatietyAfterMilli { get; set; }
    [JsonPropertyName("xp_granted")]
    public long XpGranted { get; set; }
}

public sealed class DragonFeedResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public DragonFeedResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class DragonFeedResponseRejectedErrorParams
{

}

public sealed class DragonFeedResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public DragonFeedResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class DragonFeedAllRequestPayload
{
    [JsonPropertyName("target_hunger")]
    public long TargetHunger { get; set; }
    [JsonPropertyName("maximum_food")]
    public long MaximumFood { get; set; }
}

public sealed class DragonFeedAllRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public DragonFeedAllRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
}

public sealed class DragonFeedAllResponseCommittedResultEntriesItem
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("consumed_food")]
    public long ConsumedFood { get; set; }
    [JsonPropertyName("satiety_before_milli")]
    public long SatietyBeforeMilli { get; set; }
    [JsonPropertyName("satiety_after_milli")]
    public long SatietyAfterMilli { get; set; }
    [JsonPropertyName("xp_granted")]
    public long XpGranted { get; set; }
}

public sealed class DragonFeedAllResponseCommittedResult
{
    [JsonPropertyName("consumed_food")]
    public long ConsumedFood { get; set; }
    [JsonPropertyName("entries")]
    public List<DragonFeedAllResponseCommittedResultEntriesItem> Entries { get; set; } = default!;
    [JsonPropertyName("skipped_dragon_ids")]
    public List<string> SkippedDragonIds { get; set; } = default!;
}

public sealed class DragonFeedAllResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public DragonFeedAllResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class DragonFeedAllResponseRejectedErrorParams
{

}

public sealed class DragonFeedAllResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public DragonFeedAllResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class BuildingCollectRequestPayload
{
    [JsonPropertyName("building_id")]
    public string BuildingId { get; set; } = default!;
}

public sealed class BuildingCollectRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public BuildingCollectRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long? ExpectedRevision { get; set; }
}

public sealed class BuildingCollectResponseCommittedResultEntriesItem
{
    [JsonPropertyName("building_id")]
    public string BuildingId { get; set; } = default!;
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("collected")]
    public long Collected { get; set; }
}

public sealed class BuildingCollectResponseCommittedResultWalletDeltaItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
}

public sealed class BuildingCollectResponseCommittedResult
{
    [JsonPropertyName("entries")]
    public List<BuildingCollectResponseCommittedResultEntriesItem> Entries { get; set; } = default!;
    [JsonPropertyName("wallet_delta")]
    public List<BuildingCollectResponseCommittedResultWalletDeltaItem> WalletDelta { get; set; } = default!;
}

public sealed class BuildingCollectResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public BuildingCollectResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class BuildingCollectResponseRejectedErrorParams
{

}

public sealed class BuildingCollectResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public BuildingCollectResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class BuildingCollectAllRequestPayload
{

}

public sealed class BuildingCollectAllRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public BuildingCollectAllRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
}

public sealed class BuildingCollectAllResponseCommittedResultEntriesItem
{
    [JsonPropertyName("building_id")]
    public string BuildingId { get; set; } = default!;
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("collected")]
    public long Collected { get; set; }
}

public sealed class BuildingCollectAllResponseCommittedResultWalletDeltaItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
}

public sealed class BuildingCollectAllResponseCommittedResult
{
    [JsonPropertyName("entries")]
    public List<BuildingCollectAllResponseCommittedResultEntriesItem> Entries { get; set; } = default!;
    [JsonPropertyName("wallet_delta")]
    public List<BuildingCollectAllResponseCommittedResultWalletDeltaItem> WalletDelta { get; set; } = default!;
}

public sealed class BuildingCollectAllResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public BuildingCollectAllResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class BuildingCollectAllResponseRejectedErrorParams
{

}

public sealed class BuildingCollectAllResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public BuildingCollectAllResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class BuildingCreateRequestPayload
{
    [JsonPropertyName("def_id")]
    public string DefId { get; set; } = default!;
    [JsonPropertyName("x")]
    public long X { get; set; }
    [JsonPropertyName("y")]
    public long Y { get; set; }
    [JsonPropertyName("rotation")]
    public long Rotation { get; set; }
}

public sealed class BuildingCreateRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public BuildingCreateRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long? ExpectedRevision { get; set; }
}

public sealed class BuildingCreateResponseCommittedResultJob
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
    [JsonPropertyName("ready_at")]
    public string ReadyAt { get; set; } = default!;
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
}

public sealed class BuildingCreateResponseCommittedResult
{
    [JsonPropertyName("building_id")]
    public string BuildingId { get; set; } = default!;
    [JsonPropertyName("job")]
    public BuildingCreateResponseCommittedResultJob Job { get; set; } = default!;
}

public sealed class BuildingCreateResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public BuildingCreateResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class BuildingCreateResponseRejectedErrorParams
{

}

public sealed class BuildingCreateResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public BuildingCreateResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class BuildingUpgradeRequestPayload
{
    [JsonPropertyName("building_id")]
    public string BuildingId { get; set; } = default!;
    [JsonPropertyName("target_level")]
    public long TargetLevel { get; set; }
    [JsonPropertyName("target_step")]
    public long TargetStep { get; set; }
}

public sealed class BuildingUpgradeRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public BuildingUpgradeRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long? ExpectedRevision { get; set; }
}

public sealed class BuildingUpgradeResponseCommittedResultJob
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
    [JsonPropertyName("ready_at")]
    public string ReadyAt { get; set; } = default!;
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
}

public sealed class BuildingUpgradeResponseCommittedResult
{
    [JsonPropertyName("building_id")]
    public string BuildingId { get; set; } = default!;
    [JsonPropertyName("target_level")]
    public long TargetLevel { get; set; }
    [JsonPropertyName("target_step")]
    public long TargetStep { get; set; }
    [JsonPropertyName("job")]
    public BuildingUpgradeResponseCommittedResultJob Job { get; set; } = default!;
}

public sealed class BuildingUpgradeResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public BuildingUpgradeResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class BuildingUpgradeResponseRejectedErrorParams
{

}

public sealed class BuildingUpgradeResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public BuildingUpgradeResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class EggHatchPreviewRequestPayload
{
    [JsonPropertyName("egg_id")]
    public string EggId { get; set; } = default!;
}

public sealed class EggHatchPreviewRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public EggHatchPreviewRequestPayload Payload { get; set; } = default!;
}

public sealed class EggHatchPreviewResponseOkResultCostResourcesItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
}

public sealed class EggHatchPreviewResponseOkResultCostItemsItem
{
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = default!;
    [JsonPropertyName("quantity")]
    public long Quantity { get; set; }
}

public sealed class EggHatchPreviewResponseOkResultCost
{
    [JsonPropertyName("resources")]
    public List<EggHatchPreviewResponseOkResultCostResourcesItem> Resources { get; set; } = default!;
    [JsonPropertyName("items")]
    public List<EggHatchPreviewResponseOkResultCostItemsItem> Items { get; set; } = default!;
}

public sealed class EggHatchPreviewResponseOkResultCounts
{
    [JsonPropertyName("active")]
    public long Active { get; set; }
    [JsonPropertyName("owned")]
    public long Owned { get; set; }
    [JsonPropertyName("pending_hatch")]
    public long PendingHatch { get; set; }
    [JsonPropertyName("active_cap")]
    public long ActiveCap { get; set; }
    [JsonPropertyName("owned_cap")]
    public long OwnedCap { get; set; }
}

public sealed class EggHatchPreviewResponseOkResult
{
    [JsonPropertyName("preview_id")]
    public string PreviewId { get; set; } = default!;
    [JsonPropertyName("expires_at")]
    public string ExpiresAt { get; set; } = default!;
    [JsonPropertyName("eligible")]
    public bool Eligible { get; set; }
    [JsonPropertyName("cost")]
    public EggHatchPreviewResponseOkResultCost Cost { get; set; } = default!;
    [JsonPropertyName("requirements")]
    public List<string> Requirements { get; set; } = default!;
    [JsonPropertyName("duration_seconds")]
    public long DurationSeconds { get; set; }
    [JsonPropertyName("counts")]
    public EggHatchPreviewResponseOkResultCounts Counts { get; set; } = default!;
    [JsonPropertyName("slot_ids")]
    public List<string> SlotIds { get; set; } = default!;
}

public sealed class EggHatchPreviewResponseOk
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("result")]
    public EggHatchPreviewResponseOkResult Result { get; set; } = default!;
}

public sealed class EggHatchPreviewResponseRejectedErrorParams
{

}

public sealed class EggHatchPreviewResponseRejected
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public EggHatchPreviewResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class EggHatchStartRequestPayload
{
    [JsonPropertyName("egg_id")]
    public string EggId { get; set; } = default!;
    [JsonPropertyName("slot_id")]
    public string SlotId { get; set; } = default!;
    [JsonPropertyName("preview_id")]
    public string PreviewId { get; set; } = default!;
}

public sealed class EggHatchStartRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public EggHatchStartRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long? ExpectedRevision { get; set; }
}

public sealed class EggHatchStartResponseCommittedResultJob
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
    [JsonPropertyName("ready_at")]
    public string ReadyAt { get; set; } = default!;
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
}

public sealed class EggHatchStartResponseCommittedResult
{
    [JsonPropertyName("job")]
    public EggHatchStartResponseCommittedResultJob Job { get; set; } = default!;
    [JsonPropertyName("reserved_owned_slot")]
    public bool ReservedOwnedSlot { get; set; }
}

public sealed class EggHatchStartResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public EggHatchStartResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class EggHatchStartResponseRejectedErrorParams
{

}

public sealed class EggHatchStartResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public EggHatchStartResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class EggHatchClaimRequestPayload
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
}

public sealed class EggHatchClaimRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public EggHatchClaimRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long? ExpectedRevision { get; set; }
}

public sealed class EggHatchClaimResponseCommittedResultCounts
{
    [JsonPropertyName("active")]
    public long Active { get; set; }
    [JsonPropertyName("owned")]
    public long Owned { get; set; }
    [JsonPropertyName("pending_hatch")]
    public long PendingHatch { get; set; }
    [JsonPropertyName("active_cap")]
    public long ActiveCap { get; set; }
    [JsonPropertyName("owned_cap")]
    public long OwnedCap { get; set; }
}

public sealed class EggHatchClaimResponseCommittedResult
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("species_id")]
    public string SpeciesId { get; set; } = default!;
    [JsonPropertyName("destination")]
    public string Destination { get; set; } = default!;
    [JsonPropertyName("counts")]
    public EggHatchClaimResponseCommittedResultCounts Counts { get; set; } = default!;
}

public sealed class EggHatchClaimResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public EggHatchClaimResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class EggHatchClaimResponseRejectedErrorParams
{

}

public sealed class EggHatchClaimResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public EggHatchClaimResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class QuestClaimRequestPayload
{
    [JsonPropertyName("quest_id")]
    public string QuestId { get; set; } = default!;
    [JsonPropertyName("period_id")]
    public string PeriodId { get; set; } = default!;
}

public sealed class QuestClaimRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public QuestClaimRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long? ExpectedRevision { get; set; }
}

public sealed class QuestClaimResponseCommittedResultGrantsResourcesItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
}

public sealed class QuestClaimResponseCommittedResultGrantsItemsItem
{
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = default!;
    [JsonPropertyName("quantity")]
    public long Quantity { get; set; }
}

public sealed class QuestClaimResponseCommittedResultGrants
{
    [JsonPropertyName("resources")]
    public List<QuestClaimResponseCommittedResultGrantsResourcesItem> Resources { get; set; } = default!;
    [JsonPropertyName("items")]
    public List<QuestClaimResponseCommittedResultGrantsItemsItem> Items { get; set; } = default!;
    [JsonPropertyName("gear_instance_ids")]
    public List<string> GearInstanceIds { get; set; } = default!;
    [JsonPropertyName("entitlement_ids")]
    public List<string> EntitlementIds { get; set; } = default!;
}

public sealed class QuestClaimResponseCommittedResult
{
    [JsonPropertyName("claim_key")]
    public string ClaimKey { get; set; } = default!;
    [JsonPropertyName("grants")]
    public QuestClaimResponseCommittedResultGrants Grants { get; set; } = default!;
}

public sealed class QuestClaimResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public QuestClaimResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class QuestClaimResponseRejectedErrorParams
{

}

public sealed class QuestClaimResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public QuestClaimResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class BattleResolveRequestPayloadLineupItem
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("position")]
    public long Position { get; set; }
}

public sealed class BattleResolveRequestPayloadTacticsItem
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("target_priority")]
    public string TargetPriority { get; set; } = default!;
    [JsonPropertyName("skill_order")]
    public List<string> SkillOrder { get; set; } = default!;
}

public sealed class BattleResolveRequestPayload
{
    [JsonPropertyName("stage_id")]
    public string StageId { get; set; } = default!;
    [JsonPropertyName("lineup")]
    public List<BattleResolveRequestPayloadLineupItem> Lineup { get; set; } = default!;
    [JsonPropertyName("tactics")]
    public List<BattleResolveRequestPayloadTacticsItem> Tactics { get; set; } = default!;
}

public sealed class BattleResolveRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public BattleResolveRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long? ExpectedRevision { get; set; }
}

public sealed class BattleResolveResponseCommittedResultSummary
{
    [JsonPropertyName("ticks")]
    public long Ticks { get; set; }
    [JsonPropertyName("reason")]
    public string Reason { get; set; } = default!;
}

public sealed class BattleResolveResponseCommittedResultReplay
{
    [JsonPropertyName("codec_version")]
    public string CodecVersion { get; set; } = default!;
    [JsonPropertyName("bytes")]
    public long Bytes { get; set; }
    [JsonPropertyName("ref")]
    public string Ref { get; set; } = default!;
}

public sealed class BattleResolveResponseCommittedResultGrantsResourcesItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
}

public sealed class BattleResolveResponseCommittedResultGrantsItemsItem
{
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = default!;
    [JsonPropertyName("quantity")]
    public long Quantity { get; set; }
}

public sealed class BattleResolveResponseCommittedResultGrants
{
    [JsonPropertyName("resources")]
    public List<BattleResolveResponseCommittedResultGrantsResourcesItem> Resources { get; set; } = default!;
    [JsonPropertyName("items")]
    public List<BattleResolveResponseCommittedResultGrantsItemsItem> Items { get; set; } = default!;
    [JsonPropertyName("gear_instance_ids")]
    public List<string> GearInstanceIds { get; set; } = default!;
    [JsonPropertyName("entitlement_ids")]
    public List<string> EntitlementIds { get; set; } = default!;
}

public sealed class BattleResolveResponseCommittedResultContributionsAvailableRowsItem
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("position")]
    public long Position { get; set; }
    [JsonPropertyName("damage_dealt")]
    public long DamageDealt { get; set; }
    [JsonPropertyName("damage_taken")]
    public long DamageTaken { get; set; }
    [JsonPropertyName("healing_done")]
    public long HealingDone { get; set; }
    [JsonPropertyName("shield_absorbed")]
    public long ShieldAbsorbed { get; set; }
    [JsonPropertyName("reactions_triggered")]
    public long? ReactionsTriggered { get; set; }
}

public sealed class BattleResolveResponseCommittedResultContributionsAvailable
{
    [JsonPropertyName("state")]
    public string State { get; set; } = default!;
    [JsonPropertyName("rows")]
    public List<BattleResolveResponseCommittedResultContributionsAvailableRowsItem> Rows { get; set; } = default!;
}

public sealed class BattleResolveResponseCommittedResultContributionsUnavailable
{
    [JsonPropertyName("state")]
    public string State { get; set; } = default!;
    [JsonPropertyName("reason")]
    public string Reason { get; set; } = default!;
}

public sealed class BattleResolveResponseCommittedResult
{
    [JsonPropertyName("battle_id")]
    public string BattleId { get; set; } = default!;
    [JsonPropertyName("outcome")]
    public string Outcome { get; set; } = default!;
    [JsonPropertyName("summary")]
    public BattleResolveResponseCommittedResultSummary Summary { get; set; } = default!;
    [JsonPropertyName("replay")]
    public BattleResolveResponseCommittedResultReplay? Replay { get; set; }
    [JsonPropertyName("grants")]
    public BattleResolveResponseCommittedResultGrants Grants { get; set; } = default!;
    [JsonPropertyName("contributions")]
    public JsonElement Contributions { get; set; }
}

public sealed class BattleResolveResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public BattleResolveResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class BattleResolveResponseRejectedErrorParams
{

}

public sealed class BattleResolveResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public BattleResolveResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class BattleResolveResponsePending
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("battle_id")]
    public string BattleId { get; set; } = default!;
    [JsonPropertyName("retry_after_ms")]
    public long RetryAfterMs { get; set; }
}

public sealed class BuildingCancelJobRequestPayload
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
    [JsonPropertyName("preview_id")]
    public string PreviewId { get; set; } = default!;
}

public sealed class BuildingCancelJobRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public BuildingCancelJobRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long? ExpectedRevision { get; set; }
}

public sealed class BuildingCancelJobResponseCommittedResultRefundResourcesItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
}

public sealed class BuildingCancelJobResponseCommittedResultRefundItemsItem
{
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = default!;
    [JsonPropertyName("quantity")]
    public long Quantity { get; set; }
}

public sealed class BuildingCancelJobResponseCommittedResultRefund
{
    [JsonPropertyName("resources")]
    public List<BuildingCancelJobResponseCommittedResultRefundResourcesItem> Resources { get; set; } = default!;
    [JsonPropertyName("items")]
    public List<BuildingCancelJobResponseCommittedResultRefundItemsItem> Items { get; set; } = default!;
}

public sealed class BuildingCancelJobResponseCommittedResult
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
    [JsonPropertyName("state")]
    public string State { get; set; } = default!;
    [JsonPropertyName("refund")]
    public BuildingCancelJobResponseCommittedResultRefund Refund { get; set; } = default!;
    [JsonPropertyName("released_reservation_ids")]
    public List<string> ReleasedReservationIds { get; set; } = default!;
}

public sealed class BuildingCancelJobResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public BuildingCancelJobResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class BuildingCancelJobResponseRejectedErrorParams
{

}

public sealed class BuildingCancelJobResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public BuildingCancelJobResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class ItemUseRequestPayload
{
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = default!;
    [JsonPropertyName("quantity")]
    public long Quantity { get; set; }
    [JsonPropertyName("target_id")]
    public string TargetId { get; set; } = default!;
    [JsonPropertyName("preview_id")]
    public string PreviewId { get; set; } = default!;
}

public sealed class ItemUseRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public ItemUseRequestPayload Payload { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("expected_revision")]
    public long? ExpectedRevision { get; set; }
}

public sealed class ItemUseResponseCommittedResult
{
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = default!;
    [JsonPropertyName("target_id")]
    public string TargetId { get; set; } = default!;
    [JsonPropertyName("consumed")]
    public long Consumed { get; set; }
    [JsonPropertyName("effect")]
    public string Effect { get; set; } = default!;
    [JsonPropertyName("seconds_reduced")]
    public long? SecondsReduced { get; set; }
}

public sealed class ItemUseResponseCommitted
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("result")]
    public ItemUseResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class ItemUseResponseRejectedErrorParams
{

}

public sealed class ItemUseResponseRejected
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public ItemUseResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class BuildingCancelPreviewRequestPayload
{
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
}

public sealed class BuildingCancelPreviewRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public BuildingCancelPreviewRequestPayload Payload { get; set; } = default!;
}

public sealed class BuildingCancelPreviewResponseOkResultCostResourcesItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
}

public sealed class BuildingCancelPreviewResponseOkResultCostItemsItem
{
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = default!;
    [JsonPropertyName("quantity")]
    public long Quantity { get; set; }
}

public sealed class BuildingCancelPreviewResponseOkResultCost
{
    [JsonPropertyName("resources")]
    public List<BuildingCancelPreviewResponseOkResultCostResourcesItem> Resources { get; set; } = default!;
    [JsonPropertyName("items")]
    public List<BuildingCancelPreviewResponseOkResultCostItemsItem> Items { get; set; } = default!;
}

public sealed class BuildingCancelPreviewResponseOkResultRefundResourcesItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
}

public sealed class BuildingCancelPreviewResponseOkResultRefundItemsItem
{
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = default!;
    [JsonPropertyName("quantity")]
    public long Quantity { get; set; }
}

public sealed class BuildingCancelPreviewResponseOkResultRefund
{
    [JsonPropertyName("resources")]
    public List<BuildingCancelPreviewResponseOkResultRefundResourcesItem> Resources { get; set; } = default!;
    [JsonPropertyName("items")]
    public List<BuildingCancelPreviewResponseOkResultRefundItemsItem> Items { get; set; } = default!;
}

public sealed class BuildingCancelPreviewResponseOkResult
{
    [JsonPropertyName("preview_id")]
    public string PreviewId { get; set; } = default!;
    [JsonPropertyName("expires_at")]
    public string ExpiresAt { get; set; } = default!;
    [JsonPropertyName("eligible")]
    public bool Eligible { get; set; }
    [JsonPropertyName("cost")]
    public BuildingCancelPreviewResponseOkResultCost Cost { get; set; } = default!;
    [JsonPropertyName("requirements")]
    public List<string> Requirements { get; set; } = default!;
    [JsonPropertyName("job_id")]
    public string JobId { get; set; } = default!;
    [JsonPropertyName("job_state")]
    public string JobState { get; set; } = default!;
    [JsonPropertyName("refund")]
    public BuildingCancelPreviewResponseOkResultRefund Refund { get; set; } = default!;
}

public sealed class BuildingCancelPreviewResponseOk
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("result")]
    public BuildingCancelPreviewResponseOkResult Result { get; set; } = default!;
}

public sealed class BuildingCancelPreviewResponseRejectedErrorParams
{

}

public sealed class BuildingCancelPreviewResponseRejected
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public BuildingCancelPreviewResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class ItemUsePreviewRequestPayload
{
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = default!;
    [JsonPropertyName("quantity")]
    public long Quantity { get; set; }
    [JsonPropertyName("target_id")]
    public string TargetId { get; set; } = default!;
}

public sealed class ItemUsePreviewRequest
{
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("payload")]
    public ItemUsePreviewRequestPayload Payload { get; set; } = default!;
}

public sealed class ItemUsePreviewResponseOkResultCostResourcesItem
{
    [JsonPropertyName("resource_id")]
    public string ResourceId { get; set; } = default!;
    [JsonPropertyName("amount")]
    public long Amount { get; set; }
}

public sealed class ItemUsePreviewResponseOkResultCostItemsItem
{
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = default!;
    [JsonPropertyName("quantity")]
    public long Quantity { get; set; }
}

public sealed class ItemUsePreviewResponseOkResultCost
{
    [JsonPropertyName("resources")]
    public List<ItemUsePreviewResponseOkResultCostResourcesItem> Resources { get; set; } = default!;
    [JsonPropertyName("items")]
    public List<ItemUsePreviewResponseOkResultCostItemsItem> Items { get; set; } = default!;
}

public sealed class ItemUsePreviewResponseOkResult
{
    [JsonPropertyName("preview_id")]
    public string PreviewId { get; set; } = default!;
    [JsonPropertyName("expires_at")]
    public string ExpiresAt { get; set; } = default!;
    [JsonPropertyName("eligible")]
    public bool Eligible { get; set; }
    [JsonPropertyName("cost")]
    public ItemUsePreviewResponseOkResultCost Cost { get; set; } = default!;
    [JsonPropertyName("requirements")]
    public List<string> Requirements { get; set; } = default!;
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = default!;
    [JsonPropertyName("target_id")]
    public string TargetId { get; set; } = default!;
    [JsonPropertyName("quantity")]
    public long Quantity { get; set; }
    [JsonPropertyName("effect")]
    public string Effect { get; set; } = default!;
    [JsonPropertyName("seconds_reduced")]
    public long? SecondsReduced { get; set; }
}

public sealed class ItemUsePreviewResponseOk
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("result")]
    public ItemUsePreviewResponseOkResult Result { get; set; } = default!;
}

public sealed class ItemUsePreviewResponseRejectedErrorParams
{

}

public sealed class ItemUsePreviewResponseRejected
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public ItemUsePreviewResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class SkillTemplateSaveRequestPayload
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("template")]
    public string Template { get; set; } = default!;
    [JsonPropertyName("skill_ids")]
    public List<string> SkillIds { get; set; } = default!;
}

public sealed class SkillTemplateSaveRequest
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
    [JsonPropertyName("payload")]
    public SkillTemplateSaveRequestPayload Payload { get; set; } = default!;
}

public sealed class SkillTemplateSaveResponseCommittedResult
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("template")]
    public string Template { get; set; } = default!;
    [JsonPropertyName("skill_ids")]
    public List<string> SkillIds { get; set; } = default!;
}

public sealed class SkillTemplateSaveResponseCommitted
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("result")]
    public SkillTemplateSaveResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class SkillTemplateSaveResponseRejectedErrorParams
{

}

public sealed class SkillTemplateSaveResponseRejected
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public SkillTemplateSaveResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}

public sealed class SkillTemplateApplyRequestPayload
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("template")]
    public string Template { get; set; } = default!;
}

public sealed class SkillTemplateApplyRequest
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("session_epoch")]
    public long SessionEpoch { get; set; }
    [JsonPropertyName("config_version")]
    public long ConfigVersion { get; set; }
    [JsonPropertyName("expected_revision")]
    public long ExpectedRevision { get; set; }
    [JsonPropertyName("payload")]
    public SkillTemplateApplyRequestPayload Payload { get; set; } = default!;
}

public sealed class SkillTemplateApplyResponseCommittedResult
{
    [JsonPropertyName("dragon_id")]
    public string DragonId { get; set; } = default!;
    [JsonPropertyName("template")]
    public string Template { get; set; } = default!;
    [JsonPropertyName("skill_ids")]
    public List<string> SkillIds { get; set; } = default!;
}

public sealed class SkillTemplateApplyResponseCommitted
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("result")]
    public SkillTemplateApplyResponseCommittedResult Result { get; set; } = default!;
    [JsonPropertyName("ledger_ids")]
    public List<string> LedgerIds { get; set; } = default!;
}

public sealed class SkillTemplateApplyResponseRejectedErrorParams
{

}

public sealed class SkillTemplateApplyResponseRejected
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;
    [JsonPropertyName("request_id")]
    public string RequestId { get; set; } = default!;
    [JsonPropertyName("server_time")]
    public string ServerTime { get; set; } = default!;
    [JsonPropertyName("revision")]
    public long Revision { get; set; }
    [JsonPropertyName("error_code")]
    public string ErrorCode { get; set; } = default!;
    [JsonPropertyName("error_params")]
    public SkillTemplateApplyResponseRejectedErrorParams ErrorParams { get; set; } = default!;
}
}
