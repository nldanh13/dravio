class_name LayoutRules
extends RefCounted
## Bố cục đảo (D03.21–26): tối đa năm cách xếp cho cùng một đảo, đổi miễn phí, cách nhau một ngày.
## Bố cục đang dùng chính là hòn đảo; các bố cục khác chỉ là bản vẽ, máy chủ xếp lại khi đổi.

const SAVE: String = "layout.save"
const ACTIVATE: String = "layout.activate"


## Vị trí mọi thứ lúc bố cục được lưu.
class Plan extends RefCounted:
	var buildings: Dictionary[String, Vector2i] = {}
	var roads: Dictionary[Vector2i, int] = {}
	## Ô góc và loại của từng món trang trí.
	var decor: Dictionary[Vector2i, String] = {}


static func is_open(state: IslandState) -> bool:
	return state.layouts_enabled and RoadRules.is_open(state)


static func count() -> int:
	return Catalog.p1().layout_hq.size()


static func unlock_hq(slot: int) -> int:
	return Catalog.p1().layout_hq[slot - 1]


static func is_unlocked(slot: int, state: IslandState) -> bool:
	return state.account.hq_level >= unlock_hq(slot)


## Lúc được đổi tiếp; 0 nếu đổi được ngay.
static func ready_at(state: IslandState, now: int) -> int:
	var at: int = state.layout_switched_at + Catalog.p1().layout_cooldown
	return at if state.layout_switched_at > 0 and at > now else 0


## Bản vẽ của một ô; ô đang dùng thì vẽ theo đảo hiện tại. Null nếu ô còn trống.
static func plan(slot: int, state: IslandState) -> Plan:
	if slot != state.layout_active:
		return state.layout_plans.get(slot)
	var out: Plan = Plan.new()
	for building: BuildingState in state.buildings:
		out.buildings[building.id] = Vector2i(building.x, building.y)
	out.roads = RoadRules.tiles(state)
	for item: Decoration in state.decor.values():
		out.decor[item.cell] = item.type_id
	return out


## Công trình xây sau khi lưu bố cục này; đổi sang thì chúng tự đứng vào chỗ trống.
static func newer(slot: int, state: IslandState) -> int:
	var known: Plan = plan(slot, state)
	var out: int = 0
	for building: BuildingState in state.buildings:
		if not known.buildings.has(building.id):
			out += 1
	return out
