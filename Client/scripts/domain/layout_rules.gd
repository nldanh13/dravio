class_name LayoutRules
extends RefCounted
## Bố cục đảo (D03.21–26): tối đa năm cách xếp cho cùng một đảo, đổi miễn phí, cách nhau một ngày.
## Bố cục đang dùng chính là hòn đảo; các bố cục khác chỉ là bản vẽ, máy chủ xếp lại khi đổi.

const SAVE: String = "layout.save"
const ACTIVATE: String = "layout.activate"
const EDIT: String = "layout.edit"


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


## Phần đất một công trình chiếm trong bản vẽ khi góc của nó ở [param cell].
static func area(building: BuildingState, cell: Vector2i) -> Rect2i:
	return Rect2i(cell, Vector2i.ONE * Catalog.p1().building(building.type_id).footprint)


## Dời được tới đó trong bản vẽ không. Chỉ công trình, đá, cây và mép đất cản; đường và trang trí thì nhường chỗ.
static func can_put(known: Plan, building: BuildingState, cell: Vector2i, state: IslandState) -> bool:
	return _is_clear(known, area(building, cell), state, building.id)


static func _is_clear(known: Plan, wanted: Rect2i, state: IslandState, moving: String = "") -> bool:
	if not LandRules.area(state).encloses(wanted) or ObstacleRules.covers(state, wanted):
		return false
	for other: BuildingState in state.buildings:
		if other.id != moving and known.buildings.has(other.id) and wanted.intersects(area(other, known.buildings[other.id])):
			return false
	return true


## Công trình đứng ở [param cell] trong bản vẽ; chạm trượt một ô vẫn tính. Null nếu không có.
static func building_at(known: Plan, cell: Vector2i, state: IslandState) -> BuildingState:
	for slack: int in [0, 1] as Array[int]:
		for building: BuildingState in state.buildings:
			if known.buildings.has(building.id) and area(building, known.buildings[building.id]).grow(slack).has_point(cell):
				return building
	return null


## Ô góc của món trang trí phủ lên [param cell], hoặc (-1, -1).
static func decor_at(known: Plan, cell: Vector2i) -> Vector2i:
	for at: Vector2i in known.decor:
		if _decor_area(known.decor[at], at).has_point(cell):
			return at
	return Vector2i(-1, -1)


static func _decor_area(type_id: String, cell: Vector2i) -> Rect2i:
	return Rect2i(cell, Vector2i.ONE * Catalog.p1().decoration(type_id).size)


static func can_decorate(known: Plan, type_id: String, cell: Vector2i, state: IslandState) -> bool:
	var wanted: Rect2i = _decor_area(type_id, cell)
	if decor_left(known, type_id, state) <= 0 or not _is_clear(known, wanted, state) or known.roads.keys().any(wanted.has_point):
		return false
	return not known.decor.keys().any(func(at: Vector2i) -> bool: return wanted.intersects(_decor_area(known.decor[at], at)))


## Số món cùng loại người chơi có mà bản vẽ chưa dùng.
static func decor_left(known: Plan, type_id: String, state: IslandState) -> int:
	var owned: int = state.decor_kept.get(type_id, 0)
	for item: Decoration in state.decor.values():
		if item.type_id == type_id:
			owned += 1
	return owned - known.decor.values().count(type_id)


static func roads_left(known: Plan, state: IslandState) -> int:
	return RoadRules.tiles(state).size() + state.roads_kept - known.roads.size()


## Những ô của một nét vẽ thật sự đổi được: bắt đầu trên đường thì xóa, bắt đầu trên đất thì lát tới khi hết đường.
static func road_cells(known: Plan, stroke: Array[Vector2i], state: IslandState) -> Array[Vector2i]:
	var lifting: bool = known.roads.has(stroke[0])
	var out: Array[Vector2i] = []
	for cell: Vector2i in stroke:
		var fits: bool = known.roads.has(cell) if lifting else out.size() < roads_left(known, state) and not known.roads.has(cell) and \
			_is_clear(known, Rect2i(cell, Vector2i.ONE), state) and decor_at(known, cell).x < 0
		if fits and out.size() < RoadRules.MAX_CELLS:
			out.append(cell)
	return out


static func road_payload(cells: Array[Vector2i], on: bool) -> String:
	return "road=%s&on=%d" % [RoadRules.payload(cells), 1 if on else 0]


## [param type_id] rỗng là gỡ món đang ở ô góc đó.
static func decor_payload(type_id: String, cell: Vector2i) -> String:
	return "decor=%s&x=%d&y=%d" % [type_id, cell.x, cell.y]


static func edit_payload(building_id: String, cell: Vector2i) -> String:
	return "building=%s&x=%d&y=%d" % [building_id, cell.x, cell.y]


## Công trình xây sau khi lưu bố cục này; đổi sang thì chúng tự đứng vào chỗ trống.
static func newer(slot: int, state: IslandState) -> int:
	var known: Plan = plan(slot, state)
	var out: int = 0
	for building: BuildingState in state.buildings:
		if not known.buildings.has(building.id):
			out += 1
	return out
