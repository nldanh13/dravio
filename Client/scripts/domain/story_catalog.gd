class_name StoryCatalog
extends RefCounted
## Hành trình đảo (S27): năm chương, mỗi chương năm nhiệm vụ. Chỉ đọc, sinh từ GameData bằng tools/generate-catalog.mjs.

const PATH: String = "res://data/story.json"

class Chapter extends RefCounted:
	var id: String = ""
	var number: int = 1
	var name: Text2
	var npc: Text2
	var summary: Text2
	## Chỉ là gợi ý, không khóa chương.
	var hq: int = 1
	var quests: Array[Quest] = []

class Quest extends RefCounted:
	var id: String = ""
	var event: String = ""
	var threshold: int = 1
	var previous: String = ""
	var rewards: Array[Reward] = []
	var name: Text2
	var task: Text2
	var start: Text2
	var complete: Text2
	## Lời Rồng Mộc sau lời kết, chỉ thủ lĩnh nghe được.
	var companion: Text2

static var _instance: StoryCatalog

var chapters: Array[Chapter] = []
var _by_id: Dictionary[String, Quest] = {}


static func load_once() -> StoryCatalog:
	if _instance == null:
		_instance = StoryCatalog.new()
	return _instance


func _init() -> void:
	var root: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(PATH))
	for row: Dictionary in root["chapters"]:
		var chapter: Chapter = Chapter.new()
		chapter.id = str(row["id"])
		chapter.number = chapters.size() + 1
		chapter.name = _text(row["name"])
		chapter.npc = _text(row["npc"])
		chapter.summary = _text(row["summary"])
		chapter.hq = Catalog.to_int(row["hq"])
		chapters.append(chapter)
	for row: Dictionary in root["quests"]:
		var quest: Quest = Quest.new()
		quest.id = str(row["id"])
		quest.event = str(row["event"])
		quest.threshold = Catalog.to_int(row["threshold"])
		quest.previous = str(row["previous"])
		quest.rewards = Catalog.read_rewards(row["reward"])
		quest.name = _text(row["name"])
		quest.task = _text(row["task"])
		quest.start = _text(row["start"])
		quest.complete = _text(row["complete"])
		quest.companion = _text(row["companion"])
		_by_id[quest.id] = quest
		chapter(str(row["chapter"])).quests.append(quest)


## Chương theo mã, null nếu không có.
func chapter(id: String) -> Chapter:
	for item: Chapter in chapters:
		if item.id == id:
			return item
	return null


func quest(id: String) -> Quest:
	return _by_id.get(id)


static func _text(pair: Array) -> Text2:
	return Text2.new(str(pair[0]), str(pair[1]))
