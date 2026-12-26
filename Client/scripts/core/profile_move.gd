class_name ProfileMove
extends Node
## Autoload đứng đầu: trên máy tính, chuyển cài đặt và lệnh chưa gửi từ thư mục mang tên cũ của game sang user://.
## Dời hẳn chứ không chép, để lệnh chưa gửi cũ không sống lại ở lần mở sau. Bản Android là gói mới nên không có gì để dời.

const OLD: String = "godot/app_userdata/Dravio"


func _init() -> void:
	move(OS.get_data_dir().path_join(OLD), ProjectSettings.globalize_path("user://"))


## Tệp đã có ở nơi mới thì giữ nguyên cả hai.
static func move(from: String, to: String) -> void:
	if not DirAccess.dir_exists_absolute(from):
		return
	for file: String in DirAccess.get_files_at(from):
		if file.get_extension() in ["cfg", "json"] and not FileAccess.file_exists(to.path_join(file)):
			DirAccess.rename_absolute(from.path_join(file), to.path_join(file))
