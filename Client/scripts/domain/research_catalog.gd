class_name ResearchCatalog
extends RefCounted
## Cây nghiên cứu của Học viện (D12), chỉ đọc, sinh từ GameData bằng tools/generate-catalog.mjs.

const PATH: String = "res://data/research.json"
const ACADEMY: String = "BLD_009"
const BRANCHES: Array[String] = ["economy", "dragon", "combat", "exploration"]
const ERAS: int = 5

class Effect extends RefCounted:
	var stat: String = ""
	## Tổng cộng dồn ở từng cấp.
	var values: PackedInt32Array = []
	## Trần của cả nhóm chỉ số, 0 nếu không có.
	var cap: int = 0

class Level extends RefCounted:
	var cost: Dictionary[String, int] = {}
	var seconds: int = 0

class Tech extends RefCounted:
	var id: String = ""
	var branch: String = ""
	var era: int = 1
	var unlock_hq: int = 1
	## Máy chủ đã áp dụng tác dụng của nút này và mọi nút đứng trước nó.
	var playable: bool = false
	var prerequisites: Dictionary[String, int] = {}
	var effects: Array[Effect] = []
	var levels: Array[Level] = []

static var _instance: ResearchCatalog

var techs: Array[Tech] = []
var _by_id: Dictionary[String, Tech] = {}


static func p2() -> ResearchCatalog:
	if _instance == null:
		_instance = ResearchCatalog.new()
	return _instance


func _init() -> void:
	for row: Dictionary in _source()["nodes"]:
		var tech: Tech = Tech.new()
		tech.id = str(row["id"])
		tech.branch = str(row["branch"])
		tech.era = Catalog.to_int(row["era"])
		tech.unlock_hq = Catalog.to_int(row["unlock_hq"])
		tech.playable = row["playable"] == true
		tech.prerequisites = Catalog.amounts(row["prerequisites"])
		for entry: Dictionary in row["effects"]:
			var effect: Effect = Effect.new()
			effect.stat = str(entry["stat"])
			effect.values = PackedInt32Array(entry["values"] as Array)
			effect.cap = Catalog.to_int(entry["cap"])
			tech.effects.append(effect)
		for entry: Dictionary in row["levels"]:
			var level: Level = Level.new()
			level.cost = Catalog.amounts(entry["cost"])
			level.seconds = Catalog.to_int(entry["seconds"])
			tech.levels.append(level)
		techs.append(tech)
		_by_id[tech.id] = tech


func tech(id: String) -> Tech:
	return _by_id.get(id)


## Các nút của một nhánh trong một thời đại, theo thứ tự của GameData.
func of(branch: String, era: int) -> Array[Tech]:
	var out: Array[Tech] = []
	for item: Tech in techs:
		if item.branch == branch and item.era == era:
			out.append(item)
	return out


## Dòng công trình Học viện, cùng dạng với catalog.json.
static func academy_row() -> Dictionary:
	return _source()["academy"]


static func _source() -> Dictionary:
	var file: JSON = load(PATH)
	return file.data
