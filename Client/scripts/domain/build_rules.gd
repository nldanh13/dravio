class_name BuildRules
extends RefCounted
## Điều kiện xây và nâng để hiển thị trước. Trả khóa lỗi `error.*`, rỗng nếu được. Máy chủ quyết định cuối cùng.

const BUILD: String = "UI_building_build"
const UPGRADE: String = "UI_building_upgrade"
const COLLECT: String = "UI_building_collect"


static func build_error(def: Catalog.Building, state: IslandState) -> String:
	if not is_open(def, state):
		return "FEATURE_LOCKED"
	var hq: int = state.account.hq_level
	var owned: int = state.count_of_type(def.id)
	if hq < def.unlock_hq or (owned >= def.max_at(hq) and owned < def.max_instances):
		return "HQ_LOCKED"
	if def.prebuilt or owned >= def.max_instances:
		return "MAX_OWNED"
	return _affordable(def.build_cost(owned), state)


## Học viện chỉ xây được khi máy chủ mở nghiên cứu.
static func is_open(def: Catalog.Building, state: IslandState) -> bool:
	return def.id != ResearchCatalog.ACADEMY or state.research.enabled


static func upgrade_error(building: BuildingState, state: IslandState) -> String:
	var def: Catalog.Building = Catalog.p1().building(building.type_id)
	var next: Catalog.BuildingLevel = def.level(building.level + 1) if def != null else null
	if next == null:
		return "MAX_LEVEL"
	if state.account.hq_level < next.min_hq:
		return "HQ_LOCKED"
	if state.construction_job(building.id) != null:
		return "BUSY"
	return _affordable(next.cost, state)


static func build_payload(def: Catalog.Building, cell: Vector2i) -> String:
	return "type=%s&x=%d&y=%d&rot=0" % [def.id, cell.x, cell.y]


static func can_place(def: Catalog.Building, cell: Vector2i, state: IslandState) -> bool:
	var low: int = (Catalog.ISLAND_SIZE - Catalog.UNLOCKED_GRID) / 2
	var area: Rect2i = Rect2i(cell, Vector2i.ONE * def.footprint)
	if not Rect2i(low, low, Catalog.UNLOCKED_GRID, Catalog.UNLOCKED_GRID).encloses(area):
		return false
	for other: BuildingState in state.buildings:
		var other_def: Catalog.Building = Catalog.p1().building(other.type_id)
		var size: int = other_def.footprint if other_def != null else 3
		if area.intersects(Rect2i(other.x, other.y, size, size)):
			return false
	return true


## Ô trống gần [param around] nhất, tìm theo vòng vuông nở dần; (-1, -1) nếu hết chỗ.
static func nearest_free(def: Catalog.Building, around: Vector2i, state: IslandState) -> Vector2i:
	for radius: int in Catalog.UNLOCKED_GRID:
		for dy: int in range(-radius, radius + 1):
			for dx: int in range(-radius, radius + 1):
				if maxi(absi(dx), absi(dy)) == radius and can_place(def, around + Vector2i(dx, dy), state):
					return around + Vector2i(dx, dy)
	return Vector2i(-1, -1)


static func _affordable(cost: Dictionary[String, int], state: IslandState) -> String:
	if state.free_builders() < 1:
		return "NO_BUILDER"
	for resource: String in cost:
		if state.balance(resource) < cost[resource]:
			return "INSUFFICIENT"
	return ""
