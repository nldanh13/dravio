class_name ResearchRules
extends RefCounted
## Luật nghiên cứu để hiển thị trước (D12). Máy chủ kiểm lại mọi điều kiện và chốt giá, thời gian.

const START: String = "research.start"
const QUEUE: String = "research.queue"
const CANCEL: String = "research.cancel"
const UNQUEUE: String = "research.unqueue"
const FINISH: String = "research.finish"
const SLOT_LIMIT: int = 2
## Nhà chính tối thiểu của từng thời đại.
const ERA_HQ: Array[int] = [1, 5, 10, 18, 25]

enum Status { DONE, RUNNING, QUEUED, READY, LOCKED, LATER }

## Việc làm được với một nút ngay lúc này.
class Plan extends RefCounted:
	## Cấp sẽ nghiên cứu; 0 nếu nút đã xong hết.
	var level: int = 0
	var slot: int = 0
	## true: ô đang bận nên chỉ đặt trước được.
	var queue: bool = false
	## Lý do chưa làm được, rỗng nếu được.
	var block: String = ""


static func academy_level(state: IslandState) -> int:
	var academy: BuildingState = state.building_of_type(ResearchCatalog.ACADEMY)
	return academy.level if academy != null else 0


static func name_of(id: String) -> String:
	return I18n.t("ui.research.name." + id)


## Tổng một chỉ số từ mọi nút đã xong, trong trần của nhóm.
static func total(stat: String, state: IslandState) -> int:
	var sum: int = 0
	var cap: int = 0
	for id: String in state.research.levels:
		var tech: ResearchCatalog.Tech = ResearchCatalog.p2().tech(id)
		var level: int = state.research.levels[id]
		if tech == null or level < 1:
			continue
		for effect: ResearchCatalog.Effect in tech.effects:
			if effect.stat == stat:
				sum += effect.values[level - 1]
				cap = maxi(cap, effect.cap)
	return mini(sum, cap) if cap > 0 else sum


static func build_seconds(seconds: int, state: IslandState) -> int:
	var speed: int = total("build_speed", state)
	return seconds if speed == 0 else (seconds * 100 + 99 + speed) / (100 + speed)


## Trứng đã vào ổ giữ nguyên giờ nở lúc bắt đầu.
static func hatch_seconds(seconds: int, state: IslandState) -> int:
	var speed: int = total("hatch_speed", state) + SpecRules.value_of(IslandState.NEST, "hatch_speed_pct", state)
	return seconds if speed == 0 else (seconds * 100 + 99 + speed) / (100 + speed)


## Nút có tác dụng trên máy chủ này. Nghiên cứu thám hiểm vô ích khi bản đồ còn đóng.
static func is_open(tech: ResearchCatalog.Tech, state: IslandState) -> bool:
	if not tech.playable:
		return false
	for effect: ResearchCatalog.Effect in tech.effects:
		if (effect.stat == "gather_speed" or effect.stat == ExpeditionRules.SCAN or effect.stat.begins_with("expedition_")) and not state.world.enabled:
			return false
		if GeneRules.UNLOCKS.has(effect.stat) and not state.genome_enabled:
			return false
		if effect.stat == EvolutionRules.QUEUE_SLOTS and not state.evolution_enabled:
			return false
	return true


static func slots(state: IslandState) -> Array[ResearchState.Slot]:
	var out: Array[ResearchState.Slot] = state.research.used_slots.duplicate()
	while out.size() < mini(SLOT_LIMIT, 1 + total("research_slots", state)):
		out.append(ResearchState.Slot.new())
	return out


## Thời đại của đảo, 1–5.
static func era(state: IslandState) -> int:
	var out: int = 1
	while out < ERA_HQ.size() and state.account.hq_level >= ERA_HQ[out]:
		out += 1
	return out


## Từng khoản bớt thời gian, chưa tính trần chung 70% (S70 §4): khóa câu chữ và phần trăm.
static func cuts(tech: ResearchCatalog.Tech, state: IslandState, at: int) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {
		"ui.research.cut.academy": mini(30, 2 * maxi(0, academy_level(state) - 1)),
		"ui.research.cut.era": 50 if tech.era < era(state) else 0,
		"ui.research.cut.spec": SpecRules.value_of(ResearchCatalog.ACADEMY, "research_duration_reduction_pct", state),
		"ui.research.cut.event": EventRules.cut(state, at),
	}
	for key: String in out.keys():
		if out[key] == 0:
			out.erase(key)
	return out


## Phần trăm thời gian được giảm nhờ cấp và chuyên môn của Học viện, nút thuộc thời đại cũ hơn, và sự kiện lúc bắt đầu [param at].
static func time_cut(tech: ResearchCatalog.Tech, state: IslandState, at: int) -> int:
	var sum: int = 0
	for part: int in cuts(tech, state, at).values():
		sum += part
	return mini(70, sum)


static func seconds(tech: ResearchCatalog.Tech, level: int, state: IslandState, at: int) -> int:
	return (tech.levels[level - 1].seconds * (100 - time_cut(tech, state, at)) + 5999) / 6000 * 60


static func status(tech: ResearchCatalog.Tech, state: IslandState) -> Status:
	for slot: ResearchState.Slot in state.research.used_slots:
		if slot.tech_id == tech.id:
			return Status.RUNNING
		if slot.queued_id == tech.id:
			return Status.QUEUED
	if not is_open(tech, state):
		return Status.LATER
	var plan: Plan = plan_for(tech, state)
	if plan.level == 0:
		return Status.DONE
	return Status.READY if plan.block.is_empty() else Status.LOCKED


## Ô trống thì bắt đầu ngay, ô bận thì đặt trước ở ô chưa có việc đặt trước.
static func plan_for(tech: ResearchCatalog.Tech, state: IslandState) -> Plan:
	var plan: Plan = Plan.new()
	plan.level = state.research.level_of(tech.id) + 1
	if not is_open(tech, state):
		# Đã xong từ trước rồi máy chủ mới tắt tính năng của nó.
		if plan.level > tech.levels.size():
			plan.level = 0
		plan.block = I18n.t("ui.research.needs_map" if tech.playable else "ui.research.later_note")
		return plan
	var list: Array[ResearchState.Slot] = slots(state)
	var chosen: int = -1
	for i: int in list.size():
		if list[i].is_idle():
			chosen = i
			break
	if chosen < 0:
		plan.queue = true
		for i: int in list.size():
			if list[i].queued_id.is_empty() and (chosen < 0 or _leads_to(list[i], tech)):
				chosen = i
	var before: ResearchState.Slot = list[chosen] if chosen >= 0 and plan.queue else null
	for slot: ResearchState.Slot in list:
		if slot.queued_id == tech.id or slot.tech_id == tech.id and slot != before:
			plan.block = I18n.t("ui.research.busy")
	if before != null and before.tech_id == tech.id:
		plan.level = before.level + 1
	if plan.level > tech.levels.size():
		plan.level = 0
		return plan
	plan.slot = maxi(0, chosen)
	if plan.block.is_empty():
		plan.block = _missing(tech, before, state)
	if plan.block.is_empty() and chosen < 0:
		plan.block = I18n.t("ui.research.slot_full")
	return plan


## Điều kiện tiên quyết đã đủ chưa, tính cả cấp sẽ xong ngay trước nút này trong cùng ô.
static func knows(id: String, level: int, before: ResearchState.Slot, state: IslandState) -> bool:
	return state.research.level_of(id) >= level or before != null and before.tech_id == id and before.level >= level


## Lúc cấp này bắt đầu: ngay bây giờ, hoặc khi việc đứng trước trong ô xong.
static func starts_at(plan: Plan, state: IslandState, now: int) -> int:
	return maxi(now, slots(state)[plan.slot].end_at) if plan.queue else now


static func can_pay(tech: ResearchCatalog.Tech, level: int, state: IslandState) -> bool:
	var cost: Dictionary[String, int] = tech.levels[level - 1].cost
	for id: String in cost:
		if state.balance(id) < cost[id]:
			return false
	return true


static func payload(tech: ResearchCatalog.Tech, plan: Plan) -> String:
	return "slot=%d&tech=%s&level=%d" % [plan.slot, tech.id, plan.level]


## Hủy cấp đang chạy hoàn một nửa, làm tròn xuống.
static func refund(slot: ResearchState.Slot) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	var cost: Dictionary[String, int] = ResearchCatalog.p2().tech(slot.tech_id).levels[slot.level - 1].cost
	for id: String in cost:
		out[id] = cost[id] / 2
	return out


## Học viện đang rảnh và có ít nhất một nút nghiên cứu được ngay.
static func is_waiting(state: IslandState) -> bool:
	if not state.research.enabled or academy_level(state) < 1:
		return false
	for tech: ResearchCatalog.Tech in ResearchCatalog.p2().techs:
		if not is_open(tech, state):
			continue
		var plan: Plan = plan_for(tech, state)
		if plan.level > 0 and plan.block.is_empty() and not plan.queue and can_pay(tech, plan.level, state):
			return true
	return false


## Nút vừa lên cấp giữa hai lần đồng bộ.
static func finished(before: IslandState, after: IslandState) -> PackedStringArray:
	var out: PackedStringArray = []
	for id: String in after.research.levels:
		if after.research.levels[id] > before.research.level_of(id):
			out.append(id)
	return out


static func effect_text(stat: String, value: int) -> String:
	match stat:
		"production_buffer": return I18n.t("ui.research.hours", {"n": str(value / 3600)})
		"hatch_slots", "build_queue_slots", "research_slots", GeneRules.LEVEL, EvolutionRules.QUEUE_SLOTS: return "+%d" % value
		ExpeditionRules.SCAN: return I18n.t("ui.research.tiles", {"n": str(value)})
		"building_specialization", "formation_practice", "ruins_tier_2", "ruins_tier_3", "ruins_tier_4", GeneRules.ALL, GeneRules.FORECAST, GeneRules.FULL: return I18n.t("ui.research.unlocks" if value > 0 else "ui.research.locked")
		"hunger_decay": return "−%d%%" % value if value > 0 else "0%"
		_: return "+%d%%" % value


static func _leads_to(slot: ResearchState.Slot, tech: ResearchCatalog.Tech) -> bool:
	return slot.tech_id == tech.id or tech.prerequisites.has(slot.tech_id)


static func _missing(tech: ResearchCatalog.Tech, before: ResearchState.Slot, state: IslandState) -> String:
	if academy_level(state) < 1:
		return I18n.t("ui.research.needs_academy")
	if state.account.hq_level < tech.unlock_hq:
		return I18n.t("ui.reason.hq", {"n": str(tech.unlock_hq)})
	for id: String in tech.prerequisites:
		if not knows(id, tech.prerequisites[id], before, state):
			return I18n.t("ui.research.needs", {"name": name_of(id), "n": str(tech.prerequisites[id])})
	return ""


## Nút đầu tiên còn cho thêm [param stat] mà chưa nghiên cứu hết; null nếu không còn hoặc nghiên cứu đang tắt.
static func next_giving(stat: String, state: IslandState) -> ResearchCatalog.Tech:
	if not state.research.enabled:
		return null
	for tech: ResearchCatalog.Tech in ResearchCatalog.p2().techs:
		if tech.playable and state.research.level_of(tech.id) < tech.levels.size() and tech.effects.any(func(effect: ResearchCatalog.Effect) -> bool: return effect.stat == stat):
			return tech
	return null
