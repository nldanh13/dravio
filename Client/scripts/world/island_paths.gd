class_name IslandPaths
extends RefCounted
## Lưới đi lại của rồng trên đảo: vòng qua công trình, chướng ngại và trang trí, thích đi trên đường đã lát.
## Chỉ để nhìn; máy chủ không biết rồng đứng ở đâu.

const ROAD_WEIGHT: float = 0.35
## Hai con rồng ở cách nhau ít nhất chừng này.
const HOME_ROOM: float = 2.1

var _grid: AStarGrid2D = AStarGrid2D.new()
var _land: Rect2i
var _solid: Dictionary[Vector2i, bool] = {}
var _roads: Dictionary[Vector2i, int] = {}
var _footprints: Dictionary[String, Rect2i] = {}


func _init() -> void:
	_grid.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_ONLY_IF_NO_OBSTACLES
	_grid.default_compute_heuristic = AStarGrid2D.HEURISTIC_OCTILE


## Trả về true khi có gì đổi chỗ, để rồng tính lại đường.
func refresh(state: IslandState) -> bool:
	var land: Rect2i = LandRules.area(state)
	var solid: Dictionary[Vector2i, bool] = {}
	_footprints.clear()
	for building: BuildingState in state.buildings:
		var def: Catalog.Building = Catalog.p1().building(building.type_id)
		_footprints[building.id] = Rect2i(building.x, building.y, def.footprint if def != null else 3, def.footprint if def != null else 3)
		_fill(solid, _footprints[building.id])
	for id: String in state.wild:
		var wild: ObstacleState = state.wild[id]
		_fill(solid, Rect2i(wild.cell, Vector2i.ONE * Catalog.p1().obstacle(wild.type_id).size))
	for id: String in state.decor:
		_fill(solid, DecorRules.area(state.decor[id]))
	var tree: Vector2i = JourneyRules.tree_cell(state)
	if tree.x >= 0:
		solid[tree] = true
	var roads: Dictionary[Vector2i, int] = RoadRules.tiles(state)
	if land == _land and solid == _solid and roads == _roads:
		return false
	_land = land
	_solid = solid
	_roads = roads
	_grid.region = land
	_grid.update()
	_grid.fill_solid_region(land, false)
	_grid.fill_weight_scale_region(land, 1.0)
	for cell: Vector2i in solid:
		if land.has_point(cell):
			_grid.set_point_solid(cell)
	for cell: Vector2i in roads:
		if land.has_point(cell):
			_grid.set_point_weight_scale(cell, ROAD_WEIGHT)
	return true


static func cell_of(place: Vector3) -> Vector2i:
	return Vector2i(floori(place.x), floori(-place.z))


func is_free(cell: Vector2i) -> bool:
	return _land.has_point(cell) and not _solid.has(cell)


## Các điểm phải đi qua, không kể chỗ đang đứng. Rỗng khi không có đường.
func route(from: Vector3, to: Vector3) -> PackedVector3Array:
	var out: PackedVector3Array = []
	var start: Vector2i = cell_of(from)
	var goal: Vector2i = cell_of(to)
	if start == goal:
		return PackedVector3Array([to])
	if not _land.has_point(start) or not is_free(goal):
		return out
	var cells: Array[Vector2i] = _grid.get_id_path(start, goal)
	for i: int in range(1, cells.size() - 1):
		# Bỏ các ô nằm giữa một đoạn thẳng.
		if cells[i] - cells[i - 1] != cells[i + 1] - cells[i]:
			out.append(RoadView.middle(cells[i]))
	if not cells.is_empty():
		out.append(to)
	return out


## Chỗ đứng làm việc thứ [param order] quanh công trình, phía camera trước. Vector3.INF nếu quanh đó kín hết.
func post(building_id: String, order: int) -> Vector3:
	if not _footprints.has(building_id):
		return Vector3.INF
	var area: Rect2i = _footprints[building_id]
	var ring: Array[Vector2i] = []
	for x: int in range(area.position.x - 1, area.end.x + 1):
		for y: int in range(area.position.y - 1, area.end.y + 1):
			if not area.has_point(Vector2i(x, y)) and is_free(Vector2i(x, y)):
				ring.append(Vector2i(x, y))
	if ring.is_empty():
		return Vector3.INF
	# Camera nhìn từ góc x nhỏ, y nhỏ; đứng giữa cạnh trước để không khuất và không che biển tên.
	var front: Vector2 = Vector2(area.position) + Vector2(area.size.x * 0.3, -1)
	ring.sort_custom(func(a: Vector2i, b: Vector2i) -> bool:
		var da: float = front.distance_squared_to(Vector2(a))
		var db: float = front.distance_squared_to(Vector2(b))
		return da < db if da != db else a < b)
	return RoadView.middle(ring[mini(order * 2, ring.size() - 1)])


## Chỗ ở cho [param count] con rồng mới quanh Tổ rồng, cách nhau và cách [param taken]. Tám chỗ đầu là hai hàng
## bên trái tổ để không khuất sau Nhà chính; đàn đông hơn thì tỏa ra các ô trống gần tổ nhất.
func homes(nest: Vector2i, taken: Array[Vector3], count: int) -> Array[Vector3]:
	var out: Array[Vector3] = []
	var spots: Array[Vector3] = []
	for i: int in 8:
		spots.append(Vector3(nest.x - 1.6 - (i / 2) * 2.2, 0, -(nest.y + 1.8 - (i % 2) * 2.4)))
	var middle: Vector3 = spots[0]
	var rest: Array[Vector3] = []
	for x: int in range(_land.position.x, _land.end.x):
		for y: int in range(_land.position.y, _land.end.y):
			rest.append(RoadView.middle(Vector2i(x, y)))
	rest.sort_custom(func(a: Vector3, b: Vector3) -> bool: return a.distance_squared_to(middle) < b.distance_squared_to(middle))
	spots.append_array(rest)
	var full: Array[Vector3] = taken.duplicate()
	for spot: Vector3 in spots:
		if out.size() == count:
			break
		if is_free(cell_of(spot)) and not full.any(func(other: Vector3) -> bool: return other.distance_squared_to(spot) < HOME_ROOM * HOME_ROOM):
			out.append(spot)
			full.append(spot)
	# Đảo kín chỗ thì đứng chung với con đầu tiên.
	while out.size() < count:
		out.append(middle)
	return out


## Hướng quay mặt vào giữa công trình.
func facing(building_id: String, from: Vector3) -> float:
	var area: Rect2i = _footprints[building_id]
	var way: Vector3 = Vector3(area.position.x + area.size.x / 2.0, 0, -(area.position.y + area.size.y / 2.0)) - from
	return atan2(way.x, way.z)


static func _fill(solid: Dictionary[Vector2i, bool], area: Rect2i) -> void:
	for x: int in range(area.position.x, area.end.x):
		for y: int in range(area.position.y, area.end.y):
			solid[Vector2i(x, y)] = true
