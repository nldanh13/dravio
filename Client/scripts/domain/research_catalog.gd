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

## Một trong hai hướng chuyên môn của một loại công trình.
class Specialization extends RefCounted:
	var id: String = ""
	var type_id: String = ""
	var effect: String = ""
	## Giá trị ở thời đại II–III và từ thời đại IV.
	var values: PackedInt32Array = []

static var _instance: ResearchCatalog

var techs: Array[Tech] = []
var specializations: Array[Specialization] = []
var second_tier_era: int = 4
var change_cost_percent: int = 0
## Theo thời đại I–V.
var change_seconds: PackedInt32Array = []
var free_finish: PackedInt32Array = []
## Cuối tuần nghiên cứu: phần trăm thời gian được bớt và độ dài, giây.
var weekend_cut: int = 0
var weekend_seconds: int = 0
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
	for row: Dictionary in _source()["specializations"]:
		var item: Specialization = Specialization.new()
		item.id = str(row["id"])
		item.type_id = str(row["type"])
		item.effect = str(row["effect"])
		item.values = PackedInt32Array(row["values"] as Array)
		specializations.append(item)
	var change: Dictionary = _source()["specialization_change"]
	second_tier_era = Catalog.to_int(change["second_tier_era"])
	change_cost_percent = Catalog.to_int(change["cost_percent"])
	change_seconds = PackedInt32Array(change["seconds"] as Array)
	free_finish = PackedInt32Array(_source()["free_finish"] as Array)
	var weekend: Dictionary = _source()["weekend"]
	weekend_cut = Catalog.to_int(weekend["cut"])
	weekend_seconds = Catalog.to_int(weekend["seconds"])


func specialization(id: String) -> Specialization:
	for item: Specialization in specializations:
		if item.id == id:
			return item
	return null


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
