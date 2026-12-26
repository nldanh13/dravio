@tool
extends EditorScenePostImport
## Chạy mỗi khi Godot nhập một .glb (project.godot, mục importer_defaults). Tệp DRG_xxx.glb được đổi thành
## assets/models/dragons/DRG_xxx.scn; có lỗi thì giữ nguyên model đang dùng. Tệp .glb khác đi qua không đổi.

const Import := preload("models/dragon_import.gd")
const Joints := preload("models/dragon_joints.gd")
const SOURCE: String = "res://art/dragons/"
const RAW: String = "res://assets/models/raw/"
const DRAGONS: String = "res://assets/models/dragons/"
const CLIPS: PackedStringArray = ["clips_forest.res", "clips_winged.res", "clips_heavy.res", "clips_serpent.res", "clips_feathered.res", "clips_aquatic.res"]
const ASTC_6X6: int = 2
const TEXTURE_SETTINGS: Dictionary = {
	"compress/mode": 2,
	"compress/high_quality": true,
	"compress/high_quality_mode": ASTC_6X6,
	"mipmaps/generate": true,
	"detect_3d/compress_to": 0,
}


func _post_import(scene: Node) -> Object:
	var id: String = get_source_file().get_file().get_basename()
	if RegEx.create_from_string("^DRG_0(0[1-9]|[12][0-9]|30)$").search(id) == null:
		return scene
	var folder: String = get_source_file().get_base_dir() + "/"
	if folder != SOURCE and folder != RAW:
		push_warning("%s: đặt vào %s hoặc %s" % [get_source_file(), SOURCE, RAW])
		return scene
	if FileAccess.file_exists((RAW if folder == SOURCE else SOURCE) + id + ".glb"):
		push_error("%s: có hai tệp nguồn cho cùng loài, giữ nguyên model hiện tại" % id)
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
	Joints.add(made.root, id)
	if folder == RAW:
		_painted(made.root, scene)
	var packed: PackedScene = PackedScene.new()
	var path := DRAGONS + id + ".scn"
	var ready := packed.pack(made.root) == OK
	if ready and FileAccess.file_exists(path):
		_keep_node_ids(packed, ResourceLoader.load(path, "PackedScene", ResourceLoader.CACHE_MODE_IGNORE) as PackedScene)
	if not ready or not _save(packed, path):
		push_error("%s: không xuất được cảnh" % id)
		made.root.free()
		return scene
	if made.library != null:
		_save(made.library, clips)
	for picture: Texture2D in _pictures(made.root):
		_shrink(picture.resource_path)
	print("%s: đã thay model trong game, %d / %d / %d tam giác%s" % [id, made.triangles[0], made.triangles[1], made.triangles[2], ", kèm clip của họ" if made.library != null else ""])
	if folder == RAW:
		print("[import_dragon_glb] Đã xuất thành công: %s%s.scn" % [DRAGONS, id])
	scene.queue_free()
	return made.root


## Giữ vật liệu chuẩn cho hình tiến hóa. Da gốc và da có gen dùng chung ảnh vẽ tay.
func _painted(model: Node, scene: Node) -> void:
	var body: MeshInstance3D = model.get_node("Skeleton/Body")
	var skin: StandardMaterial3D = body.material_override
	if skin.albedo_texture == null:
		return
	var paint: ShaderMaterial = ShaderMaterial.new()
	paint.shader = preload("res://assets/shaders/dragon_hand_painted.gdshader")
	paint.set_shader_parameter(&"albedo_tex", skin.albedo_texture)
	if skin.roughness_texture != null and skin.roughness_texture_channel == BaseMaterial3D.TEXTURE_CHANNEL_GREEN:
		paint.set_shader_parameter(&"orm_tex", skin.roughness_texture)
	for mesh: MeshInstance3D in scene.find_children("*", "MeshInstance3D", true, false):
		if mesh.mesh == null:
			continue
		for i: int in mesh.mesh.get_surface_count():
			var material: BaseMaterial3D = mesh.get_active_material(i) as BaseMaterial3D
			if material != null and material.emission_enabled and material.emission_texture != null:
				paint.set_shader_parameter(&"emission_tex", material.emission_texture)
	body.set_meta("hand_painted", paint)


## Godot 4.8 cấp ID ngẫu nhiên mỗi lần pack, khiến mở dự án sạch cũng đổi tệp .scn.
## Chỉ chép dãy ID theo thứ tự khi cây mới khớp từng nút. Giữ toàn bộ dữ liệu mới.
static func _keep_node_ids(scene: PackedScene, previous: PackedScene) -> void:
	if previous == null:
		return
	var before := previous.get_state()
	var after := scene.get_state()
	if before.get_node_count() != after.get_node_count():
		return
	for i: int in after.get_node_count():
		if before.get_node_name(i) != after.get_node_name(i) or before.get_node_type(i) != after.get_node_type(i) or before.get_node_path(i) != after.get_node_path(i):
			return
	var ids: PackedInt32Array = previous._bundled.get("node_ids", PackedInt32Array())
	var data := scene._bundled
	if ids.size() == after.get_node_count() and data.has("node_ids"):
		data.node_ids = ids
		scene._bundled = data


func _save(resource: Resource, path: String) -> bool:
	var error: Error = ResourceSaver.save(resource, path, ResourceSaver.FLAG_COMPRESS)
	if error != OK:
		push_error("Không lưu được %s: %s" % [path, error_string(error)])
	return error == OK


static func _pictures(model: Node) -> Array[Texture2D]:
	var body: MeshInstance3D = model.get_node("Skeleton/Body")
	var skin: StandardMaterial3D = body.material_override
	var emission: Texture2D
	if body.has_meta("hand_painted"):
		var paint: ShaderMaterial = body.get_meta("hand_painted")
		emission = paint.get_shader_parameter(&"emission_tex") as Texture2D
	var found: Array[Texture2D] = []
	for picture: Texture2D in [skin.albedo_texture, skin.roughness_texture, emission]:
		if picture != null and not found.has(picture):
			found.append(picture)
	return found


## Ảnh tách từ .glb mặc định không nén. Đổi sang nén cho GPU (ASTC 6×6 trên Android).
func _shrink(path: String) -> void:
	var settings: ConfigFile = ConfigFile.new()
	if settings.load(path + ".import") != OK or not _set_compression(settings):
		return
	var error := settings.save(path + ".import")
	if error != OK:
		push_error("Không lưu được thiết lập nén %s: %s" % [path, error_string(error)])
		return
	EditorInterface.get_resource_filesystem().reimport_files.call_deferred(PackedStringArray([path]))


## VRAM Compressed vẫn có thể là ETC2. Chỉ nhập lại khi có thiết lập cần sửa.
static func _set_compression(settings: ConfigFile) -> bool:
	var changed := false
	for key: String in TEXTURE_SETTINGS:
		if settings.has_section_key("params", key) and settings.get_value("params", key) == TEXTURE_SETTINGS[key]:
			continue
		settings.set_value("params", key, TEXTURE_SETTINGS[key])
		changed = true
	return changed
