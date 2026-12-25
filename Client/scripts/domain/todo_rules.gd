class_name TodoRules
extends RefCounted
## Việc làm được ngay trên đảo, theo thứ tự đáng làm (S21). Sinh từ ảnh chụp đảo, không hỏi máy chủ.

enum Kind { STORM, BATTLE, HARVEST, FEED, HATCH_READY, EVOLVED, QUEST, STORY, SCROLL, ACHIEVEMENT, JOURNEY, BUILDER, RESEARCH, HATCH, PVE, EXPEDITION, MAIL }

const HARVEST_ALL: String = "UI_island_harvest_all"
const FEED_ALL: String = "UI_island_feed_all"
## Rồng dưới mức no này thì làm việc kém, nên được nhắc.
const HUNGRY: int = 25
const PVE_HQ: int = 3

## Một dòng việc. Mỗi loại nhiều nhất một dòng.
class Item extends RefCounted:
	var kind: Kind
	var count: int = 0
	## Mã công trình đáng nâng của dòng thợ rảnh, hoặc mã ải của dòng PvE.
	var target: String = ""
	## Tên những thứ dòng này nói tới, rỗng nếu tên việc đã đủ rõ.
	var detail: String = ""

	func _init(p_kind: Kind, p_count: int, p_target: String = "", p_detail: String = "") -> void:
		kind = p_kind
		count = p_count
		target = p_target
		detail = p_detail

	## Việc có thứ đang chờ lấy hoặc rồng đang đói. Chỉ những việc này lên huy hiệu.
	func is_urgent() -> bool:
		return kind <= Kind.ACHIEVEMENT


static func items(state: IslandState, now: int) -> Array[Item]:
	var out: Array[Item] = []
	if not state.account.tutorial_done:
		return out
	if CoreRules.phase(state, now) == CoreRules.Phase.STORM:
		_add(out, Kind.STORM, 1)
	var battle: BattleRecord = BattleWatch.pending(state, now)
	if battle != null:
		_add(out, Kind.BATTLE, 1, "", I18n.t("ui.arena." + battle.outcome.stage_id))
	var full: PackedStringArray = []
	for building: BuildingState in state.buildings:
		if is_full(building, now):
			full.append(_name(building))
	_add(out, Kind.HARVEST, full.size(), "", _list(full))
	var hungry: PackedStringArray = []
	for dragon: DragonState in state.dragons:
		if dragon.satiety < HUNGRY and not ExpeditionRules.is_away(dragon):
			hungry.append(dragon.display_name(I18n.locale))
	_add(out, Kind.FEED, hungry.size(), "", _list(hungry))
	_add(out, Kind.HATCH_READY, HatchRules.ready_count(state, now))
	var evolved: Array[EvolutionRules.Running] = EvolutionRules.finished(state, now)
	if not evolved.is_empty():
		_add(out, Kind.EVOLVED, evolved.size(), evolved[0].dragon, state.dragon(evolved[0].dragon).display_name(I18n.locale))
	_add(out, Kind.QUEST, QuestRules.claimable_count(state))
	_add(out, Kind.SCROLL, ScrollRules.waiting_count(state))
	_add(out, Kind.ACHIEVEMENT, AchievementRules.waiting_count(state))
	# Bước hành trình đã nói cùng một việc thì không nhắc lại ở dòng riêng.
	var step: Catalog.JourneyStep = JourneyRules.current(state)
	var goal: String = step.event if step != null else ""
	if step != null:
		_add(out, Kind.JOURNEY, 1, "", JourneyRules.detail(step, state))
	var upgrade: BuildingState = cheapest_upgrade(state)
	if upgrade != null and JourneyRules.BUILDINGS.get(goal, "") != upgrade.type_id:
		_add(out, Kind.BUILDER, 1, upgrade.id)
	if ResearchRules.is_waiting(state):
		_add(out, Kind.RESEARCH, 1)
	if goal != JourneyRules.SECOND_EGG and HatchRules.start_block(state).is_empty():
		_add(out, Kind.HATCH, state.eggs.size())
	var stage: PveCatalog.Stage = open_stage(state, now)
	if stage != null:
		_add(out, Kind.PVE, stage.number, stage.id, I18n.t("ui.arena." + stage.id))
	if ExpeditionRules.is_waiting(state, now):
		_add(out, Kind.EXPEDITION, 1, ExpeditionRules.suggested_place(state, now))
	_add(out, Kind.MAIL, MailRules.unclaimed_count(state, now))
	return out


static func urgent_count(list: Array[Item]) -> int:
	var count: int = 0
	for item: Item in list:
		if item.is_urgent():
			count += 1
	return count


## Đệm đạt nửa sức chứa trở lên, cùng mốc với bong bóng thu hoạch trên đảo.
static func is_full(building: BuildingState, now: int) -> bool:
	return building.is_producer() and building.buffer_at(now) * 2 >= building.buffer_cap


## Công trình nâng được ngay, rẻ nhất tính theo vàng.
static func cheapest_upgrade(state: IslandState) -> BuildingState:
	var best: BuildingState = null
	var least: int = 0
	for building: BuildingState in state.buildings:
		if not BuildRules.upgrade_error(building, state).is_empty():
			continue
		var gold: int = Catalog.p1().building(building.type_id).level(building.level + 1).cost.get("gold", 0)
		if best == null or gold < least:
			best = building
			least = gold
	return best


## Ải mới chưa thắng, khi có ít nhất một rồng ra trận được.
static func open_stage(state: IslandState, now: int) -> PveCatalog.Stage:
	if state.account.hq_level < PVE_HQ:
		return null
	var stage: PveCatalog.Stage = PveRules.next_stage(state)
	if state.pve.first_wins.has(stage.id):
		return null
	for dragon: DragonState in state.dragons:
		if PveRules.blocked_key(dragon, now).is_empty():
			return stage
	return null


## Lúc gần nhất có việc mới: đệm đầy một nửa hoặc một việc chạy xong. 0 nếu không có gì đang chạy.
static func next_at(state: IslandState, now: int) -> int:
	var next: int = 0
	for building: BuildingState in state.buildings:
		var at: int = building.reaches_at((building.buffer_cap + 1) / 2, now)
		if at > now and (next == 0 or at < next):
			next = at
	for job: JobState in state.jobs:
		if job.end_at > now and not job.is_paused() and (next == 0 or job.end_at < next):
			next = job.end_at
	var clearing: int = JourneyRules.clearing_until(state)
	if clearing > now and (next == 0 or clearing < next):
		next = clearing
	for slot: ResearchState.Slot in state.research.used_slots:
		if slot.end_at > now and (next == 0 or slot.end_at < next):
			next = slot.end_at
	if state.evolution != null and state.evolution.end_at > now and (next == 0 or state.evolution.end_at < next):
		next = state.evolution.end_at
	for flight: WorldState.Flight in state.world.missions:
		if flight.home_at > now and (next == 0 or flight.home_at < next):
			next = flight.home_at
	return next


static func title(item: Item, state: IslandState) -> String:
	var n: String = str(item.count)
	match item.kind:
		Kind.STORM: return I18n.t("ui.todo.storm")
		Kind.BATTLE: return I18n.t("ui.todo.battle")
		Kind.HARVEST: return I18n.t("ui.todo.harvest", {"n": n})
		Kind.FEED: return I18n.t("ui.todo.feed", {"n": n})
		Kind.HATCH_READY: return I18n.t("ui.todo.claim.incubate")
		Kind.EVOLVED: return I18n.t("ui.todo.evolve")
		Kind.QUEST: return I18n.t("ui.campaign.quests", {"n": n})
		Kind.STORY: return I18n.t("ui.todo.story")
		Kind.SCROLL: return I18n.t("ui.todo.scroll", {"n": n})
		Kind.ACHIEVEMENT: return I18n.t("ui.todo.achievement", {"n": n})
		Kind.JOURNEY: return JourneyRules.title(JourneyRules.current(state))
		Kind.BUILDER: return I18n.t("ui.todo.builder", {"building": _name(state.building(item.target))})
		Kind.RESEARCH: return I18n.t("ui.todo.research")
		Kind.HATCH: return I18n.t("ui.todo.hatch", {"n": n})
		Kind.EXPEDITION: return I18n.t("ui.todo.expedition")
		Kind.PVE: return I18n.t("ui.campaign.battle", {"n": n})
	return I18n.t("ui.todo.mail", {"n": n})


static func _add(out: Array[Item], kind: Kind, count: int, target: String = "", detail: String = "") -> void:
	if count > 0:
		out.append(Item.new(kind, count, target, detail))


static func _name(building: BuildingState) -> String:
	var def: Catalog.Building = Catalog.p1().building(building.type_id)
	return I18n.name_of(def.name) if def != null else ""


## Ba tên đầu; phần còn lại đã nằm trong con số của dòng.
static func _list(names: PackedStringArray) -> String:
	return ", ".join(names.slice(0, 3)) + ("…" if names.size() > 3 else "")
