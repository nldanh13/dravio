class_name PendingStore
extends RefCounted
## Giữ đúng lệnh đã gửi nhưng chưa có biên nhận, kể cả khi app bị tắt. Gửi lại cùng id thì máy chủ trả biên nhận cũ,
## nên không bao giờ trừ hay cộng hai lần. Tệp không chứa mã mời.

const PATH: String = "user://pending.json"

var _path: String


func _init(path: String = PATH) -> void:
	_path = path


func save(scope: String, request: CommandRequest) -> bool:
	var temporary: String = _path + ".tmp"
	var file: FileAccess = FileAccess.open(temporary, FileAccess.WRITE)
	if file == null:
		return false
	var stored: bool = file.store_string(JSON.stringify({"scope": scope, "request": request.to_dictionary()}))
	file.close()
	return stored and DirAccess.rename_absolute(temporary, _path) == OK


func load_for(scope: String) -> CommandRequest:
	if not FileAccess.file_exists(_path):
		return null
	var json: JSON = JSON.new()
	if json.parse(FileAccess.get_file_as_string(_path)) != OK or not json.data is Dictionary:
		return null
	var record: Dictionary = json.data
	if str(record.get("scope", "")) != scope or not record.get("request") is Dictionary:
		return null
	var fields: Dictionary = record["request"]
	return CommandRequest.from_dictionary(fields)


func clear() -> void:
	if FileAccess.file_exists(_path):
		DirAccess.remove_absolute(_path)
