class_name CraftRules
extends RefCounted

const CONFIRM: String = "UI_craft_confirm"


static func _visible(recipe: Catalog.Recipe, state: IslandState) -> bool:
	return not recipe.forge or state.forge_enabled


## Số lần làm được với nguyên liệu và vàng đang có, chưa xét giới hạn mỗi lượt.
static func craftable(recipe: Catalog.Recipe, state: IslandState) -> int:
	var times: int = state.balance("gold") / recipe.gold if recipe.gold > 0 else 9999
	for id: String in recipe.inputs:
		times = mini(times, state.item_count(id) / recipe.inputs[id])
	return times


## Câu giải thích vì sao chưa làm được, rỗng nếu được.
static func block(recipe: Catalog.Recipe, state: IslandState) -> String:
	if not _visible(recipe, state):
		return I18n.error_text("FEATURE_LOCKED")
	var station: BuildingState = state.building_of_type(recipe.station)
	if station == null or station.level < 1:
		return I18n.t("ui.craft.no_station")
	if state.account.hq_level < recipe.min_hq:
		return I18n.t("ui.craft.locked_hq", {"n": str(recipe.min_hq)})
	if recipe.blueprint and not ForgeRules.has_blueprint(state):
		return I18n.t("ui.craft.locked_blueprint")
	return I18n.t("ui.craft.missing") if craftable(recipe, state) < 1 else ""


## Làm được đứng trước, rồi thiếu nguyên liệu, cuối cùng là chưa mở. Trong nhóm giữ thứ tự dữ liệu.
static func ordered(state: IslandState) -> Array[Catalog.Recipe]:
	var ready: Array[Catalog.Recipe] = []
	var short: Array[Catalog.Recipe] = []
	var locked: Array[Catalog.Recipe] = []
	for recipe: Catalog.Recipe in Catalog.p1().recipes:
		if not _visible(recipe, state):
			continue
		if block(recipe, state).is_empty():
			ready.append(recipe)
		elif is_open(recipe, state):
			short.append(recipe)
		else:
			locked.append(recipe)
	ready.append_array(short)
	ready.append_array(locked)
	return ready


## Đã có trạm, đủ cấp Nhà chính và bản vẽ, chưa xét nguyên liệu.
static func is_open(recipe: Catalog.Recipe, state: IslandState) -> bool:
	if not _visible(recipe, state):
		return false
	var station: BuildingState = state.building_of_type(recipe.station)
	return station != null and station.level >= 1 and state.account.hq_level >= recipe.min_hq and (not recipe.blueprint or ForgeRules.has_blueprint(state))


static func max_quantity(recipe: Catalog.Recipe, state: IslandState) -> int:
	return clampi(craftable(recipe, state), 1, recipe.batch_max)


static func output_name(recipe: Catalog.Recipe) -> String:
	return I18n.name_of(Catalog.p1().gear(recipe.gear).name if not recipe.gear.is_empty() else Catalog.p1().item_name(recipe.item))


static func using_item(item_id: String, state: IslandState) -> Catalog.Recipe:
	for recipe: Catalog.Recipe in Catalog.p1().recipes:
		if recipe.inputs.has(item_id) and _visible(recipe, state):
			return recipe
	return null


static func payload(recipe: Catalog.Recipe, quantity: int) -> String:
	return "recipe_id=%s&quantity=%d&preview_id=local" % [recipe.id, quantity]
