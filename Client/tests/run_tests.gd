extends Node
## Chạy: godot --headless --path <thư mục client> res://tests/run_tests.tscn
## Hoặc node Client/tools/check-unit-profile.mjs [--gpu]
## Nạp mọi script và scene, rồi chạy các hàm test_* trong tests/unit. Mã thoát 1 nếu có lỗi.

const USER_DIR: String = "application/config/custom_user_dir_name"

## Lỗi script lúc chạy chỉ dừng hàm đang chạy, nên phải đếm riêng để test không đạt giả.
class ErrorCounter extends Logger:
	var count: int = 0

	func _log_error(_function: String, _file: String, _line: int, _code: String, _rationale: String,
			_editor_notify: bool, error_type: int, _backtraces: Array[ScriptBacktrace]) -> void:
		if error_type != ERROR_TYPE_WARNING:
			count += 1

var _failures: int = 0
var _folder: String = ""


## Cảnh đảo ghi góc nhìn khi đóng. Mỗi lượt unit cần user:// riêng, kể cả khi chạy song song.
func _isolate() -> bool:
	var expected := OS.get_environment("DRAVIO_UNIT_PROFILE")
	if not expected.is_empty() and ProjectSettings.globalize_path("user://").trim_suffix("/") != expected:
		return false
	if DisplayServer.get_name() != "headless":
		# GLES3 đã tạo thư mục shader trước _ready. Dùng hồ sơ trống do công cụ
		# chuẩn bị và dọn sau khi Godot thoát, giữ nguyên user:// suốt lượt chạy.
		if expected.is_empty():
			printerr("Chạy node Client/tools/check-unit-profile.mjs --gpu để tách hồ sơ trước khi mở Godot")
			return false
		return not FileAccess.file_exists(VisitLog.PATH) and not FileAccess.file_exists(SeenItems.PATH)
	var name := "unit_%d_%d" % [OS.get_process_id(), Time.get_ticks_usec()]
	var path := ProjectSettings.globalize_path("user://").path_join(name)
	var current: String = ProjectSettings.get_setting(USER_DIR)
	ProjectSettings.set_setting(USER_DIR, current.path_join(name))
	if ProjectSettings.globalize_path("user://").trim_suffix("/") != path:
		return false
	if DirAccess.dir_exists_absolute(path) or DirAccess.make_dir_absolute(path) != OK:
		return false
	_folder = path
	return true


func _exit_tree() -> void:
	if _folder.is_empty():
		return
	for file: String in DirAccess.get_files_at(_folder):
		DirAccess.remove_absolute(_folder.path_join(file))
	DirAccess.remove_absolute(_folder)


func _ready() -> void:
	if not _isolate():
		_fail("Cannot isolate unit files from the player's profile")
		get_tree().quit(1)
		return
	var errors: ErrorCounter = ErrorCounter.new()
	OS.add_logger(errors)
	# Bắt đầu với tiếng Việt, hoạt ảnh và màu mặc định, bất kể tùy chọn trên máy.
	# Các bài kiểm trợ năng tự bật chế độ cần thử. Chỉ đổi trong bộ nhớ.
	Settings.follow_device("vi", false, false)
	_load_all("res://scripts")
	_load_all("res://scenes")
	var count: int = 0
	for file: String in DirAccess.get_files_at("res://tests/unit"):
		if not file.ends_with(".gd"):
			continue
		var script: GDScript = load("res://tests/unit/" + file)
		if script == null or not script.can_instantiate():
			_fail("Cannot load " + file)
			continue
		for method: Dictionary in script.get_script_method_list():
			var title: String = str(method["name"])
			if not title.begins_with("test_"):
				continue
			var test: TestCase = script.new()
			test.call(title)
			count += 1
			if test.checks == 0:
				_fail("%s.%s made no checks" % [file, title])
			for message: String in test.failures:
				_fail("%s.%s: %s" % [file, title, message])
	# Đợi hàng đợi call_deferred chạy hết trước khi chốt kết quả, kể cả khi
	# frame đầu tiên còn chưa bắt đầu ở thời điểm _ready.
	await get_tree().process_frame
	await get_tree().process_frame
	if errors.count > 0:
		_fail("%d engine errors" % errors.count)
	print("%d tests, %d failures" % [count, _failures])
	get_tree().quit(1 if _failures > 0 or count == 0 else 0)


func _load_all(path: String) -> void:
	for folder: String in DirAccess.get_directories_at(path):
		_load_all(path + "/" + folder)
	for file: String in DirAccess.get_files_at(path):
		if not (file.ends_with(".gd") or file.ends_with(".tscn")):
			continue
		var resource: Resource = load(path + "/" + file)
		var script: GDScript = resource as GDScript
		if resource == null or (script != null and not script.can_instantiate()):
			_fail("Cannot load %s/%s" % [path, file])


func _fail(message: String) -> void:
	_failures += 1
	printerr("FAIL ", message)
