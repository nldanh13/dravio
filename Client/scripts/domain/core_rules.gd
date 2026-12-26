class_name CoreRules
extends RefCounted
## Luật bão đảo để hiển thị trước. Máy chủ chốt giờ, kiểm rồng và chạy trận.
## Đợt bão chỉ bắt đầu khi người chơi chăm lõi; lỡ hay thua không mất gì, thắng không có thưởng.

enum Phase { CLOSED, CALM, TENDING, WARNING, STORM, RECOVERY }

const TEND: String = "core.tend"
const SHELTER: String = "core.shelter"
const DEFEND: String = "core.defend"
const TEND_SECONDS: int = 15
const LEADER_SECONDS: int = 30
const STORM_SECONDS: int = 120
const RECOVERY_SECONDS: int = 60


static func phase(state: IslandState, now: int) -> Phase:
	var core: CoreState = state.core
	if not core.enabled or not state.account.tutorial_done:
		return Phase.CLOSED
	if now < core.tend_ends_at:
		return Phase.TENDING
	if now < core.storm_at:
		return Phase.WARNING
	if now < core.ends_at:
		return Phase.STORM
	if now < core.next_at or (core.ends_at > 0 and now - core.ends_at < RECOVERY_SECONDS):
		return Phase.RECOVERY
	return Phase.CALM


## Giờ hết giai đoạn, 0 nếu giai đoạn không có hạn.
static func phase_ends_at(state: IslandState, now: int) -> int:
	var core: CoreState = state.core
	match phase(state, now):
		Phase.TENDING: return core.tend_ends_at
		Phase.WARNING: return core.storm_at
		Phase.STORM: return core.ends_at
		Phase.RECOVERY: return core.next_at if core.next_at > 0 else core.ends_at + RECOVERY_SECONDS
	return 0


static func phase_key(current: Phase) -> String:
	return "ui.core.phase." + (Phase.keys()[current] as String).to_lower()


static func tend_block(state: IslandState) -> String:
	return I18n.t("ui.core.hq_busy") if state.construction_job(state.building_of_type(IslandState.HQ).id) != null else ""


## Câu giải thích vì sao rồng chưa chăm lõi được, rỗng nếu được.
static func tender_block(dragon: DragonState, now: int) -> String:
	var key: String = PveRules.blocked_key(dragon, now)
	if key.is_empty() and dragon.task != null:
		key = "ui.prep.reason.busy"
	if not key.is_empty():
		return I18n.t(key)
	if dragon.satiety <= 0:
		return I18n.t("ui.core.needs_food")
	return I18n.t("ui.core.needs_rest") if dragon.energy <= 0 else ""


static func defender_block(dragon: DragonState, now: int) -> String:
	var key: String = PveRules.blocked_key(dragon, now)
	return I18n.t(key) if not key.is_empty() else ""


## Đội xếp sẵn, mạnh trước theo cách gợi ý của ải PvE cùng loại.
static func suggested(state: IslandState, now: int) -> PackedStringArray:
	var out: PackedStringArray = []
	var stage: PveCatalog.Stage = PveCatalog.p1().stage(state.core.stage_id)
	if stage == null:
		return out
	for id: String in PveRules.suggested(stage, [], state, now):
		if not id.is_empty():
			out.append(id)
	return out


## Gắn lệnh với đúng đợt bão người chơi đang thấy.
static func shelter_payload(state: IslandState) -> String:
	return "storm_at=%d" % state.core.storm_at


static func defend_payload(state: IslandState, team: PackedStringArray) -> String:
	return "%s&dragon_ids=%s" % [shelter_payload(state), ",".join(team)]
