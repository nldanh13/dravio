class_name ProgressRules
extends RefCounted
## Mốc Nhà chính kế tiếp (S54): còn thiếu gì và cấp đó mở ra gì. Chỉ kể điều kiện khách quan, không dự báo kinh tế.
## Tính năng máy chủ chưa bật thì không được hứa ở đây.

## Điểm trên quần đảo chưa có việc gì để làm.
const IDLE_PLACES: Array[String] = ["home_anchor", "community_resource", "meeting"]

## Nút trên đảo hiện ra từ cấp nào; màn PvE mở sớm hơn nút thì tính theo nút.
const DOORS: Dictionary[String, int] = {"bag": Hud.BAG_HQ, "mail": Hud.BAG_HQ, "pve": TodoRules.PVE_HQ, "codex": Hud.CODEX_HQ, "world": ExpeditionRules.HQ_MIN}

class Need extends RefCounted:
	var text: String
	var met: bool

	func _init(line: String, done: bool) -> void:
		text = line
		met = done

class Unlock extends RefCounted:
	## "building" kèm mã công trình; còn lại là mã ảnh nút trên HUD.
	var icon: String
	var target: String
	var text: String

	func _init(picture: String, line: String, id: String = "") -> void:
		icon = picture
		text = line
		target = id


## Cấp Nhà chính sắp lên, 0 khi đã cao nhất.
static func next_level(state: IslandState) -> int:
	var level: int = state.account.hq_level + 1
	return level if step(level) != null else 0


static func step(level: int) -> Catalog.BuildingLevel:
	return Catalog.p1().building(IslandState.HQ).level(level)


## Việc nâng Nhà chính đang chạy, null nếu chưa bắt đầu.
static func job(state: IslandState) -> JobState:
	var hall: BuildingState = state.building_of_type(IslandState.HQ)
	return state.construction_job(hall.id) if hall != null else null


static func needs(state: IslandState) -> Array[Need]:
	var out: Array[Need] = []
	var level: int = next_level(state)
	if level == 0:
		return out
	var enough: bool = true
	var cost: Dictionary[String, int] = step(level).cost
	for resource: String in cost:
		enough = enough and state.balance(resource) >= cost[resource]
	out.append(Need.new(I18n.t("ui.progress.cond.res_ok" if enough else "ui.progress.cond.res_short"), enough))
	out.append(Need.new(I18n.t("ui.progress.cond.builder", {"n": str(state.free_builders())}), state.free_builders() > 0))
	return out


## Những gì mở ra đúng lúc Nhà chính lên [param level], việc lớn đứng trước.
static func unlocks(level: int, state: IslandState) -> Array[Unlock]:
	var catalog: Catalog = Catalog.p1()
	var out: Array[Unlock] = []
	for def: Catalog.Building in catalog.buildings:
		var number: Dictionary[String, String] = {"name": I18n.name_of(def.name)}
		if not def.prebuilt and def.unlock_hq == level and BuildRules.is_open(def, state):
			out.append(Unlock.new("building", I18n.t("ui.progress.u.building", number), def.id))
		if def.second_hq == level:
			out.append(Unlock.new("building", I18n.t("ui.progress.u.second", number), def.id))
	for i: int in range(1, catalog.land_steps.size()):
		var land: Catalog.LandStep = catalog.land_steps[i]
		if land.hq == level:
			out.append(Unlock.new("world", I18n.t("ui.progress.u.expansion", {"n": str(land.grid)})))
	for stage: PveCatalog.Stage in PveCatalog.p1().stages:
		if maxi(stage.unlock_hq, TodoRules.PVE_HQ) == level:
			out.append(Unlock.new("pve", I18n.t("ui.progress.u.pve", {"name": stage.title()})))
	for id: String in DOORS:
		if DOORS[id] == level and (id != "world" or state.world.enabled):
			var bar: String = "main" if id == "pve" or id == "world" else "side"
			out.append(Unlock.new(id, I18n.t("ui.progress.u.door", {"name": I18n.t("ui.hud.%s.%s" % [bar, id])})))
	_later(out, level, state)
	var herd: int = HatchRules.owned_cap(level)
	if herd > HatchRules.owned_cap(level - 1):
		out.append(Unlock.new("dragons", I18n.t("ui.progress.u.owned", {"a": str(HatchRules.owned_cap(level - 1)), "b": str(herd)})))
	out.append(Unlock.new("build", I18n.t("ui.progress.u.level_cap", {"n": str(level)})))
	return out


## Các phần sau P1, mỗi phần chỉ kể khi máy chủ đang mở.
static func _later(out: Array[Unlock], level: int, state: IslandState) -> void:
	if state.research.enabled:
		_count(out, "codex", "ui.progress.u.research", ResearchCatalog.p2().techs.filter(func(tech: ResearchCatalog.Tech) -> bool:
			return tech.playable and tech.unlock_hq == level).size())
	if state.world.enabled:
		_count(out, "world", "ui.progress.u.places", WorldCatalog.p2().pois.filter(func(poi: WorldCatalog.Poi) -> bool:
			return poi.min_hq == level and not IDLE_PLACES.has(poi.type)).size())
		var before: int = ExpeditionRules.slots_at(level - 1)
		if ExpeditionRules.slots_at(level) > before:
			out.append(Unlock.new("world", I18n.t("ui.progress.u.slots", {"a": str(before), "b": str(ExpeditionRules.slots_at(level))})))
	if state.evolution_enabled and EvolutionRules.min_hq(1) == level:
		out.append(Unlock.new("dragons", I18n.t("ui.progress.u.evolution")))
	if state.second_forms_enabled and EvolutionRules.min_hq(2) == level:
		out.append(Unlock.new("dragons", I18n.t("ui.progress.u.evolution_two")))
	if state.third_forms_enabled and EvolutionRules.min_hq(3) == level:
		out.append(Unlock.new("dragons", I18n.t("ui.progress.u.evolution_three")))
	if LayoutRules.is_open(state) and Catalog.p1().layout_hq.has(level):
		out.append(Unlock.new("build", I18n.t("ui.progress.u.layout")))
	_count(out, "bag", "ui.progress.u.recipes", Catalog.p1().recipes.filter(func(recipe: Catalog.Recipe) -> bool:
		return recipe.min_hq == level and (state.forge_enabled or not recipe.forge)).size())
	if state.decor_enabled:
		_count(out, "build", "ui.progress.u.decor", Catalog.p1().decorations.filter(func(kind: Catalog.DecorKind) -> bool:
			return kind.hq == level).size())


static func _count(out: Array[Unlock], icon: String, key: String, count: int) -> void:
	if count > 0:
		out.append(Unlock.new(icon, I18n.t(key, {"n": str(count)})))
