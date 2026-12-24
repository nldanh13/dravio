class_name AbsenceLog
extends RefCounted
## Ghi lần cuối người chơi còn ở đảo và các việc đang chạy lúc đó, để lần mở sau nói được việc nào đã xong.
## Máy chủ chỉ gửi trạng thái mới nhất nên phần này phải nhớ trên máy. Mất tệp thì chỉ mất lời chào.

const PATH: String = "user://last_seen.json"

## Một lần rời đảo.
class Entry extends RefCounted:
	var uid: String = ""
	var seen_at: int = 0
	var jobs: Array[JobState] = []

var _path: String


func _init(path: String = PATH) -> void:
	_path = path


func save(state: IslandState, now: int) -> void:
	var jobs: Array[Dictionary] = []
	for job: JobState in state.jobs:
		jobs.append({"kind": job.kind, "vi": job.building_name.vi, "en": job.building_name.en, "level": job.target_level, "end_at": job.end_at})
	var file: FileAccess = FileAccess.open(_path, FileAccess.WRITE)
	if file != null:
		file.store_string(JSON.stringify({"uid": state.account.uid, "seen_at": now, "jobs": jobs}))


## Trả null khi chưa có gì, tệp hỏng hoặc là của đảo khác.
func load_for(uid: String) -> Entry:
	if not FileAccess.file_exists(_path):
		return null
	var json: JSON = JSON.new()
	if json.parse(FileAccess.get_file_as_string(_path)) != OK or not json.data is Dictionary:
		return null
	var record: Dictionary = json.data
	if str(record.get("uid", "")) != uid or not record.get("jobs") is Array:
		return null
	var entry: Entry = Entry.new()
	entry.uid = uid
	entry.seen_at = _int(record.get("seen_at"))
	for row: Variant in record["jobs"] as Array:
		if row is Dictionary:
			var fields: Dictionary = row
			var job: JobState = JobState.new()
			job.kind = clampi(_int(fields.get("kind")), 0, JobState.Kind.size() - 1) as JobState.Kind
			job.building_name = Text2.new(str(fields.get("vi", "")), str(fields.get("en", "")))
			job.target_level = _int(fields.get("level"))
			job.end_at = _int(fields.get("end_at"))
			entry.jobs.append(job)
	return entry


## JSON của Godot trả số dạng float; tệp hỏng có thể trả thứ khác.
static func _int(value: Variant) -> int:
	return int(value as float) if value is float else 0
