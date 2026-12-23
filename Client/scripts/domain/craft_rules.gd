class_name CraftRules
extends RefCounted

const CONFIRM: String = "UI_craft_confirm"


## Số lần làm được với nguyên liệu và vàng đang có, chưa xét giới hạn mỗi lượt.
static func craftable(recipe: Catalog.Recipe, state: IslandState) -> int:
	var times: int = state.balance("gold") / recipe.gold if recipe.gold > 0 else 9999
	for id: String in recipe.inputs:
		times = mini(times, state.item_count(id) / recipe.inputs[id])
	return times


## Câu giải thích vì sao chưa làm được, rỗng nếu được.
static func block(recipe: Catalog.Recipe, state: IslandState) -> String:
	var station: BuildingState = state.building_of_type(recipe.station)
	if station == null or station.level < 1:
		return I18n.t("ui.craft.no_station")
	if state.account.hq_level < recipe.min_hq:
		return I18n.t("ui.craft.locked_hq", {"n": str(recipe.min_hq)})
	return I18n.t("ui.craft.missing") if craftable(recipe, state) < 1 else ""


static func max_quantity(recipe: Catalog.Recipe, state: IslandState) -> int:
	return clampi(craftable(recipe, state), 1, recipe.batch_max)


static func output_name(recipe: Catalog.Recipe) -> String:
	return I18n.name_of(Catalog.p1().gear(recipe.gear).name if not recipe.gear.is_empty() else Catalog.p1().item_name(recipe.item))


static func using_item(item_id: String) -> Catalog.Recipe:
	for recipe: Catalog.Recipe in Catalog.p1().recipes:
		if recipe.inputs.has(item_id):
			return recipe
	return null


static func payload(recipe: Catalog.Recipe, quantity: int) -> String:
	return "recipe_id=%s&quantity=%d&preview_id=local" % [recipe.id, quantity]
