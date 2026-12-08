// GENERATED from vertical-slice-wire-v1 + pinned V4. DO NOT EDIT.
// Local integration DTO shape only; validate raw JSON, enums, ranges and semantics before use.
export interface SessionBootstrapRequest {
  "protocol_version": 1;
  "app_version": string;
}

export interface SessionBootstrapResponseReadySnapshotWalletItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
  "reserved": number;
}

export interface SessionBootstrapResponseReadySnapshotBuildingsItem {
  "building_id": string;
  "def_id": string;
  "level": number;
  "x": number;
  "y": number;
  "rotation": 0 | 90 | 180 | 270;
  "buffer_amount": number;
  "buffer_resource": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond" | null;
}

export interface SessionBootstrapResponseReadySnapshotActiveDragonsItem {
  "dragon_id": string;
  "species_id": string;
  "level": number;
  "age": "baby" | "juvenile" | "adult";
  "satiety_milli": number;
  "energy_milli": number;
  "health_milli": number;
  "activity": "idle" | "assigned" | "breeding" | "evolving" | "battle_reserved" | "away_mission";
  "equipped_skill_ids": Array<string>;
}

export interface SessionBootstrapResponseReadySnapshotEggsItem {
  "egg_id": string;
  "species_id": string;
}

export interface SessionBootstrapResponseReadySnapshotJobsItem {
  "job_id": string;
  "kind": "build" | "hatch" | "breed" | "evolution";
  "state": "queued" | "started" | "ready";
  "target_id": string;
  "end_at": string | null;
}

export interface SessionBootstrapResponseReadySnapshotQuestsItem {
  "quest_id": string;
  "period_id": string;
  "progress": number;
  "claimable": boolean;
  "claimed": boolean;
}

export interface SessionBootstrapResponseReadySnapshotTutorialStateLeader {
  "template": "m" | "f";
  "name": string;
}

export interface SessionBootstrapResponseReadySnapshotTutorialState {
  "leader": SessionBootstrapResponseReadySnapshotTutorialStateLeader | null;
  "intro_started_at": string | null;
  "starter_egg_id": string | null;
  "starter_hatch_job_id": string | null;
  "starter_dragon_id": string | null;
  "starter_farm_id": string | null;
}

export interface SessionBootstrapResponseReadySnapshot {
  "revision": number;
  "as_of": string;
  "tutorial_completed": Array<"TUT_001" | "TUT_002" | "TUT_003" | "TUT_004" | "TUT_005" | "TUT_006" | "TUT_007" | "TUT_008" | "TUT_009" | "TUT_010" | "TUT_011">;
  "hq_level": number;
  "wallet": Array<SessionBootstrapResponseReadySnapshotWalletItem>;
  "buildings": Array<SessionBootstrapResponseReadySnapshotBuildingsItem>;
  "active_dragons": Array<SessionBootstrapResponseReadySnapshotActiveDragonsItem>;
  "owned_count": number;
  "preserved_count": number;
  "eggs": Array<SessionBootstrapResponseReadySnapshotEggsItem>;
  "jobs": Array<SessionBootstrapResponseReadySnapshotJobsItem>;
  "quests": Array<SessionBootstrapResponseReadySnapshotQuestsItem>;
  "tutorial_state": SessionBootstrapResponseReadySnapshotTutorialState;
}

export interface SessionBootstrapResponseReady {
  "status": "ready";
  "server_time": string;
  "session_epoch": number;
  "config_version": number;
  "revision": number;
  "snapshot": SessionBootstrapResponseReadySnapshot;
}

export interface SessionBootstrapResponseSyncingSnapshotWalletItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
  "reserved": number;
}

export interface SessionBootstrapResponseSyncingSnapshotBuildingsItem {
  "building_id": string;
  "def_id": string;
  "level": number;
  "x": number;
  "y": number;
  "rotation": 0 | 90 | 180 | 270;
  "buffer_amount": number;
  "buffer_resource": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond" | null;
}

export interface SessionBootstrapResponseSyncingSnapshotActiveDragonsItem {
  "dragon_id": string;
  "species_id": string;
  "level": number;
  "age": "baby" | "juvenile" | "adult";
  "satiety_milli": number;
  "energy_milli": number;
  "health_milli": number;
  "activity": "idle" | "assigned" | "breeding" | "evolving" | "battle_reserved" | "away_mission";
  "equipped_skill_ids": Array<string>;
}

export interface SessionBootstrapResponseSyncingSnapshotEggsItem {
  "egg_id": string;
  "species_id": string;
}

export interface SessionBootstrapResponseSyncingSnapshotJobsItem {
  "job_id": string;
  "kind": "build" | "hatch" | "breed" | "evolution";
  "state": "queued" | "started" | "ready";
  "target_id": string;
  "end_at": string | null;
}

export interface SessionBootstrapResponseSyncingSnapshotQuestsItem {
  "quest_id": string;
  "period_id": string;
  "progress": number;
  "claimable": boolean;
  "claimed": boolean;
}

export interface SessionBootstrapResponseSyncingSnapshotTutorialStateLeader {
  "template": "m" | "f";
  "name": string;
}

export interface SessionBootstrapResponseSyncingSnapshotTutorialState {
  "leader": SessionBootstrapResponseSyncingSnapshotTutorialStateLeader | null;
  "intro_started_at": string | null;
  "starter_egg_id": string | null;
  "starter_hatch_job_id": string | null;
  "starter_dragon_id": string | null;
  "starter_farm_id": string | null;
}

export interface SessionBootstrapResponseSyncingSnapshot {
  "revision": number;
  "as_of": string;
  "tutorial_completed": Array<"TUT_001" | "TUT_002" | "TUT_003" | "TUT_004" | "TUT_005" | "TUT_006" | "TUT_007" | "TUT_008" | "TUT_009" | "TUT_010" | "TUT_011">;
  "hq_level": number;
  "wallet": Array<SessionBootstrapResponseSyncingSnapshotWalletItem>;
  "buildings": Array<SessionBootstrapResponseSyncingSnapshotBuildingsItem>;
  "active_dragons": Array<SessionBootstrapResponseSyncingSnapshotActiveDragonsItem>;
  "owned_count": number;
  "preserved_count": number;
  "eggs": Array<SessionBootstrapResponseSyncingSnapshotEggsItem>;
  "jobs": Array<SessionBootstrapResponseSyncingSnapshotJobsItem>;
  "quests": Array<SessionBootstrapResponseSyncingSnapshotQuestsItem>;
  "tutorial_state": SessionBootstrapResponseSyncingSnapshotTutorialState;
}

export interface SessionBootstrapResponseSyncing {
  "status": "syncing";
  "server_time": string;
  "session_epoch": number;
  "config_version": number;
  "revision": number;
  "snapshot": SessionBootstrapResponseSyncingSnapshot;
  "retry_after_ms": number;
}

export interface SessionBootstrapResponseTakeoverRequired {
  "status": "takeover_required";
  "server_time": string;
  "expected_previous_epoch": number;
}

export interface SessionBootstrapResponseRejectedErrorParams {

}

export interface SessionBootstrapResponseRejected {
  "status": "rejected";
  "server_time": string;
  "error_code": "SESSION_REPLACED" | "VERSION_MISMATCH" | "REGION_LOCKED" | "FEATURE_LOCKED" | "REQUEST_CONFLICT" | "BUSY";
  "error_params": SessionBootstrapResponseRejectedErrorParams;
}

export type SessionBootstrapResponse = SessionBootstrapResponseReady | SessionBootstrapResponseSyncing | SessionBootstrapResponseTakeoverRequired | SessionBootstrapResponseRejected;

export interface SessionTakeoverRequest {
  "protocol_version": 1;
  "request_id": string;
  "expected_previous_epoch": number;
  "confirm": true;
}

export interface SessionTakeoverResponseCommitted {
  "status": "committed";
  "request_id": string;
  "server_time": string;
  "session_epoch": number;
  "config_version": number;
  "revision": number;
}

export interface SessionTakeoverResponseRejectedErrorParams {

}

export interface SessionTakeoverResponseRejected {
  "status": "rejected";
  "request_id": string;
  "server_time": string;
  "error_code": "SESSION_REPLACED" | "VERSION_MISMATCH" | "REGION_LOCKED" | "FEATURE_LOCKED" | "REQUEST_CONFLICT" | "BUSY";
  "error_params": SessionTakeoverResponseRejectedErrorParams;
}

export type SessionTakeoverResponse = SessionTakeoverResponseCommitted | SessionTakeoverResponseRejected;

export interface SessionDeltaRequest {
  "session_epoch": number;
  "config_version": number;
  "since_revision": number;
}

export interface SessionDeltaResponseDeltaChangesItemWalletItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
  "reserved": number;
}

export interface SessionDeltaResponseDeltaChangesItemBuildingsUpsertItem {
  "building_id": string;
  "def_id": string;
  "level": number;
  "x": number;
  "y": number;
  "rotation": 0 | 90 | 180 | 270;
  "buffer_amount": number;
  "buffer_resource": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond" | null;
}

export interface SessionDeltaResponseDeltaChangesItemDragonsUpsertItem {
  "dragon_id": string;
  "species_id": string;
  "level": number;
  "age": "baby" | "juvenile" | "adult";
  "satiety_milli": number;
  "energy_milli": number;
  "health_milli": number;
  "activity": "idle" | "assigned" | "breeding" | "evolving" | "battle_reserved" | "away_mission";
  "equipped_skill_ids": Array<string>;
}

export interface SessionDeltaResponseDeltaChangesItemEggsUpsertItem {
  "egg_id": string;
  "species_id": string;
}

export interface SessionDeltaResponseDeltaChangesItemJobsUpsertItem {
  "job_id": string;
  "kind": "build" | "hatch" | "breed" | "evolution";
  "state": "queued" | "started" | "ready";
  "target_id": string;
  "end_at": string | null;
}

export interface SessionDeltaResponseDeltaChangesItemQuestsUpsertItem {
  "quest_id": string;
  "period_id": string;
  "progress": number;
  "claimable": boolean;
  "claimed": boolean;
}

export interface SessionDeltaResponseDeltaChangesItemQuestsRemovedItem {
  "quest_id": string;
  "period_id": string;
}

export interface SessionDeltaResponseDeltaChangesItemTutorialStateLeader {
  "template": "m" | "f";
  "name": string;
}

export interface SessionDeltaResponseDeltaChangesItemTutorialState {
  "leader": SessionDeltaResponseDeltaChangesItemTutorialStateLeader | null;
  "intro_started_at": string | null;
  "starter_egg_id": string | null;
  "starter_hatch_job_id": string | null;
  "starter_dragon_id": string | null;
  "starter_farm_id": string | null;
}

export interface SessionDeltaResponseDeltaChangesItem {
  "revision": number;
  "as_of": string;
  "hq_level": number;
  "tutorial_completed": Array<"TUT_001" | "TUT_002" | "TUT_003" | "TUT_004" | "TUT_005" | "TUT_006" | "TUT_007" | "TUT_008" | "TUT_009" | "TUT_010" | "TUT_011">;
  "wallet": Array<SessionDeltaResponseDeltaChangesItemWalletItem>;
  "owned_count": number;
  "preserved_count": number;
  "buildings_upsert": Array<SessionDeltaResponseDeltaChangesItemBuildingsUpsertItem>;
  "buildings_removed": Array<string>;
  "dragons_upsert": Array<SessionDeltaResponseDeltaChangesItemDragonsUpsertItem>;
  "dragons_removed": Array<string>;
  "eggs_upsert": Array<SessionDeltaResponseDeltaChangesItemEggsUpsertItem>;
  "eggs_removed": Array<string>;
  "jobs_upsert": Array<SessionDeltaResponseDeltaChangesItemJobsUpsertItem>;
  "jobs_removed": Array<string>;
  "quests_upsert": Array<SessionDeltaResponseDeltaChangesItemQuestsUpsertItem>;
  "quests_removed": Array<SessionDeltaResponseDeltaChangesItemQuestsRemovedItem>;
  "tutorial_state": SessionDeltaResponseDeltaChangesItemTutorialState;
}

export interface SessionDeltaResponseDelta {
  "status": "delta";
  "server_time": string;
  "session_epoch": number;
  "config_version": number;
  "revision": number;
  "from_revision": number;
  "changes": Array<SessionDeltaResponseDeltaChangesItem>;
}

export interface SessionDeltaResponseReadySnapshotWalletItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
  "reserved": number;
}

export interface SessionDeltaResponseReadySnapshotBuildingsItem {
  "building_id": string;
  "def_id": string;
  "level": number;
  "x": number;
  "y": number;
  "rotation": 0 | 90 | 180 | 270;
  "buffer_amount": number;
  "buffer_resource": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond" | null;
}

export interface SessionDeltaResponseReadySnapshotActiveDragonsItem {
  "dragon_id": string;
  "species_id": string;
  "level": number;
  "age": "baby" | "juvenile" | "adult";
  "satiety_milli": number;
  "energy_milli": number;
  "health_milli": number;
  "activity": "idle" | "assigned" | "breeding" | "evolving" | "battle_reserved" | "away_mission";
  "equipped_skill_ids": Array<string>;
}

export interface SessionDeltaResponseReadySnapshotEggsItem {
  "egg_id": string;
  "species_id": string;
}

export interface SessionDeltaResponseReadySnapshotJobsItem {
  "job_id": string;
  "kind": "build" | "hatch" | "breed" | "evolution";
  "state": "queued" | "started" | "ready";
  "target_id": string;
  "end_at": string | null;
}

export interface SessionDeltaResponseReadySnapshotQuestsItem {
  "quest_id": string;
  "period_id": string;
  "progress": number;
  "claimable": boolean;
  "claimed": boolean;
}

export interface SessionDeltaResponseReadySnapshotTutorialStateLeader {
  "template": "m" | "f";
  "name": string;
}

export interface SessionDeltaResponseReadySnapshotTutorialState {
  "leader": SessionDeltaResponseReadySnapshotTutorialStateLeader | null;
  "intro_started_at": string | null;
  "starter_egg_id": string | null;
  "starter_hatch_job_id": string | null;
  "starter_dragon_id": string | null;
  "starter_farm_id": string | null;
}

export interface SessionDeltaResponseReadySnapshot {
  "revision": number;
  "as_of": string;
  "tutorial_completed": Array<"TUT_001" | "TUT_002" | "TUT_003" | "TUT_004" | "TUT_005" | "TUT_006" | "TUT_007" | "TUT_008" | "TUT_009" | "TUT_010" | "TUT_011">;
  "hq_level": number;
  "wallet": Array<SessionDeltaResponseReadySnapshotWalletItem>;
  "buildings": Array<SessionDeltaResponseReadySnapshotBuildingsItem>;
  "active_dragons": Array<SessionDeltaResponseReadySnapshotActiveDragonsItem>;
  "owned_count": number;
  "preserved_count": number;
  "eggs": Array<SessionDeltaResponseReadySnapshotEggsItem>;
  "jobs": Array<SessionDeltaResponseReadySnapshotJobsItem>;
  "quests": Array<SessionDeltaResponseReadySnapshotQuestsItem>;
  "tutorial_state": SessionDeltaResponseReadySnapshotTutorialState;
}

export interface SessionDeltaResponseReady {
  "status": "ready";
  "server_time": string;
  "session_epoch": number;
  "config_version": number;
  "revision": number;
  "snapshot": SessionDeltaResponseReadySnapshot;
}

export interface SessionDeltaResponseSyncingSnapshotWalletItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
  "reserved": number;
}

export interface SessionDeltaResponseSyncingSnapshotBuildingsItem {
  "building_id": string;
  "def_id": string;
  "level": number;
  "x": number;
  "y": number;
  "rotation": 0 | 90 | 180 | 270;
  "buffer_amount": number;
  "buffer_resource": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond" | null;
}

export interface SessionDeltaResponseSyncingSnapshotActiveDragonsItem {
  "dragon_id": string;
  "species_id": string;
  "level": number;
  "age": "baby" | "juvenile" | "adult";
  "satiety_milli": number;
  "energy_milli": number;
  "health_milli": number;
  "activity": "idle" | "assigned" | "breeding" | "evolving" | "battle_reserved" | "away_mission";
  "equipped_skill_ids": Array<string>;
}

export interface SessionDeltaResponseSyncingSnapshotEggsItem {
  "egg_id": string;
  "species_id": string;
}

export interface SessionDeltaResponseSyncingSnapshotJobsItem {
  "job_id": string;
  "kind": "build" | "hatch" | "breed" | "evolution";
  "state": "queued" | "started" | "ready";
  "target_id": string;
  "end_at": string | null;
}

export interface SessionDeltaResponseSyncingSnapshotQuestsItem {
  "quest_id": string;
  "period_id": string;
  "progress": number;
  "claimable": boolean;
  "claimed": boolean;
}

export interface SessionDeltaResponseSyncingSnapshotTutorialStateLeader {
  "template": "m" | "f";
  "name": string;
}

export interface SessionDeltaResponseSyncingSnapshotTutorialState {
  "leader": SessionDeltaResponseSyncingSnapshotTutorialStateLeader | null;
  "intro_started_at": string | null;
  "starter_egg_id": string | null;
  "starter_hatch_job_id": string | null;
  "starter_dragon_id": string | null;
  "starter_farm_id": string | null;
}

export interface SessionDeltaResponseSyncingSnapshot {
  "revision": number;
  "as_of": string;
  "tutorial_completed": Array<"TUT_001" | "TUT_002" | "TUT_003" | "TUT_004" | "TUT_005" | "TUT_006" | "TUT_007" | "TUT_008" | "TUT_009" | "TUT_010" | "TUT_011">;
  "hq_level": number;
  "wallet": Array<SessionDeltaResponseSyncingSnapshotWalletItem>;
  "buildings": Array<SessionDeltaResponseSyncingSnapshotBuildingsItem>;
  "active_dragons": Array<SessionDeltaResponseSyncingSnapshotActiveDragonsItem>;
  "owned_count": number;
  "preserved_count": number;
  "eggs": Array<SessionDeltaResponseSyncingSnapshotEggsItem>;
  "jobs": Array<SessionDeltaResponseSyncingSnapshotJobsItem>;
  "quests": Array<SessionDeltaResponseSyncingSnapshotQuestsItem>;
  "tutorial_state": SessionDeltaResponseSyncingSnapshotTutorialState;
}

export interface SessionDeltaResponseSyncing {
  "status": "syncing";
  "server_time": string;
  "session_epoch": number;
  "config_version": number;
  "revision": number;
  "snapshot": SessionDeltaResponseSyncingSnapshot;
  "retry_after_ms": number;
}

export interface SessionDeltaResponseRejectedErrorParams {

}

export interface SessionDeltaResponseRejected {
  "status": "rejected";
  "server_time": string;
  "error_code": "SESSION_REPLACED" | "VERSION_MISMATCH" | "REGION_LOCKED" | "FEATURE_LOCKED" | "REQUEST_CONFLICT" | "BUSY";
  "error_params": SessionDeltaResponseRejectedErrorParams;
}

export type SessionDeltaResponse = SessionDeltaResponseDelta | SessionDeltaResponseReady | SessionDeltaResponseSyncing | SessionDeltaResponseRejected;

export interface RegionProfileConfirmRequestPayload {

}

export interface RegionProfileConfirmRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": RegionProfileConfirmRequestPayload;
  "request_id": string;
  "expected_revision": number;
}

export interface RegionProfileConfirmResponseCommittedResult {
  "step_id": "TUT_001";
}

export interface RegionProfileConfirmResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": RegionProfileConfirmResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface RegionProfileConfirmResponseRejectedErrorParams {

}

export interface RegionProfileConfirmResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "REQ_MISSING" | "NOT_READY" | "ALREADY_CLAIMED" | "REQUEST_CONFLICT" | "REGION_LOCKED" | "PLAYTIME_LIMIT";
  "error_params": RegionProfileConfirmResponseRejectedErrorParams;
}

export type RegionProfileConfirmResponse = RegionProfileConfirmResponseCommitted | RegionProfileConfirmResponseRejected;

export interface IntroCompleteOrSkipRequestPayload {
  "mode": "complete" | "skip";
}

export interface IntroCompleteOrSkipRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": IntroCompleteOrSkipRequestPayload;
  "request_id": string;
  "expected_revision": number;
}

export interface IntroCompleteOrSkipResponseCommittedResult {
  "step_id": "TUT_002";
}

export interface IntroCompleteOrSkipResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": IntroCompleteOrSkipResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface IntroCompleteOrSkipResponseRejectedErrorParams {

}

export interface IntroCompleteOrSkipResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "REQ_MISSING" | "NOT_READY" | "ALREADY_CLAIMED" | "REQUEST_CONFLICT";
  "error_params": IntroCompleteOrSkipResponseRejectedErrorParams;
}

export type IntroCompleteOrSkipResponse = IntroCompleteOrSkipResponseCommitted | IntroCompleteOrSkipResponseRejected;

export interface LeaderCreateRequestPayload {
  "template": "m" | "f";
  "name": string;
}

export interface LeaderCreateRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": LeaderCreateRequestPayload;
  "request_id": string;
  "expected_revision": number;
}

export interface LeaderCreateResponseCommittedResultLeader {
  "template": "m" | "f";
  "name": string;
}

export interface LeaderCreateResponseCommittedResult {
  "step_id": "TUT_003";
  "leader": LeaderCreateResponseCommittedResultLeader;
}

export interface LeaderCreateResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": LeaderCreateResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface LeaderCreateResponseRejectedErrorParams {

}

export interface LeaderCreateResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "REQ_MISSING" | "NOT_READY" | "ALREADY_CLAIMED" | "REQUEST_CONFLICT" | "NAME_REJECTED";
  "error_params": LeaderCreateResponseRejectedErrorParams;
}

export type LeaderCreateResponse = LeaderCreateResponseCommitted | LeaderCreateResponseRejected;

export interface TutorialFindEggRequestPayload {

}

export interface TutorialFindEggRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": TutorialFindEggRequestPayload;
  "request_id": string;
  "expected_revision": number;
}

export interface TutorialFindEggResponseCommittedResult {
  "step_id": "TUT_004";
  "egg_id": string;
}

export interface TutorialFindEggResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": TutorialFindEggResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface TutorialFindEggResponseRejectedErrorParams {

}

export interface TutorialFindEggResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "REQ_MISSING" | "NOT_READY" | "ALREADY_CLAIMED" | "REQUEST_CONFLICT";
  "error_params": TutorialFindEggResponseRejectedErrorParams;
}

export type TutorialFindEggResponse = TutorialFindEggResponseCommitted | TutorialFindEggResponseRejected;

export interface TutorialPlaceEggRequestPayload {
  "egg_id": string;
  "nest_id": string;
}

export interface TutorialPlaceEggRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": TutorialPlaceEggRequestPayload;
  "request_id": string;
  "expected_revision": number;
}

export interface TutorialPlaceEggResponseCommittedResult {
  "step_id": "TUT_005";
  "job_id": string;
  "end_at": string;
}

export interface TutorialPlaceEggResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": TutorialPlaceEggResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface TutorialPlaceEggResponseRejectedErrorParams {

}

export interface TutorialPlaceEggResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "REQ_MISSING" | "NOT_READY" | "ALREADY_CLAIMED" | "REQUEST_CONFLICT" | "HATCH_SLOT_FULL" | "DRAGON_CAP_FULL";
  "error_params": TutorialPlaceEggResponseRejectedErrorParams;
}

export type TutorialPlaceEggResponse = TutorialPlaceEggResponseCommitted | TutorialPlaceEggResponseRejected;

export interface TutorialHatchCompleteRequestPayload {
  "job_id": string;
}

export interface TutorialHatchCompleteRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": TutorialHatchCompleteRequestPayload;
  "request_id": string;
  "expected_revision": number;
}

export interface TutorialHatchCompleteResponseCommittedResult {
  "step_id": "TUT_006";
  "dragon_id": string;
  "species_id": "DRG_001";
}

export interface TutorialHatchCompleteResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": TutorialHatchCompleteResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface TutorialHatchCompleteResponseRejectedErrorParams {

}

export interface TutorialHatchCompleteResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "REQ_MISSING" | "NOT_READY" | "ALREADY_CLAIMED" | "REQUEST_CONFLICT";
  "error_params": TutorialHatchCompleteResponseRejectedErrorParams;
}

export type TutorialHatchCompleteResponse = TutorialHatchCompleteResponseCommitted | TutorialHatchCompleteResponseRejected;

export interface TutorialDragonSeenRequestPayload {
  "dragon_id": string;
}

export interface TutorialDragonSeenRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": TutorialDragonSeenRequestPayload;
  "request_id": string;
  "expected_revision": number;
}

export interface TutorialDragonSeenResponseCommittedResult {
  "step_id": "TUT_007";
}

export interface TutorialDragonSeenResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": TutorialDragonSeenResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface TutorialDragonSeenResponseRejectedErrorParams {

}

export interface TutorialDragonSeenResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "REQ_MISSING" | "NOT_READY" | "ALREADY_CLAIMED" | "REQUEST_CONFLICT";
  "error_params": TutorialDragonSeenResponseRejectedErrorParams;
}

export type TutorialDragonSeenResponse = TutorialDragonSeenResponseCommitted | TutorialDragonSeenResponseRejected;

export interface TutorialBuildFarmRequestPayload {

}

export interface TutorialBuildFarmRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": TutorialBuildFarmRequestPayload;
  "request_id": string;
  "expected_revision": number;
}

export interface TutorialBuildFarmResponseCommittedResult {
  "step_id": "TUT_008";
  "building_id": string;
  "def_id": "BLD_004";
  "initial_buffer_food": 200;
}

export interface TutorialBuildFarmResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": TutorialBuildFarmResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface TutorialBuildFarmResponseRejectedErrorParams {

}

export interface TutorialBuildFarmResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "REQ_MISSING" | "NOT_READY" | "ALREADY_CLAIMED" | "REQUEST_CONFLICT" | "CELL_OCCUPIED";
  "error_params": TutorialBuildFarmResponseRejectedErrorParams;
}

export type TutorialBuildFarmResponse = TutorialBuildFarmResponseCommitted | TutorialBuildFarmResponseRejected;

export interface TutorialFeedRequestPayload {
  "dragon_id": string;
}

export interface TutorialFeedRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": TutorialFeedRequestPayload;
  "request_id": string;
  "expected_revision": number;
}

export interface TutorialFeedResponseCommittedResult {
  "step_id": "TUT_010";
  "dragon_id": string;
  "consumed_food": 50;
  "level": 2;
  "age": "baby" | "juvenile" | "adult";
}

export interface TutorialFeedResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": TutorialFeedResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface TutorialFeedResponseRejectedErrorParams {

}

export interface TutorialFeedResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "REQ_MISSING" | "NOT_READY" | "ALREADY_CLAIMED" | "REQUEST_CONFLICT" | "INSUFFICIENT_FOOD" | "DRAGON_BUSY";
  "error_params": TutorialFeedResponseRejectedErrorParams;
}

export type TutorialFeedResponse = TutorialFeedResponseCommitted | TutorialFeedResponseRejected;

export interface TutorialCompleteRequestPayload {

}

export interface TutorialCompleteRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": TutorialCompleteRequestPayload;
  "request_id": string;
  "expected_revision": number;
}

export interface TutorialCompleteResponseCommittedResult {
  "step_id": "TUT_011";
  "tutorial_done": true;
}

export interface TutorialCompleteResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": TutorialCompleteResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface TutorialCompleteResponseRejectedErrorParams {

}

export interface TutorialCompleteResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "REQ_MISSING" | "NOT_READY" | "ALREADY_CLAIMED" | "REQUEST_CONFLICT";
  "error_params": TutorialCompleteResponseRejectedErrorParams;
}

export type TutorialCompleteResponse = TutorialCompleteResponseCommitted | TutorialCompleteResponseRejected;

export interface DragonFeedRequestPayload {
  "dragon_id": string;
  "food_qty": number;
}

export interface DragonFeedRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": DragonFeedRequestPayload;
  "request_id": string;
  "expected_revision"?: number;
}

export interface DragonFeedResponseCommittedResult {
  "dragon_id": string;
  "consumed_food": number;
  "satiety_before_milli": number;
  "satiety_after_milli": number;
  "xp_granted": number;
}

export interface DragonFeedResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": DragonFeedResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface DragonFeedResponseRejectedErrorParams {

}

export interface DragonFeedResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "DRAGON_BUSY" | "INVALID_QUANTITY" | "INSUFFICIENT_FOOD" | "SESSION_REPLACED" | "REQUEST_CONFLICT" | "DRAGON_PRESERVED" | "VERSION_MISMATCH" | "FEATURE_LOCKED";
  "error_params": DragonFeedResponseRejectedErrorParams;
}

export type DragonFeedResponse = DragonFeedResponseCommitted | DragonFeedResponseRejected;

export interface DragonFeedAllRequestPayload {
  "target_hunger": number;
  "maximum_food": number;
}

export interface DragonFeedAllRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": DragonFeedAllRequestPayload;
  "request_id": string;
  "expected_revision": number;
}

export interface DragonFeedAllResponseCommittedResultEntriesItem {
  "dragon_id": string;
  "consumed_food": number;
  "satiety_before_milli": number;
  "satiety_after_milli": number;
  "xp_granted": number;
}

export interface DragonFeedAllResponseCommittedResult {
  "consumed_food": number;
  "entries": Array<DragonFeedAllResponseCommittedResultEntriesItem>;
  "skipped_dragon_ids": Array<string>;
}

export interface DragonFeedAllResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": DragonFeedAllResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface DragonFeedAllResponseRejectedErrorParams {

}

export interface DragonFeedAllResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "INVALID_QUANTITY" | "INSUFFICIENT_FOOD" | "SESSION_REPLACED" | "REQUEST_CONFLICT" | "VERSION_MISMATCH" | "FEATURE_LOCKED" | "NOT_OWNED";
  "error_params": DragonFeedAllResponseRejectedErrorParams;
}

export type DragonFeedAllResponse = DragonFeedAllResponseCommitted | DragonFeedAllResponseRejected;

export interface BuildingCollectRequestPayload {
  "building_id": string;
}

export interface BuildingCollectRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": BuildingCollectRequestPayload;
  "request_id": string;
  "expected_revision"?: number;
}

export interface BuildingCollectResponseCommittedResultEntriesItem {
  "building_id": string;
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "collected": number;
}

export interface BuildingCollectResponseCommittedResultWalletDeltaItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
}

export interface BuildingCollectResponseCommittedResult {
  "entries": Array<BuildingCollectResponseCommittedResultEntriesItem>;
  "wallet_delta": Array<BuildingCollectResponseCommittedResultWalletDeltaItem>;
}

export interface BuildingCollectResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": BuildingCollectResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface BuildingCollectResponseRejectedErrorParams {

}

export interface BuildingCollectResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_PRODUCER" | "SESSION_REPLACED" | "REQUEST_CONFLICT" | "VERSION_MISMATCH" | "FEATURE_LOCKED" | "NOT_OWNED";
  "error_params": BuildingCollectResponseRejectedErrorParams;
}

export type BuildingCollectResponse = BuildingCollectResponseCommitted | BuildingCollectResponseRejected;

export interface BuildingCollectAllRequestPayload {

}

export interface BuildingCollectAllRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": BuildingCollectAllRequestPayload;
  "request_id": string;
  "expected_revision": number;
}

export interface BuildingCollectAllResponseCommittedResultEntriesItem {
  "building_id": string;
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "collected": number;
}

export interface BuildingCollectAllResponseCommittedResultWalletDeltaItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
}

export interface BuildingCollectAllResponseCommittedResult {
  "entries": Array<BuildingCollectAllResponseCommittedResultEntriesItem>;
  "wallet_delta": Array<BuildingCollectAllResponseCommittedResultWalletDeltaItem>;
}

export interface BuildingCollectAllResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": BuildingCollectAllResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface BuildingCollectAllResponseRejectedErrorParams {

}

export interface BuildingCollectAllResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "SESSION_REPLACED" | "REQUEST_CONFLICT" | "VERSION_MISMATCH" | "FEATURE_LOCKED" | "NOT_OWNED";
  "error_params": BuildingCollectAllResponseRejectedErrorParams;
}

export type BuildingCollectAllResponse = BuildingCollectAllResponseCommitted | BuildingCollectAllResponseRejected;

export interface BuildingCreateRequestPayload {
  "def_id": string;
  "x": number;
  "y": number;
  "rotation": 0 | 90 | 180 | 270;
}

export interface BuildingCreateRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": BuildingCreateRequestPayload;
  "request_id": string;
  "expected_revision"?: number;
}

export interface BuildingCreateResponseCommittedResultJob {
  "job_id": string;
  "ready_at": string;
  "config_version": number;
}

export interface BuildingCreateResponseCommittedResult {
  "building_id": string;
  "job": BuildingCreateResponseCommittedResultJob;
}

export interface BuildingCreateResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": BuildingCreateResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface BuildingCreateResponseRejectedErrorParams {

}

export interface BuildingCreateResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "FEATURE_LOCKED" | "HQ_LOCKED" | "CELL_OCCUPIED" | "NO_BUILDER" | "INSUFFICIENT" | "SESSION_REPLACED" | "REQUEST_CONFLICT" | "VERSION_MISMATCH" | "NOT_OWNED";
  "error_params": BuildingCreateResponseRejectedErrorParams;
}

export type BuildingCreateResponse = BuildingCreateResponseCommitted | BuildingCreateResponseRejected;

export interface BuildingUpgradeRequestPayload {
  "building_id": string;
  "target_level": number;
  "target_step": 1;
}

export interface BuildingUpgradeRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": BuildingUpgradeRequestPayload;
  "request_id": string;
  "expected_revision"?: number;
}

export interface BuildingUpgradeResponseCommittedResultJob {
  "job_id": string;
  "ready_at": string;
  "config_version": number;
}

export interface BuildingUpgradeResponseCommittedResult {
  "building_id": string;
  "target_level": number;
  "target_step": 1;
  "job": BuildingUpgradeResponseCommittedResultJob;
}

export interface BuildingUpgradeResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": BuildingUpgradeResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface BuildingUpgradeResponseRejectedErrorParams {

}

export interface BuildingUpgradeResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "LEVEL_INVALID" | "HQ_LOCKED" | "NO_BUILDER" | "INSUFFICIENT" | "SESSION_REPLACED" | "REQUEST_CONFLICT" | "VERSION_MISMATCH" | "FEATURE_LOCKED";
  "error_params": BuildingUpgradeResponseRejectedErrorParams;
}

export type BuildingUpgradeResponse = BuildingUpgradeResponseCommitted | BuildingUpgradeResponseRejected;

export interface EggHatchPreviewRequestPayload {
  "egg_id": string;
}

export interface EggHatchPreviewRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": EggHatchPreviewRequestPayload;
}

export interface EggHatchPreviewResponseOkResultCostResourcesItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
}

export interface EggHatchPreviewResponseOkResultCostItemsItem {
  "item_id": string;
  "quantity": number;
}

export interface EggHatchPreviewResponseOkResultCost {
  "resources": Array<EggHatchPreviewResponseOkResultCostResourcesItem>;
  "items": Array<EggHatchPreviewResponseOkResultCostItemsItem>;
}

export interface EggHatchPreviewResponseOkResultCounts {
  "active": number;
  "owned": number;
  "pending_hatch": number;
  "active_cap": number;
  "owned_cap": number;
}

export interface EggHatchPreviewResponseOkResult {
  "preview_id": string;
  "expires_at": string;
  "eligible": boolean;
  "cost": EggHatchPreviewResponseOkResultCost;
  "requirements": Array<string>;
  "duration_seconds": number;
  "counts": EggHatchPreviewResponseOkResultCounts;
  "slot_ids": Array<string>;
}

export interface EggHatchPreviewResponseOk {
  "status": "ok";
  "server_time": string;
  "revision": number;
  "result": EggHatchPreviewResponseOkResult;
}

export interface EggHatchPreviewResponseRejectedErrorParams {

}

export interface EggHatchPreviewResponseRejected {
  "status": "rejected";
  "server_time": string;
  "revision": number;
  "error_code": "SESSION_REPLACED" | "VERSION_MISMATCH" | "FEATURE_LOCKED" | "NOT_OWNED";
  "error_params": EggHatchPreviewResponseRejectedErrorParams;
}

export type EggHatchPreviewResponse = EggHatchPreviewResponseOk | EggHatchPreviewResponseRejected;

export interface EggHatchStartRequestPayload {
  "egg_id": string;
  "slot_id": string;
  "preview_id": string;
}

export interface EggHatchStartRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": EggHatchStartRequestPayload;
  "request_id": string;
  "expected_revision"?: number;
}

export interface EggHatchStartResponseCommittedResultJob {
  "job_id": string;
  "ready_at": string;
  "config_version": number;
}

export interface EggHatchStartResponseCommittedResult {
  "job": EggHatchStartResponseCommittedResultJob;
  "reserved_owned_slot": boolean;
}

export interface EggHatchStartResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": EggHatchStartResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface EggHatchStartResponseRejectedErrorParams {

}

export interface EggHatchStartResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "HATCH_SLOT_FULL" | "DRAGON_CAP_FULL" | "PREVIEW_EXPIRED" | "SESSION_REPLACED" | "REQUEST_CONFLICT" | "VERSION_MISMATCH" | "FEATURE_LOCKED";
  "error_params": EggHatchStartResponseRejectedErrorParams;
}

export type EggHatchStartResponse = EggHatchStartResponseCommitted | EggHatchStartResponseRejected;

export interface EggHatchClaimRequestPayload {
  "job_id": string;
}

export interface EggHatchClaimRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": EggHatchClaimRequestPayload;
  "request_id": string;
  "expected_revision"?: number;
}

export interface EggHatchClaimResponseCommittedResultCounts {
  "active": number;
  "owned": number;
  "pending_hatch": number;
  "active_cap": number;
  "owned_cap": number;
}

export interface EggHatchClaimResponseCommittedResult {
  "dragon_id": string;
  "species_id": string;
  "destination": "active" | "preserved";
  "counts": EggHatchClaimResponseCommittedResultCounts;
}

export interface EggHatchClaimResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": EggHatchClaimResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface EggHatchClaimResponseRejectedErrorParams {

}

export interface EggHatchClaimResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "NOT_READY" | "ALREADY_CLAIMED" | "SESSION_REPLACED" | "REQUEST_CONFLICT" | "VERSION_MISMATCH" | "FEATURE_LOCKED";
  "error_params": EggHatchClaimResponseRejectedErrorParams;
}

export type EggHatchClaimResponse = EggHatchClaimResponseCommitted | EggHatchClaimResponseRejected;

export interface QuestClaimRequestPayload {
  "quest_id": string;
  "period_id": string;
}

export interface QuestClaimRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": QuestClaimRequestPayload;
  "request_id": string;
  "expected_revision"?: number;
}

export interface QuestClaimResponseCommittedResultGrantsResourcesItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
}

export interface QuestClaimResponseCommittedResultGrantsItemsItem {
  "item_id": string;
  "quantity": number;
}

export interface QuestClaimResponseCommittedResultGrants {
  "resources": Array<QuestClaimResponseCommittedResultGrantsResourcesItem>;
  "items": Array<QuestClaimResponseCommittedResultGrantsItemsItem>;
  "gear_instance_ids": Array<string>;
  "entitlement_ids": Array<string>;
}

export interface QuestClaimResponseCommittedResult {
  "claim_key": string;
  "grants": QuestClaimResponseCommittedResultGrants;
}

export interface QuestClaimResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": QuestClaimResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface QuestClaimResponseRejectedErrorParams {

}

export interface QuestClaimResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "NOT_READY" | "ALREADY_CLAIMED" | "SESSION_REPLACED" | "REQUEST_CONFLICT" | "VERSION_MISMATCH" | "FEATURE_LOCKED";
  "error_params": QuestClaimResponseRejectedErrorParams;
}

export type QuestClaimResponse = QuestClaimResponseCommitted | QuestClaimResponseRejected;

export interface BattleResolveRequestPayloadLineupItem {
  "dragon_id": string;
  "position": number;
}

export interface BattleResolveRequestPayloadTacticsItem {
  "dragon_id": string;
  "target_priority": "nearest" | "lowest_hp" | "strongest" | "protect_ally";
  "skill_order": Array<string>;
}

export interface BattleResolveRequestPayload {
  "stage_id": "PVE_001" | "PVE_002" | "PVE_003" | "PVE_004";
  "lineup": Array<BattleResolveRequestPayloadLineupItem>;
  "tactics": Array<BattleResolveRequestPayloadTacticsItem>;
}

export interface BattleResolveRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": BattleResolveRequestPayload;
  "request_id": string;
  "expected_revision"?: number;
}

export interface BattleResolveResponseCommittedResultSummary {
  "ticks": number;
  "reason": "objective_complete" | "team_defeated" | "timeout";
}

export interface BattleResolveResponseCommittedResultReplay {
  "codec_version": string;
  "bytes": number;
  "ref": string;
}

export interface BattleResolveResponseCommittedResultGrantsResourcesItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
}

export interface BattleResolveResponseCommittedResultGrantsItemsItem {
  "item_id": string;
  "quantity": number;
}

export interface BattleResolveResponseCommittedResultGrants {
  "resources": Array<BattleResolveResponseCommittedResultGrantsResourcesItem>;
  "items": Array<BattleResolveResponseCommittedResultGrantsItemsItem>;
  "gear_instance_ids": Array<string>;
  "entitlement_ids": Array<string>;
}

export interface BattleResolveResponseCommittedResultContributionsAvailableRowsItem {
  "dragon_id": string;
  "position": number;
  "damage_dealt": number;
  "damage_taken": number;
  "healing_done": number;
  "shield_absorbed": number;
  "reactions_triggered": number | null;
}

export interface BattleResolveResponseCommittedResultContributionsAvailable {
  "state": "available";
  "rows": Array<BattleResolveResponseCommittedResultContributionsAvailableRowsItem>;
}

export interface BattleResolveResponseCommittedResultContributionsUnavailable {
  "state": "unavailable";
  "reason": "legacy_receipt" | "engine_not_supported";
}

export type BattleResolveResponseCommittedResultContributions = BattleResolveResponseCommittedResultContributionsAvailable | BattleResolveResponseCommittedResultContributionsUnavailable;

export interface BattleResolveResponseCommittedResult {
  "battle_id": string;
  "outcome": "win" | "loss";
  "summary": BattleResolveResponseCommittedResultSummary;
  "replay": BattleResolveResponseCommittedResultReplay | null;
  "grants": BattleResolveResponseCommittedResultGrants;
  "contributions": BattleResolveResponseCommittedResultContributions;
}

export interface BattleResolveResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": BattleResolveResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface BattleResolveResponseRejectedErrorParams {

}

export interface BattleResolveResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "FEATURE_LOCKED" | "STAGE_LOCKED" | "LINEUP_INVALID" | "DRAGON_INELIGIBLE" | "TACTICS_INVALID" | "VERSION_MISMATCH" | "SESSION_REPLACED" | "REQUEST_CONFLICT" | "BATTLE_BUSY" | "BATTLE_ABORTED" | "NOT_OWNED";
  "error_params": BattleResolveResponseRejectedErrorParams;
}

export interface BattleResolveResponsePending {
  "request_id": string;
  "status": "pending";
  "battle_id": string;
  "retry_after_ms": number;
}

export type BattleResolveResponse = BattleResolveResponseCommitted | BattleResolveResponseRejected | BattleResolveResponsePending;

export interface BuildingCancelJobRequestPayload {
  "job_id": string;
  "preview_id": string;
}

export interface BuildingCancelJobRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": BuildingCancelJobRequestPayload;
  "request_id": string;
  "expected_revision"?: number;
}

export interface BuildingCancelJobResponseCommittedResultRefundResourcesItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
}

export interface BuildingCancelJobResponseCommittedResultRefundItemsItem {
  "item_id": string;
  "quantity": number;
}

export interface BuildingCancelJobResponseCommittedResultRefund {
  "resources": Array<BuildingCancelJobResponseCommittedResultRefundResourcesItem>;
  "items": Array<BuildingCancelJobResponseCommittedResultRefundItemsItem>;
}

export interface BuildingCancelJobResponseCommittedResult {
  "job_id": string;
  "state": "cancelled";
  "refund": BuildingCancelJobResponseCommittedResultRefund;
  "released_reservation_ids": Array<string>;
}

export interface BuildingCancelJobResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": BuildingCancelJobResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface BuildingCancelJobResponseRejectedErrorParams {

}

export interface BuildingCancelJobResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "NOT_OWNED" | "JOB_FINISHED" | "PREVIEW_EXPIRED" | "SESSION_REPLACED" | "REQUEST_CONFLICT" | "VERSION_MISMATCH" | "FEATURE_LOCKED";
  "error_params": BuildingCancelJobResponseRejectedErrorParams;
}

export type BuildingCancelJobResponse = BuildingCancelJobResponseCommitted | BuildingCancelJobResponseRejected;

export interface ItemUseRequestPayload {
  "item_id": "ITM_002" | "ITM_003" | "ITM_004" | "ITM_005" | "ITM_007" | "ITM_009" | "ITM_087";
  "quantity": number;
  "target_id": string;
  "preview_id": string;
}

export interface ItemUseRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": ItemUseRequestPayload;
  "request_id": string;
  "expected_revision"?: number;
}

export interface ItemUseResponseCommittedResult {
  "item_id": "ITM_002" | "ITM_003" | "ITM_004" | "ITM_005" | "ITM_007" | "ITM_009" | "ITM_087";
  "target_id": string;
  "consumed": number;
  "effect": "job_speedup" | "growth_speedup" | "evolution_extend" | "evolution_reset";
  "seconds_reduced"?: number;
}

export interface ItemUseResponseCommitted {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "committed";
  "result": ItemUseResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface ItemUseResponseRejectedErrorParams {

}

export interface ItemUseResponseRejected {
  "request_id": string;
  "server_time": string;
  "revision": number;
  "status": "rejected";
  "error_code": "ITEM_MISSING" | "INVALID_QUANTITY" | "TARGET_INVALID" | "PREVIEW_EXPIRED" | "SESSION_REPLACED" | "REQUEST_CONFLICT" | "VERSION_MISMATCH" | "FEATURE_LOCKED" | "NOT_OWNED";
  "error_params": ItemUseResponseRejectedErrorParams;
}

export type ItemUseResponse = ItemUseResponseCommitted | ItemUseResponseRejected;

export interface BuildingCancelPreviewRequestPayload {
  "job_id": string;
}

export interface BuildingCancelPreviewRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": BuildingCancelPreviewRequestPayload;
}

export interface BuildingCancelPreviewResponseOkResultCostResourcesItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
}

export interface BuildingCancelPreviewResponseOkResultCostItemsItem {
  "item_id": string;
  "quantity": number;
}

export interface BuildingCancelPreviewResponseOkResultCost {
  "resources": Array<BuildingCancelPreviewResponseOkResultCostResourcesItem>;
  "items": Array<BuildingCancelPreviewResponseOkResultCostItemsItem>;
}

export interface BuildingCancelPreviewResponseOkResultRefundResourcesItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
}

export interface BuildingCancelPreviewResponseOkResultRefundItemsItem {
  "item_id": string;
  "quantity": number;
}

export interface BuildingCancelPreviewResponseOkResultRefund {
  "resources": Array<BuildingCancelPreviewResponseOkResultRefundResourcesItem>;
  "items": Array<BuildingCancelPreviewResponseOkResultRefundItemsItem>;
}

export interface BuildingCancelPreviewResponseOkResult {
  "preview_id": string;
  "expires_at": string;
  "eligible": boolean;
  "cost": BuildingCancelPreviewResponseOkResultCost;
  "requirements": Array<string>;
  "job_id": string;
  "job_state": "queued" | "started";
  "refund": BuildingCancelPreviewResponseOkResultRefund;
}

export interface BuildingCancelPreviewResponseOk {
  "status": "ok";
  "server_time": string;
  "revision": number;
  "result": BuildingCancelPreviewResponseOkResult;
}

export interface BuildingCancelPreviewResponseRejectedErrorParams {

}

export interface BuildingCancelPreviewResponseRejected {
  "status": "rejected";
  "server_time": string;
  "revision": number;
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "JOB_FINISHED" | "PREVIEW_EXPIRED";
  "error_params": BuildingCancelPreviewResponseRejectedErrorParams;
}

export type BuildingCancelPreviewResponse = BuildingCancelPreviewResponseOk | BuildingCancelPreviewResponseRejected;

export interface ItemUsePreviewRequestPayload {
  "item_id": "ITM_002" | "ITM_003" | "ITM_004" | "ITM_005" | "ITM_007" | "ITM_009" | "ITM_087";
  "quantity": number;
  "target_id": string;
}

export interface ItemUsePreviewRequest {
  "session_epoch": number;
  "config_version": number;
  "payload": ItemUsePreviewRequestPayload;
}

export interface ItemUsePreviewResponseOkResultCostResourcesItem {
  "resource_id": "gold" | "food" | "wood" | "stone" | "crystal" | "diamond";
  "amount": number;
}

export interface ItemUsePreviewResponseOkResultCostItemsItem {
  "item_id": string;
  "quantity": number;
}

export interface ItemUsePreviewResponseOkResultCost {
  "resources": Array<ItemUsePreviewResponseOkResultCostResourcesItem>;
  "items": Array<ItemUsePreviewResponseOkResultCostItemsItem>;
}

export interface ItemUsePreviewResponseOkResult {
  "preview_id": string;
  "expires_at": string;
  "eligible": boolean;
  "cost": ItemUsePreviewResponseOkResultCost;
  "requirements": Array<string>;
  "item_id": "ITM_002" | "ITM_003" | "ITM_004" | "ITM_005" | "ITM_007" | "ITM_009" | "ITM_087";
  "target_id": string;
  "quantity": number;
  "effect": "job_speedup" | "growth_speedup" | "evolution_extend" | "evolution_reset";
  "seconds_reduced"?: number;
}

export interface ItemUsePreviewResponseOk {
  "status": "ok";
  "server_time": string;
  "revision": number;
  "result": ItemUsePreviewResponseOkResult;
}

export interface ItemUsePreviewResponseRejectedErrorParams {

}

export interface ItemUsePreviewResponseRejected {
  "status": "rejected";
  "server_time": string;
  "revision": number;
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "ITEM_MISSING" | "TARGET_INVALID" | "INVALID_QUANTITY";
  "error_params": ItemUsePreviewResponseRejectedErrorParams;
}

export type ItemUsePreviewResponse = ItemUsePreviewResponseOk | ItemUsePreviewResponseRejected;

export interface SkillTemplateSaveRequestPayload {
  "dragon_id": string;
  "template": "combat" | "work";
  "skill_ids": Array<string>;
}

export interface SkillTemplateSaveRequest {
  "request_id": string;
  "session_epoch": number;
  "config_version": number;
  "expected_revision": number;
  "payload": SkillTemplateSaveRequestPayload;
}

export interface SkillTemplateSaveResponseCommittedResult {
  "dragon_id": string;
  "template": "combat" | "work";
  "skill_ids": Array<string>;
}

export interface SkillTemplateSaveResponseCommitted {
  "status": "committed";
  "request_id": string;
  "server_time": string;
  "revision": number;
  "result": SkillTemplateSaveResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface SkillTemplateSaveResponseRejectedErrorParams {

}

export interface SkillTemplateSaveResponseRejected {
  "status": "rejected";
  "request_id": string;
  "server_time": string;
  "revision": number;
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "DRAGON_BUSY" | "DRAGON_PRESERVED" | "SKILL_NOT_LEARNED" | "SLOT_CAP" | "DUPLICATE_SKILL" | "REQUEST_CONFLICT";
  "error_params": SkillTemplateSaveResponseRejectedErrorParams;
}

export type SkillTemplateSaveResponse = SkillTemplateSaveResponseCommitted | SkillTemplateSaveResponseRejected;

export interface SkillTemplateApplyRequestPayload {
  "dragon_id": string;
  "template": "combat" | "work";
}

export interface SkillTemplateApplyRequest {
  "request_id": string;
  "session_epoch": number;
  "config_version": number;
  "expected_revision": number;
  "payload": SkillTemplateApplyRequestPayload;
}

export interface SkillTemplateApplyResponseCommittedResult {
  "dragon_id": string;
  "template": "combat" | "work";
  "skill_ids": Array<string>;
}

export interface SkillTemplateApplyResponseCommitted {
  "status": "committed";
  "request_id": string;
  "server_time": string;
  "revision": number;
  "result": SkillTemplateApplyResponseCommittedResult;
  "ledger_ids": Array<string>;
}

export interface SkillTemplateApplyResponseRejectedErrorParams {

}

export interface SkillTemplateApplyResponseRejected {
  "status": "rejected";
  "request_id": string;
  "server_time": string;
  "revision": number;
  "error_code": "NOT_OWNED" | "FEATURE_LOCKED" | "SESSION_REPLACED" | "VERSION_MISMATCH" | "DRAGON_BUSY" | "DRAGON_PRESERVED" | "SKILL_NOT_LEARNED" | "SLOT_CAP" | "REQ_MISSING" | "REQUEST_CONFLICT";
  "error_params": SkillTemplateApplyResponseRejectedErrorParams;
}

export type SkillTemplateApplyResponse = SkillTemplateApplyResponseCommitted | SkillTemplateApplyResponseRejected;
