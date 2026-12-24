class_name ExpeditionRules
extends RefCounted
## Luật thám hiểm để hiển thị trước (D15). Máy chủ chọn đường, tính giờ, hàng mang về và kết quả trận.

const PREVIEW: String = "mission.preview"
const START: String = "mission.start"
const RECALL: String = "mission.recall"
const HQ_MIN: int = 3
const MIN_ENERGY: int = 40
const TIER_MAX: int = 8
## Mỏ từ bậc này cần nghiên cứu Thăm dò địa hình.
const FAR_TIER: int = 4
const SCAN: String = "resource_scan_range_tiles"
const SPEED: String = "expedition_travel_speed"
const SCAN_TECH: String = "TEC_011"
const SCOUT: String = "scout"
const GATHER: String = "gather"
const COMBAT: String = "combat"
## Điểm có quái canh, cùng ải với máy chủ.
const GUARDS: Dictionary[String, String] = {"POI_020": "PVE_005", "POI_021": "PVE_013"}


static func is_open(state: IslandState) -> bool:
	return state.world.enabled and state.account.tutorial_done and state.account.hq_level >= HQ_MIN


static func is_known(poi: WorldCatalog.Poi, state: IslandState) -> bool:
	return poi.id == WorldCatalog.HOME or state.world.discovered.has(poi.id)


static func is_locked(poi: WorldCatalog.Poi, state: IslandState) -> bool:
	return state.account.hq_level < poi.min_hq


## Tên chỉ lộ khi đã tới nơi.
static func name_of(poi: WorldCatalog.Poi, state: IslandState) -> String:
	return I18n.t("ui.world.name." + poi.id) if is_known(poi, state) else I18n.t("ui.world.unknown")


static func gathers(poi: WorldCatalog.Poi) -> bool:
	return poi.type == "resource" and poi.tier >= 1 and poi.tier <= TIER_MAX


static func needs_scan(poi: WorldCatalog.Poi, state: IslandState) -> bool:
	return poi.type == "resource" and poi.tier >= FAR_TIER and ResearchRules.total(SCAN, state) == 0


## Rồng bay 30 ô mỗi giờ, nghiên cứu Tốc độ hành trình làm nhanh hơn.
static func travel_seconds(poi: WorldCatalog.Poi, state: IslandState) -> int:
	return ceili(WorldCatalog.p2().length(WorldCatalog.p2().path_to(poi.id)) * 120.0 * 100.0 / (100 + ResearchRules.total(SPEED, state)))


## Việc đoàn làm được ở điểm này, rỗng nếu không có.
static func job_at(poi: WorldCatalog.Poi, state: IslandState) -> String:
	if poi.id == WorldCatalog.HOME or is_locked(poi, state):
		return ""
	if not is_known(poi, state):
		return SCOUT
	if gathers(poi):
		return "" if needs_scan(poi, state) else GATHER
	return COMBAT if GUARDS.has(poi.id) else ""


## Số đoàn khai thác đi cùng lúc. Dò đường và đánh tập không chiếm chỗ này.
static func slots(state: IslandState) -> int:
	var hq: int = state.account.hq_level
	return 0 if hq < HQ_MIN else mini(5, 1 + (hq - HQ_MIN) / 5)


static func gathering(state: IslandState) -> int:
	var count: int = 0
	for flight: WorldState.Flight in state.world.missions:
		if not flight.resource.is_empty():
			count += 1
	return count


static func team_limit(job: String, state: IslandState) -> int:
	match job:
		GATHER: return 3 if state.account.hq_level >= 10 else 2
		COMBAT: return PveProgress.TEAM_MAX
	return 1


## Vì sao chưa gửi được đoàn tới đây, rỗng nếu được. Không xét rồng.
static func block(poi: WorldCatalog.Poi, state: IslandState, now: int) -> String:
	if is_locked(poi, state):
		return I18n.t("ui.reason.hq", {"n": str(poi.min_hq)})
	var job: String = job_at(poi, state)
	if job.is_empty():
		return I18n.t("ui.world.needs_scan", {"n": str(poi.tier), "name": ResearchRules.name_of(SCAN_TECH)}) if poi.type == "resource" else I18n.t("ui.world.later")
	for flight: WorldState.Flight in state.world.missions:
		if job == GATHER and flight.poi_id == poi.id and now < flight.return_at:
			return I18n.t("ui.world.busy_here")
		if job == COMBAT and not flight.stage_id.is_empty():
			return I18n.t("ui.world.busy_combat")
		if job == SCOUT and flight.stage_id.is_empty() and flight.resource.is_empty():
			return I18n.t("ui.world.busy_scout")
	if job == GATHER:
		if gathering(state) >= slots(state):
			return I18n.t("ui.world.slots_full", {"n": str(gathering(state)), "m": str(slots(state))})
		if state.world.stock(poi, now) <= 0:
			return I18n.t("ui.world.empty_site")
	return ""


static func is_away(dragon: DragonState) -> bool:
	return dragon.task != null and dragon.task.kind == "expedition"


## Câu giải thích vì sao rồng chưa đi được, rỗng nếu được.
static func dragon_block(dragon: DragonState, now: int) -> String:
	var key: String = PveRules.blocked_key(dragon, now)
	if not key.is_empty():
		return I18n.t(key)
	return I18n.t("ui.prep.reason.energy", {"n": str(MIN_ENERGY)}) if dragon.energy < MIN_ENERGY else ""


static func ready_dragons(state: IslandState, now: int) -> Array[DragonState]:
	var out: Array[DragonState] = []
	for dragon: DragonState in state.dragons:
		if dragon_block(dragon, now).is_empty():
			out.append(dragon)
	return out


## Rồng cấp cao đi trước vì chở nhiều và đánh khỏe; dò đường thì cử con cấp thấp nhất.
static func suggested(job: String, state: IslandState, now: int) -> PackedStringArray:
	var ready: Array[DragonState] = ready_dragons(state, now)
	ready.sort_custom(func(a: DragonState, b: DragonState) -> bool:
		return (a.level < b.level) == (job == SCOUT) if a.level != b.level else a.id < b.id)
	var out: PackedStringArray = []
	for dragon: DragonState in ready.slice(0, team_limit(job, state)):
		out.append(dragon.id)
	return out


static func preview_payload(poi: WorldCatalog.Poi, team: PackedStringArray, job: String) -> String:
	return "poi_id=%s&dragon_ids=%s&mission_type=%s" % [poi.id, ",".join(team), job]


## Có mỏ để khai thác hoặc nơi để dò, còn chỗ cho đoàn và có rồng đi được. Đánh tập không có gì nhận nên không nhắc.
static func is_waiting(state: IslandState, now: int) -> bool:
	return not suggested_place(state, now).is_empty() and not ready_dragons(state, now).is_empty()


## Nơi nên đi trước: mỏ đã biết gần nhất, rồi nơi chưa biết gần nhất. Rỗng nếu không có.
static func suggested_place(state: IslandState, now: int) -> String:
	if not is_open(state):
		return ""
	for wanted: String in [GATHER, SCOUT] as Array[String]:
		var best: String = ""
		var least: float = 0.0
		for poi: WorldCatalog.Poi in WorldCatalog.p2().pois:
			if job_at(poi, state) != wanted or not block(poi, state, now).is_empty():
				continue
			var tiles: float = WorldCatalog.p2().length(WorldCatalog.p2().path_to(poi.id))
			if best.is_empty() or tiles < least:
				best = poi.id
				least = tiles
		if not best.is_empty():
			return best
	return ""


## Một dòng kể chuyến vừa về.
static func result_text(flight: WorldState.Flight, state: IslandState) -> String:
	var poi: WorldCatalog.Poi = WorldCatalog.p2().poi(flight.poi_id)
	var place: String = name_of(poi, state)
	if not flight.resource.is_empty():
		if flight.cargo == 0:
			return I18n.t("ui.world.last_empty", {"place": place})
		return I18n.t("ui.world.last_cargo", {"place": place, "n": I18n.number(flight.cargo), "res": I18n.t("res." + flight.resource)})
	if not flight.arrived:
		return I18n.t("ui.world.last_scout_early")
	if not flight.stage_id.is_empty():
		return I18n.t("ui.world.last_win" if flight.won else "ui.world.last_loss", {"place": place})
	return I18n.t("ui.world.last_scout", {"place": place})
