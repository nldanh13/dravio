@tool
extends EditorScenePostImport
## Chạy mỗi khi Godot nhập một .glb (project.godot, mục importer_defaults). Tệp art/dragons/DRG_xxx.glb được đổi thành
## assets/models/dragons/DRG_xxx.scn; có lỗi thì giữ nguyên model đang dùng. Tệp .glb khác đi qua không đổi.

const Import := preload("models/dragon_import.gd")
const SOURCE: String = "res://art/dragons/"
const DRAGONS: String = "res://assets/models/dragons/"
const CLIPS: PackedStringArray = ["clips_forest.res", "clips_winged.res", "clips_heavy.res", "clips_serpent.res", "clips_feathered.res", "clips_aquatic.res"]
const ASTC_6X6: int = 2


func _post_import(scene: Node) -> Object:
	var id: String = get_source_file().get_file().get_basename()
	if RegEx.create_from_string("^DRG_0(0[1-9]|[12][0-9]|30)$").search(id) == null:
		return scene
	if get_source_file().get_base_dir() + "/" != SOURCE:
		push_warning("%s: đặt vào %s thì mới thành rồng trong game" % [get_source_file(), SOURCE])
		return scene
	var clips: String = DRAGONS + CLIPS[Import.family_of(id)]
	var made: Import = Import.new()
	var fine: bool = made.convert_scene(scene, id, load(clips) as AnimationLibrary)
	for line: String in made.warnings:
		push_warning("%s: %s" % [id, line])
	for line: String in made.errors:
		push_error("%s: %s" % [id, line])
	if not fine:
		push_error("%s: chưa đổi model trong game" % id)
		return scene
	var packed: PackedScene = PackedScene.new()
	packed.pack(made.root)
	_save(packed, DRAGONS + id + ".scn")
	if made.library != null:
		_save(made.library, clips)
	for picture: Texture2D in _pictures(made.root):
		_shrink(picture.resource_path)
	print("%s: đã thay model trong game, %d / %d / %d tam giác%s" % [id, made.triangles[0], made.triangles[1], made.triangles[2], ", kèm clip của họ" if made.library != null else ""])
	scene.queue_free()
	return made.root


func _save(resource: Resource, path: String) -> void:
	var error: Error = ResourceSaver.save(resource, path, ResourceSaver.FLAG_COMPRESS)
	if error != OK:
		push_error("Không lưu được %s: %s" % [path, error_string(error)])


func _pictures(model: Node) -> Array[Texture2D]:
	var skin: StandardMaterial3D = (model.get_node("Skeleton/Body") as MeshInstance3D).material_override
	var found: Array[Texture2D] = []
	for picture: Texture2D in [skin.albedo_texture, skin.roughness_texture]:
		if picture != null:
			found.append(picture)
	return found


## Ảnh tách từ .glb mặc định không nén. Đổi sang nén cho GPU (ASTC 6×6 trên Android).
func _shrink(path: String) -> void:
	var settings: ConfigFile = ConfigFile.new()
	if settings.load(path + ".import") != OK or settings.get_value("params", "compress/mode", 0) == 2:
		return
	settings.set_value("params", "compress/mode", 2)
	settings.set_value("params", "compress/high_quality", true)
	settings.set_value("params", "compress/high_quality_mode", ASTC_6X6)
	settings.set_value("params", "mipmaps/generate", true)
	settings.set_value("params", "detect_3d/compress_to", 0)
	settings.save(path + ".import")
	EditorInterface.get_resource_filesystem().reimport_files.call_deferred(PackedStringArray([path]))
