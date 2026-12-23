class_name PveCatalog
extends RefCounted
## Ải, kẻ địch, khắc chế và tên kỹ năng P1, chỉ để hiển thị. Sinh bằng tools/generate-catalog.mjs; máy chủ tự kiểm lại.

const PATH: String = "res://data/pve.json"

class Enemy extends RefCounted:
	var id: String = ""
	var element: String = ""
	var boss: bool = false

	func title() -> String:
		return I18n.t("ui.arena." + id)

class Foe extends RefCounted:
	var enemy: Enemy
	var level: int = 1

class Stage extends RefCounted:
	var id: String = ""
	var number: int = 1
	var unlock_hq: int = 1
	var previous: String = ""
	var level: int = 1
	var team: int = 1
	var foes: Array[Foe] = []
	var first_win: Array[Reward] = []
	var repeat_win: Array[Reward] = []
	var boss_phases: int = 0
	var environment: String = "forest"
	var timeout: int = 0

	func title() -> String:
		return "%d. %s" % [number, I18n.t("ui.arena." + id)]

	## Trùm, hoặc kẻ cấp cao nhất khi không có trùm.
	func main_enemy() -> Enemy:
		var best: Foe = foes[0]
		for foe: Foe in foes:
			if foe.enemy.boss:
				return foe.enemy
			if foe.level > best.level:
				best = foe
		return best.enemy

static var _instance: PveCatalog

var stages: Array[Stage] = []
var _enemies: Dictionary[String, Enemy] = {}
var _factors: Dictionary[String, float] = {}
var _skills: Dictionary[String, Text2] = {}


static func p1() -> PveCatalog:
	if _instance == null:
		_instance = PveCatalog.new()
	return _instance


func _init() -> void:
	var source: JSON = load(PATH)
	var root: Dictionary = source.data
	for row: Dictionary in root["enemies"]:
		var enemy: Enemy = Enemy.new()
		enemy.id = str(row["id"])
		enemy.element = str(row["element"])
		enemy.boss = row["boss"] == true
		_enemies[enemy.id] = enemy
	for row: Dictionary in root["stages"]:
		stages.append(_read_stage(row))
	var matchups: Dictionary = root["matchups"]
	for attacker: String in matchups:
		var row: Dictionary = matchups[attacker]
		for defender: String in row:
			_factors[attacker + ">" + defender] = row[defender]
	var skills: Dictionary = root["skills"]
	for id: String in skills:
		var pair: Array = skills[id]
		_skills[id] = Text2.new(str(pair[0]), str(pair[1]))


func stage(id: String) -> Stage:
	for item: Stage in stages:
		if item.id == id:
			return item
	return null


func stage_after(id: String) -> Stage:
	for item: Stage in stages:
		if item.previous == id:
			return item
	return null


func enemy(id: String) -> Enemy:
	return _enemies.get(id)


## Hệ số sát thương nguyên tố; 1 là ngang nhau.
func factor(attacker: String, defender: String) -> float:
	return _factors.get(attacker + ">" + defender, 1.0)


## Tên kỹ năng, hoặc null với đòn đánh thường.
func skill_name(id: String) -> Text2:
	return _skills.get(id)


func _read_stage(row: Dictionary) -> Stage:
	var out: Stage = Stage.new()
	out.id = str(row["id"])
	out.number = out.id.get_slice("_", 1).to_int()
	out.unlock_hq = int(str(row["unlock_hq"]))
	out.previous = str(row["previous"])
	out.level = int(str(row["level"]))
	out.team = int(str(row["team"]))
	out.first_win = Catalog.read_rewards(row["first_win"])
	out.repeat_win = Catalog.read_rewards(row["repeat_win"])
	out.boss_phases = int(str(row["boss_phases"]))
	out.environment = str(row["environment"])
	out.timeout = int(str(row["timeout"]))
	for entry: Dictionary in row["foes"]:
		var foe: Foe = Foe.new()
		foe.enemy = _enemies[str(entry["id"])]
		foe.level = int(str(entry["level"]))
		out.foes.append(foe)
	return out
