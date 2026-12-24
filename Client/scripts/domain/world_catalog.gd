class_name WorldCatalog
extends RefCounted
## Quần đảo P2 (D15, S72): điểm và tuyến, chỉ đọc, sinh từ GameData bằng tools/generate-catalog.mjs.

const PATH: String = "res://data/world.json"
const HOME: String = "POI_019"
## Ô của lưới; mỗi vùng cảnh rộng tám ô.
const WIDTH: int = 32
const AREA_WIDTH: int = 8
## Loại lọc của nơi có quái canh; các mỏ lọc theo mã tài nguyên.
const GUARDED: String = "guarded"

class Poi extends RefCounted:
	var id: String = ""
	## resource, home_anchor, npc, ruin, scout, community_resource hoặc meeting.
	var type: String = ""
	var resource: String = ""
	var tier: int = 0
	var cell: Vector2i = Vector2i.ZERO
	var min_hq: int = 1
	var stock: int = 0

	func area() -> int:
		return cell.x / AREA_WIDTH

	func filter() -> String:
		return resource if not resource.is_empty() else GUARDED if type == "npc" or type == "ruin" else ""

class Route extends RefCounted:
	var from: String = ""
	var to: String = ""
	var tiles: float = 0.0
	var sea: bool = true

## Một cấp di tích, mở bằng nghiên cứu. Cấp 1 là trận tập sẵn có của nơi đó.
class Ruin extends RefCounted:
	var tier: int = 1
	var tech_id: String = ""
	var stat: String = ""
	var stage_id: String = ""
	var gold: int = 0

static var _instance: WorldCatalog

var pois: Array[Poi] = []
var routes: Array[Route] = []
var ruin_poi: String = ""
var ruins: Array[Ruin] = []
var _by_id: Dictionary[String, Poi] = {}


static func p2() -> WorldCatalog:
	if _instance == null:
		_instance = WorldCatalog.new()
	return _instance


func _init() -> void:
	var file: JSON = load(PATH)
	for row: Dictionary in file.data["pois"]:
		var poi: Poi = Poi.new()
		poi.id = str(row["id"])
		poi.type = str(row["type"])
		poi.resource = str(row["resource"])
		poi.tier = Catalog.to_int(row["tier"])
		poi.cell = Vector2i(Catalog.to_int(row["x"]), Catalog.to_int(row["y"]))
		poi.min_hq = Catalog.to_int(row["min_hq"])
		poi.stock = Catalog.to_int(row["stock"])
		pois.append(poi)
		_by_id[poi.id] = poi
	ruin_poi = str(file.data["ruins"]["poi"])
	for row: Dictionary in file.data["ruins"]["tiers"]:
		var ruin: Ruin = Ruin.new()
		ruin.tier = Catalog.to_int(row["tier"])
		ruin.tech_id = str(row["tech"])
		ruin.stat = str(row["stat"])
		ruin.stage_id = str(row["stage"])
		ruin.gold = Catalog.to_int(row["gold"])
		ruins.append(ruin)
	for row: Dictionary in file.data["routes"]:
		var route: Route = Route.new()
		route.from = str(row["from"])
		route.to = str(row["to"])
		route.tiles = str(row["tiles"]).to_float()
		route.sea = row["sea"] == true
		routes.append(route)


func poi(id: String) -> Poi:
	return _by_id.get(id)


func tiles_between(from: String, to: String) -> float:
	for route: Route in routes:
		if (route.from == from and route.to == to) or (route.from == to and route.to == from):
			return route.tiles
	return 0.0


func is_sea(from: String, to: String) -> bool:
	return routes.any(func(route: Route) -> bool: return route.sea and ((route.from == from and route.to == to) or (route.from == to and route.to == from)))


func length(path: PackedStringArray) -> float:
	var sum: float = 0.0
	for i: int in range(1, path.size()):
		sum += tiles_between(path[i - 1], path[i])
	return sum


## Đường ngắn nhất từ bến tới [param id], cùng cách chọn với máy chủ.
func path_to(id: String) -> PackedStringArray:
	var open: PackedStringArray = [HOME]
	var distance: Dictionary[String, float] = {HOME: 0.0}
	var parent: Dictionary[String, String] = {}
	while not open.is_empty():
		var best: int = 0
		for i: int in open.size():
			if distance[open[i]] < distance[open[best]]:
				best = i
		var here: String = open[best]
		open.remove_at(best)
		if here == id:
			var path: PackedStringArray = [here]
			while parent.has(here):
				here = parent[here]
				path.append(here)
			path.reverse()
			return path
		for route: Route in routes:
			var next: String = route.to if route.from == here else route.from if route.to == here else ""
			if next.is_empty() or (distance.has(next) and distance[here] + route.tiles >= distance[next]):
				continue
			parent[next] = here
			distance[next] = distance[here] + route.tiles
			if not open.has(next):
				open.append(next)
	return []
