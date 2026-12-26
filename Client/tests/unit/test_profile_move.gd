extends TestCase


func test_old_profile_moves_once() -> void:
	var root: String = ProjectSettings.globalize_path("user://profile_move")
	var from: String = root.path_join("old")
	var to: String = root.path_join("new")
	DirAccess.make_dir_recursive_absolute(from)
	DirAccess.make_dir_recursive_absolute(to)
	_write(from.path_join("pending.json"), "old")
	_write(from.path_join("settings.cfg"), "old")
	_write(to.path_join("settings.cfg"), "new")

	ProfileMove.move(from, to)
	equal(FileAccess.get_file_as_string(to.path_join("pending.json")), "old", "pending command moves")
	equal(FileAccess.get_file_as_string(to.path_join("settings.cfg")), "new", "newer settings win")

	# Lệnh đã gửi xong bị xóa; mở lại game không được đưa lệnh cũ trở về.
	DirAccess.remove_absolute(to.path_join("pending.json"))
	ProfileMove.move(from, to)
	check(not FileAccess.file_exists(to.path_join("pending.json")), "a sent command stays gone")

	for folder: String in [from, to]:
		for file: String in DirAccess.get_files_at(folder):
			DirAccess.remove_absolute(folder.path_join(file))
		DirAccess.remove_absolute(folder)
	DirAccess.remove_absolute(root)


func _write(path: String, text: String) -> void:
	var file: FileAccess = FileAccess.open(path, FileAccess.WRITE)
	file.store_string(text)
	file.close()
