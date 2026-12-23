class_name Catalog
extends RefCounted
## Bảng P1 chỉ đọc, sinh từ GameData bằng tools/generate-catalog.mjs. Máy chủ vẫn kiểm lại mọi điều kiện.

const PATH: String = "res://data/catalog.json"
## Cạnh lưới đảo. Vùng mở nằm giữa đảo; 32 ô ở Nhà chính 1–4.
const ISLAND_SIZE: int = 64
const UNLOCKED_GRID: int = 32

class BuildingLevel extends RefCounted:
	var min_hq: int = 1
	var cost: Dictionary[String, int] = {}
	var seconds: int = 0
	var rate: int = 0
	var capacity: int = 0

class Building extends RefCounted:
	var id: String = ""
	var name: Text2
	var footprint: int = 3
	var unlock_hq: int = 1
	var produces: String = ""
	var prebuilt: bool = false
	var first_build_free: bool = false
	var max_instances: int = 1
	var second_hq: int = 0
	var second_cost: Dictionary[String, int] = {}
	var levels: Array[BuildingLevel] = []

	func level(number: int) -> BuildingLevel:
		return levels[number - 1] if number >= 1 and number <= levels.size() else null

	func max_at(hq: int) -> int:
		return max_instances if second_hq == 0 or hq >= second_hq else 1

	func build_cost(existing: int) -> Dictionary[String, int]:
		if existing > 0:
			return second_cost
		var free: Dictionary[String, int] = {}
		return free if first_build_free else levels[0].cost

class Species extends RefCounted:
	var id: String = ""
	var name: Text2
	var element: String = ""
	var size: String = ""
	var color: Color = Color.WHITE
	var accent: Color = Color.WHITE

class Quest extends RefCounted:
	var id: String = ""
	var tab: String = "main"
	var event: String = ""
	var threshold: int = 1
	var previous: String = ""
	var name: Text2
	var rewards: Array[Reward] = []

class Stage extends RefCounted:
	var id: String = ""
	var name: Text2
	var unlock_hq: int = 1
	var previous: String = ""
	var level: int = 1

static var _instance: Catalog

var buildings: Array[Building] = []
var quests: Array[Quest] = []
var stages: Array[Stage] = []
var _species: Dictionary[String, Species] = {}
var _items: Dictionary[String, Text2] = {}


static func p1() -> Catalog:
	if _instance == null:
		_instance = Catalog.new()
	return _instance


func _init() -> void:
	var source: JSON = load(PATH)
	var root: Dictionary = source.data
	for row: Dictionary in root["buildings"]:
		buildings.append(_read_building(row))
	for row: Dictionary in root["species"]:
		var species: Species = Species.new()
		species.id = str(row["id"])
		species.name = _name(row)
		species.element = str(row["element"])
		species.size = str(row["size"])
		var colors: Array = row["colors"]
		species.color = Color(str(colors[0]))
		species.accent = Color(str(colors[1]))
		_species[species.id] = species
	for row: Dictionary in root["items"]:
		_items[str(row["id"])] = _name(row)
	for row: Dictionary in root["quests"]:
		var quest: Quest = Quest.new()
		quest.id = str(row["id"])
		quest.tab = str(row["tab"])
		quest.event = str(row["event"])
		quest.threshold = _int(row["threshold"])
		quest.previous = str(row["previous"])
		quest.name = _name(row)
		quest.rewards = _rewards(row["reward"])
		quests.append(quest)
	for row: Dictionary in root["stages"]:
		var stage: Stage = Stage.new()
		stage.id = str(row["id"])
		stage.name = _name(row)
		stage.unlock_hq = _int(row["unlock_hq"])
		stage.previous = str(row["previous"])
		stage.level = _int(row["level"])
		stages.append(stage)


func building(type_id: String) -> Building:
	for item: Building in buildings:
		if item.id == type_id:
			return item
	return null


func species(id: String) -> Species:
	return _species.get(id)


func item_name(id: String) -> Text2:
	return _items.get(id, Text2.new(id))


static func _read_building(row: Dictionary) -> Building:
	var b: Building = Building.new()
	b.id = str(row["id"])
	b.name = _name(row)
	b.footprint = _int(row["footprint"])
	b.unlock_hq = _int(row["unlock_hq"])
	b.produces = str(row["produces"])
	b.prebuilt = row["prebuilt"] == true
	b.first_build_free = row["first_build_free"] == true
	b.max_instances = _int(row["max_instances"])
	b.second_hq = _int(row["second_hq"])
	b.second_cost = _amounts(row["second_cost"])
	for entry: Dictionary in row["levels"]:
		var level: BuildingLevel = BuildingLevel.new()
		level.min_hq = _int(entry["min_hq"])
		level.cost = _amounts(entry["cost"])
		level.seconds = _int(entry["seconds"])
		level.rate = _int(entry["rate"])
		level.capacity = _int(entry["capacity"])
		b.levels.append(level)
	return b


static func _rewards(source: Dictionary) -> Array[Reward]:
	var out: Array[Reward] = []
	var resources: Dictionary[String, int] = _amounts(source["resources"])
	for id: String in resources:
		out.append(_reward(Reward.Kind.RESOURCE, id, resources[id]))
	var items: Dictionary[String, int] = _amounts(source["items"])
	for id: String in items:
		out.append(_reward(Reward.Kind.ITEM, id, items[id]))
	if not str(source["egg"]).is_empty():
		out.append(_reward(Reward.Kind.EGG, str(source["egg"]), 1))
	return out


static func _reward(kind: Reward.Kind, id: String, qty: int) -> Reward:
	var reward: Reward = Reward.new()
	reward.kind = kind
	reward.id = id
	reward.qty = qty
	return reward


static func _name(row: Dictionary) -> Text2:
	var pair: Array = row["name"]
	return Text2.new(str(pair[0]), str(pair[1]))


static func _amounts(source: Dictionary) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	for key: String in source:
		out[key] = _int(source[key])
	return out


## JSON của Godot trả số dạng float.
static func _int(value: float) -> int:
	return int(value)
