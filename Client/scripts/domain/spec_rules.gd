class_name SpecRules
extends RefCounted
## Chuyên môn công trình (D04.31–33) và ngưỡng xong miễn phí (D04-Detail §3.1) để hiển thị trước. Máy chủ quyết định cuối cùng.

const CHOOSE: String = "building.specialize"
const CANCEL: String = "building.specialize_cancel"
const FINISH: String = "building.finish_free"


## Các lựa chọn của một loại công trình; rỗng nếu loại này không có chuyên môn.
static func options(type_id: String) -> Array[ResearchCatalog.Specialization]:
	return ResearchCatalog.p2().specializations.filter(func(item: ResearchCatalog.Specialization) -> bool: return item.type_id == type_id)


static func is_open(building: BuildingState, state: IslandState) -> bool:
	return state.research.enabled and state.account.tutorial_done and building.level > 0 and \
		ResearchRules.total("building_specialization", state) > 0 and not options(building.type_id).is_empty()


static func current(building_id: String, state: IslandState) -> String:
	return state.specs[building_id].id if state.specs.has(building_id) else ""


## Bậc hiệu ứng đang mở: 0, hoặc 1 từ thời đại IV.
static func tier(state: IslandState) -> int:
	return 1 if ResearchRules.era(state) >= ResearchCatalog.p2().second_tier_era else 0


static func second_tier_hq() -> int:
	return ResearchRules.ERA_HQ[ResearchCatalog.p2().second_tier_era - 1]


static func value(building_id: String, effect: String, state: IslandState) -> int:
	var item: ResearchCatalog.Specialization = ResearchCatalog.p2().specialization(current(building_id, state))
	return item.values[tier(state)] if item != null and item.effect == effect else 0


## Như [method value], cho loại công trình chỉ có một trên đảo.
static func value_of(type_id: String, effect: String, state: IslandState) -> int:
	var building: BuildingState = state.building_of_type(type_id) if not state.specs.is_empty() else null
	return value(building.id, effect, state) if building != null else 0


## Lần chọn đầu miễn phí nên trả về rỗng.
static func price(building: BuildingState, state: IslandState) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	if current(building.id, state).is_empty():
		return out
	var levels: Array[Catalog.BuildingLevel] = Catalog.p1().building(building.type_id).levels
	var cost: Dictionary[String, int] = levels[mini(building.level, levels.size() - 1)].cost
	for resource: String in cost:
		out[resource] = (cost[resource] * ResearchCatalog.p2().change_cost_percent + 99) / 100
	return out


static func change_seconds(state: IslandState) -> int:
	return ResearchCatalog.p2().change_seconds[ResearchRules.era(state) - 1]


static func can_pay(building: BuildingState, state: IslandState) -> bool:
	var cost: Dictionary[String, int] = price(building, state)
	for resource: String in cost:
		if state.balance(resource) < cost[resource]:
			return false
	return true


static func name_of(id: String) -> String:
	return I18n.t("ui.spec.name." + id.get_slice("_", 2))


static func effect_text(item: ResearchCatalog.Specialization, level: int) -> String:
	return I18n.t("ui.spec.effect." + item.effect, {"n": str(item.values[level])})


## Con số của công trình này trước và sau khi chọn, rỗng nếu không có số để so.
static func outcome(building: BuildingState, item: ResearchCatalog.Specialization, state: IslandState) -> String:
	var gain: int = item.values[tier(state)]
	match item.effect:
		"production_pct":
			var def: Catalog.Building = Catalog.p1().building(building.type_id)
			var base: int = roundi(def.level(building.level).rate)
			var bonus: int = ResearchRules.total(def.produces + "_production", state)
			return _change(I18n.number(base * (100 + bonus) / 100), I18n.number(base * (100 + mini(100, bonus + gain)) / 100), "ui.spec.unit.hour")
		"buffer_hours":
			var level: Catalog.BuildingLevel = Catalog.p1().building(building.type_id).level(building.level)
			var hours: int = ResearchRules.total("production_buffer", state) / 3600
			return _change(I18n.number(_buffer(level, hours)), I18n.number(_buffer(level, hours + gain)), "ui.spec.unit.buffer")
		"egg_storage_add":
			var cap: int = HatchRules.egg_base(state)
			return _change(str(cap), str(mini(int(Catalog.p1().rules["egg_max"]), cap + gain)), "ui.spec.unit.eggs")
		"research_free_finish_minutes":
			var minutes: int = free_seconds(state) / 60
			return _change(str(minutes), str(minutes + gain), "ui.spec.unit.minutes")
	return ""


## Việc xây còn chừng này giây trở xuống thì xong miễn phí.
static func free_seconds(state: IslandState) -> int:
	return ResearchCatalog.p2().free_finish[ResearchRules.era(state) - 1]


static func free_research_seconds(state: IslandState) -> int:
	return free_seconds(state) + 60 * value_of(ResearchCatalog.ACADEMY, "research_free_finish_minutes", state)


## Công trình vừa đổi xong chuyên môn giữa hai lần đồng bộ.
static func finished(before: IslandState, after: IslandState) -> String:
	for id: String in after.specs:
		if before.specs.has(id) and before.specs[id].next_id == after.specs[id].id and before.specs[id].id != after.specs[id].id:
			return after.specs[id].id
	return ""


static func _buffer(level: Catalog.BuildingLevel, hours: int) -> int:
	return maxi(level.capacity, mini(level.capacity + int(level.rate) * hours, int(level.rate) * 24))


static func _change(before: String, after: String, unit_key: String) -> String:
	return I18n.t(unit_key, {"a": before, "b": after})
