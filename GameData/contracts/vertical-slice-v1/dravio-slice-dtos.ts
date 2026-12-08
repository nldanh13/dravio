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

export interface SessionBootstrapResponseReadySnapshot {
  "revision": number;
  "as_of": string;
  "tutorial_completed": Array<string>;
  "hq_level": number;
  "wallet": Array<SessionBootstrapResponseReadySnapshotWalletItem>;
  "buildings": Array<SessionBootstrapResponseReadySnapshotBuildingsItem>;
  "active_dragons": Array<SessionBootstrapResponseReadySnapshotActiveDragonsItem>;
  "owned_count": number;
  "preserved_count": number;
  "eggs": Array<SessionBootstrapResponseReadySnapshotEggsItem>;
  "jobs": Array<SessionBootstrapResponseReadySnapshotJobsItem>;
  "quests": Array<SessionBootstrapResponseReadySnapshotQuestsItem>;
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

export interface SessionBootstrapResponseSyncingSnapshot {
  "revision": number;
  "as_of": string;
  "tutorial_completed": Array<string>;
  "hq_level": number;
  "wallet": Array<SessionBootstrapResponseSyncingSnapshotWalletItem>;
  "buildings": Array<SessionBootstrapResponseSyncingSnapshotBuildingsItem>;
  "active_dragons": Array<SessionBootstrapResponseSyncingSnapshotActiveDragonsItem>;
  "owned_count": number;
  "preserved_count": number;
  "eggs": Array<SessionBootstrapResponseSyncingSnapshotEggsItem>;
  "jobs": Array<SessionBootstrapResponseSyncingSnapshotJobsItem>;
  "quests": Array<SessionBootstrapResponseSyncingSnapshotQuestsItem>;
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

export interface SessionDeltaResponseDeltaChangesItem {
  "revision": number;
  "as_of": string;
  "hq_level": number;
  "tutorial_completed": Array<string>;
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

export interface SessionDeltaResponseReadySnapshot {
  "revision": number;
  "as_of": string;
  "tutorial_completed": Array<string>;
  "hq_level": number;
  "wallet": Array<SessionDeltaResponseReadySnapshotWalletItem>;
  "buildings": Array<SessionDeltaResponseReadySnapshotBuildingsItem>;
  "active_dragons": Array<SessionDeltaResponseReadySnapshotActiveDragonsItem>;
  "owned_count": number;
  "preserved_count": number;
  "eggs": Array<SessionDeltaResponseReadySnapshotEggsItem>;
  "jobs": Array<SessionDeltaResponseReadySnapshotJobsItem>;
  "quests": Array<SessionDeltaResponseReadySnapshotQuestsItem>;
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

export interface SessionDeltaResponseSyncingSnapshot {
  "revision": number;
  "as_of": string;
  "tutorial_completed": Array<string>;
  "hq_level": number;
  "wallet": Array<SessionDeltaResponseSyncingSnapshotWalletItem>;
  "buildings": Array<SessionDeltaResponseSyncingSnapshotBuildingsItem>;
  "active_dragons": Array<SessionDeltaResponseSyncingSnapshotActiveDragonsItem>;
  "owned_count": number;
  "preserved_count": number;
  "eggs": Array<SessionDeltaResponseSyncingSnapshotEggsItem>;
  "jobs": Array<SessionDeltaResponseSyncingSnapshotJobsItem>;
  "quests": Array<SessionDeltaResponseSyncingSnapshotQuestsItem>;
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
