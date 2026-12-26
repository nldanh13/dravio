class_name IslandPaths
extends RefCounted
## Lưới đi lại của rồng trên đảo: vòng qua công trình, chướng ngại và trang trí, thích đi trên đường đã lát.
## Chỉ để nhìn; máy chủ không biết rồng đứng ở đâu.

const ROAD_WEIGHT: float = 0.35
const HOME_ROOM: float = 2.0
const EDGE: float = 0.05

var _grid: AStarGrid2D = AStarGrid2D.new()
var _land: Rect2i
var _solid: Dictionary[Vector2i, bool] = {}
var _roads: Dictionary[Vector2i, int] = {}
var _footprints: Dictionary[String, Rect2i] = {}


func _init() -> void:
	_grid.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_ONLY_IF_NO_OBSTACLES
	_grid.default_compute_heuristic = AStarGrid2D.HEURISTIC_OCTILE
	_grid.default_estimate_heuristic = AStarGrid2D.HEURISTIC_OCTILE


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
	# A* ước tính theo bước có giá 1. Lấy ô đường rẻ nhất làm đơn vị để
	# không đánh giá quá cao lối đi vòng, giữ nguyên tỉ lệ giữa đường và đất.
	_grid.fill_weight_scale_region(land, 1.0 / ROAD_WEIGHT)
	for cell: Vector2i in solid:
		if land.has_point(cell):
			_grid.set_point_solid(cell)
	for cell: Vector2i in roads:
		if land.has_point(cell):
			_grid.set_point_weight_scale(cell, 1.0)
	return true


static func cell_of(place: Vector3) -> Vector2i:
	return Vector2i(floori(place.x), floori(-place.z))


## Ô thuộc phần đảo đã mở, dù có vật đứng trên đó hay không.
func has_cell(cell: Vector2i) -> bool:
	return _land.has_point(cell)


func is_free(cell: Vector2i) -> bool:
	return _land.has_point(cell) and not _solid.has(cell)


## Hai hàng bên trái tổ để không khuất sau Nhà chính. Sau mười chỗ đầu, tìm quanh
## các chỗ này bằng home_near thay vì kéo hàng dài ra tận bờ biển.
static func home_slot(nest: Vector2i, index: int) -> Vector3:
	var column := (index / 2) % 5
	return Vector3(nest.x - 1.6 - column * 2.2, 0, -(nest.y + 1.8 - (index % 2) * 2.4))


## Hai hàng cạnh tổ không nằm đúng tâm ô như chỗ dự phòng. Đo từ vị trí thật của cả hai.
func _home_rank(spot: Vector3, occupied: Array[Vector3], inside: Rect2i) -> int:
	var cell := cell_of(spot)
	var close := false
	for other: Vector3 in occupied:
		if spot.distance_squared_to(other) < HOME_ROOM * HOME_ROOM:
			if cell == cell_of(other):
				return 3
			close = true
	if close:
		return 2
	# Tránh hàng cây ven bờ và mái nhà che mặt rồng khi vẫn còn đất rộng.
	if not inside.has_point(cell):
		return 1
	for area: Rect2i in _footprints.values():
		if area.grow(1).has_point(cell):
			return 1
	return 0


## Tổ ở sát mép đảo hoặc có nhà mới chắn chỗ cũ. Ưu tiên chừa một ô giữa hai rồng.
func home_near(wanted: Vector3, occupied: Array[Vector3]) -> Vector3:
	var origin := cell_of(wanted)
	var inside := _land.grow(-1)
	if is_free(origin) and _home_rank(wanted, occupied, inside) == 0:
		return wanted
	var center := origin.clamp(inside.position, inside.end - Vector2i.ONE)
	var best := wanted
	var best_rank: int = 4
	var nearest: float = INF
	# Mở dần từng vòng quanh điểm dự kiến, dừng ở vòng đầu đủ chỗ.
	for radius: int in maxi(_land.size.x, _land.size.y):
		for dx: int in range(-radius, radius + 1):
			# Hai cạnh bên lấy cả cột, những cột giữa chỉ lấy đầu và cuối.
			var step: int = 1 if absi(dx) == radius else radius * 2
			for dy: int in range(-radius, radius + 1, step):
				var cell := center + Vector2i(dx, dy)
				if not is_free(cell):
					continue
				var spot := RoadView.middle(cell)
				var rank := _home_rank(spot, occupied, inside)
				var distance := spot.distance_squared_to(wanted)
				if rank < best_rank or (rank == best_rank and distance < nearest):
					best = spot
					best_rank = rank
					nearest = distance
		if best_rank == 0:
			break
	return best


## Cử chỉ ngắn đi theo đoạn thẳng, không đi vòng như route(). Chỉ xét các ô giữa hai đầu.
func clear_segment(from: Vector3, to: Vector3) -> bool:
	var start: Vector2i = cell_of(from)
	var end: Vector2i = cell_of(to)
	if not is_free(start) or not is_free(end):
		return false
	for x: int in range(mini(start.x, end.x), maxi(start.x, end.x) + 1):
		for y: int in range(mini(start.y, end.y), maxi(start.y, end.y) + 1):
			var cell: Vector2i = Vector2i(x, y)
			if not _solid.has(cell):
				continue
			var block: AABB = AABB(RoadView.middle(cell) - Vector3.ONE * 0.5, Vector3.ONE)
			if block.intersects_segment(from, to) != null:
				return false
	return true


## Các điểm phải đi qua, không kể chỗ đang đứng. Rỗng khi không có đường.
func route(from: Vector3, to: Vector3) -> PackedVector3Array:
	var out: PackedVector3Array = []
	var start: Vector2i = cell_of(from)
	var goal: Vector2i = cell_of(to)
	if not _land.has_point(start) or not is_free(goal):
		return out
	if start == goal:
		return PackedVector3Array([to])
	var cells: Array[Vector2i] = _grid.get_id_path(start, goal)
	for i: int in range(1, cells.size() - 1):
		# Bỏ các ô nằm giữa một đoạn thẳng.
		if cells[i] - cells[i - 1] != cells[i + 1] - cells[i]:
			out.append(RoadView.middle(cells[i]))
	if not cells.is_empty():
		out.append(to)
	return out


## Thủ lĩnh có thể dùng lối còn lại nếu vị trí ưu tiên đã hết. Rồng làm việc
## cần chỗ riêng ([param distinct]), nên trả Vector3.INF khi hết ô.
func post(building_id: String, order: int, distinct: bool = false) -> Vector3:
	if order < 0 or not _footprints.has(building_id):
		return Vector3.INF
	var area: Rect2i = _footprints[building_id]
	var ring: Array[Vector2i] = []
	for x: int in range(area.position.x - 1, area.end.x + 1):
		for y: int in range(area.position.y - 1, area.end.y + 1):
			if not area.has_point(Vector2i(x, y)) and is_free(Vector2i(x, y)):
				ring.append(Vector2i(x, y))
	if ring.is_empty() or (distinct and order >= ring.size()):
		return Vector3.INF
	order = mini(order, ring.size() - 1)
	# Camera nhìn từ góc x nhỏ, y nhỏ; đứng giữa cạnh trước để không khuất và không che biển tên.
	var front: Vector2 = Vector2(area.position) + Vector2(area.size.x * 0.3, -1)
	ring.sort_custom(func(a: Vector2i, b: Vector2i) -> bool:
		var da: float = front.distance_squared_to(Vector2(a))
		var db: float = front.distance_squared_to(Vector2(b))
		return da < db if da != db else a < b)
	# Đứng cách ô trước (0, 2, 4…), sau đó lấp các khoảng trống (1, 3, 5…).
	var spaced: int = (ring.size() + 1) / 2
	var index: int = order * 2 if order < spaced else (order - spaced) * 2 + 1
	return RoadView.middle(ring[index])


func has_building(id: String) -> bool:
	return _footprints.has(id)


## Điểm trước mặt công trình, phía quay về camera, cách góc nền [param away] mét.
func before(id: String, away: float) -> Vector3:
	var area: Rect2i = _footprints[id]
	var middle: Vector3 = Vector3(area.position.x + area.size.x / 2.0, 0, -(area.position.y + area.size.y / 2.0))
	return middle + Vector3.BACK.rotated(Vector3.UP, deg_to_rad(IslandCamera.YAW)) * (area.size.x / sqrt(2.0) + away)


## Chỗ thợ thứ [param order] gõ búa: ngay mép nền ở hai cạnh quay về camera, nên nhà san sát vẫn thấy thợ.
func workplace(building_id: String, order: int) -> Vector3:
	if not _footprints.has(building_id):
		return Vector3.INF
	var area: Rect2i = _footprints[building_id]
	var along: float = [0.3, 0.35, 0.75, 0.8, 0.52][order % 5]
	var side: float = area.size.x * along
	var spot: Vector2 = Vector2(side, EDGE) if order % 2 == 0 else Vector2(EDGE, side)
	return Vector3(area.position.x + spot.x, 0, -(area.position.y + spot.y))


## Hướng quay mặt vào giữa công trình.
func facing(building_id: String, from: Vector3) -> float:
	var area: Rect2i = _footprints[building_id]
	var way: Vector3 = Vector3(area.position.x + area.size.x / 2.0, 0, -(area.position.y + area.size.y / 2.0)) - from
	return atan2(way.x, way.z)


static func _fill(solid: Dictionary[Vector2i, bool], area: Rect2i) -> void:
	for x: int in range(area.position.x, area.end.x):
		for y: int in range(area.position.y, area.end.y):
			solid[Vector2i(x, y)] = true
