class_name VisitLog
extends RefCounted
## Lần cuối đảo được mở trên máy này: giờ máy chủ và những việc còn chạy lúc đó.
## Chỉ để kể lại khi người chơi trở về; mọi con số thật vẫn từ máy chủ.

const PATH: String = "user://visit.cfg"

class Work extends RefCounted:
	var kind: JobState.Kind
	## Mã loại công trình, rỗng với ấp và lai.
	var type_id: String = ""
	var level: int = 0
	var end_at: int = 0

var at: int = 0
## Góc nhìn lúc rời đảo ([method IslandCamera.view]); số không nếu chưa có.
var view: Vector3 = Vector3.ZERO
var work: Array[Work] = []


static func write(state: IslandState, now: int, view: Vector3 = Vector3.ZERO) -> void:
	var file: ConfigFile = ConfigFile.new()
	file.set_value("visit", "uid", state.account.uid)
	file.set_value("visit", "at", now)
	file.set_value("visit", "view", view)
	var lines: PackedStringArray = []
	for job: JobState in state.jobs:
		var building: BuildingState = state.building(job.target_id)
		lines.append("%d|%s|%d|%d" % [job.kind, building.type_id if building != null else "", job.target_level, job.end_at])
	if state.evolution != null:
		var done: int = state.evolution.end_at
		lines.append("%d||0|%d" % [JobState.Kind.EVOLVE, done])
		for item: EvolutionRules.Running in state.evolution_queue:
			done += EvolutionRules.seconds(Catalog.p1().evolution(item.node))
			lines.append("%d||0|%d" % [JobState.Kind.EVOLVE, done])
	file.set_value("visit", "work", lines)
	file.save(PATH)


## Null khi máy này chưa từng mở đảo của [param uid], hoặc tệp hỏng.
static func read(uid: String) -> VisitLog:
	var file: ConfigFile = ConfigFile.new()
	if file.load(PATH) != OK or str(file.get_value("visit", "uid", "")) != uid:
		return null
	var visit: VisitLog = VisitLog.new()
	visit.at = int(str(file.get_value("visit", "at", 0)))
	var seen: Variant = file.get_value("visit", "view", Vector3.ZERO)
	if seen is Vector3 and (seen as Vector3).is_finite():
		visit.view = seen
	var lines: Variant = file.get_value("visit", "work", PackedStringArray())
	if lines is PackedStringArray:
		for line: String in lines as PackedStringArray:
			var parts: PackedStringArray = line.split("|")
			if parts.size() != 4 or parts[0].to_int() < 0 or parts[0].to_int() > JobState.Kind.BREED:
				continue
			var item: Work = Work.new()
			item.kind = parts[0].to_int() as JobState.Kind
			item.type_id = parts[1]
			item.level = parts[2].to_int()
			item.end_at = parts[3].to_int()
			visit.work.append(item)
	return visit


## Mã người chơi của lần mở đảo gần nhất trên máy này, rỗng nếu chưa từng vào.
static func last_uid() -> String:
	var file: ConfigFile = ConfigFile.new()
	return str(file.get_value("visit", "uid", "")) if file.load(PATH) == OK else ""
