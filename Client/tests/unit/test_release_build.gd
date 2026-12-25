extends TestCase
## Những chỗ chỉ hỏng trong bản phát hành, còn bản chạy thử vẫn chạy bình thường.


## Godot 4.8 bản phát hành báo "Cannot find member new" khi lấy `Lớp.new` làm Callable mà lớp không có _init riêng.
func test_new_is_only_passed_around_for_classes_with_an_init() -> void:
	var sources: Dictionary[String, String] = {}
	_read("res://scripts", sources)
	var title: RegEx = RegEx.create_from_string("(?m)^class_name (\\w+)")
	var ready: Dictionary[String, bool] = {}
	for path: String in sources:
		var found: RegExMatch = title.search(sources[path])
		if found != null:
			ready[found.get_string(1)] = sources[path].contains("\nfunc _init(")
	check(ready.size() > 50, "the scripts were read")
	var passed: RegEx = RegEx.create_from_string("\\b([A-Z]\\w+)\\.new\\b(?!\\()")
	for path: String in sources:
		for found: RegExMatch in passed.search_all(sources[path]):
			var owner: String = found.get_string(1)
			check(ready.get(owner, true), "%s passes %s.new but %s has no _init; use a lambda" % [path, owner, owner])


static func _read(folder: String, into: Dictionary[String, String]) -> void:
	for name: String in DirAccess.get_directories_at(folder):
		_read(folder.path_join(name), into)
	for name: String in DirAccess.get_files_at(folder):
		if name.ends_with(".gd"):
			into[folder.path_join(name)] = FileAccess.get_file_as_string(folder.path_join(name))
