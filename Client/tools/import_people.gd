extends SceneTree
## Đổi art/people/PER_*.glb (người đã gắn xương bằng tools/art/rig_person.py) và đồ cầm tay thành lưới ở assets/models/people.
## Chạy: godot --headless --path <thư mục client> -s res://tools/import_people.gd [-- PER_01 ...]
## Lưới của người mang theo khớp trong meta "joints", đúng thứ tự PersonModel.NAMES.

const SOURCE: String = "res://art/people/"
const TARGET: String = "res://assets/models/people/"
const NAMES: PackedStringArray = ["hips", "chest", "head", "arm_l", "arm_r", "leg_l", "leg_r"]
const MAX_TRIANGLES: int = 3000
const PICTURE_IMPORT: String = """[remap]

importer="texture"
type="CompressedTexture2D"

[params]

compress/mode=2
compress/high_quality=true
compress/high_quality_mode=2
mipmaps/generate=true
detect_3d/compress_to=0
"""

var _failed: bool = false


func _initialize() -> void:
	var wanted: PackedStringArray = OS.get_cmdline_user_args()
	var ready: Dictionary[String, Dictionary] = {}
	for file: String in DirAccess.get_files_at(SOURCE):
		var id: String = file.get_basename()
		if file.get_extension() == "glb" and (wanted.is_empty() or wanted.has(id)):
			var found: Dictionary = _read(id)
			if not found.is_empty():
				ready[id] = found
	# Trang phục ngày lễ: cùng lưới, khác ảnh màu.
	for file: String in DirAccess.get_files_at(SOURCE):
		if file.get_extension() == "png" and (wanted.is_empty() or wanted.has(file.left(6))):
			_keep(Image.load_from_file(ProjectSettings.globalize_path(SOURCE + file)), file.get_basename())
	# Ảnh phải được Godot nhập xong thì lưới mới trỏ tới bản nén.
	if OS.execute(OS.get_executable_path(), ["--headless", "--path", ProjectSettings.globalize_path("res://"), "--import"]) != 0:
		_fail("Godot không nhập được ảnh")
	for id: String in ready:
		_write(id, ready[id])
	quit(1 if _failed else 0)


func _read(id: String) -> Dictionary:
	var document: GLTFDocument = GLTFDocument.new()
	var state: GLTFState = GLTFState.new()
	if document.append_from_file(SOURCE + id + ".glb", state) != OK:
		return _fail(id + ": không đọc được")
	var scene: Node = document.generate_scene(state)
	var bodies: Array[Node] = scene.find_children("*", "MeshInstance3D", true, false)
	if scene is MeshInstance3D:
		bodies.append(scene)
	if bodies.size() != 1 or (bodies[0] as MeshInstance3D).mesh.get_surface_count() != 1:
		scene.free()
		return _fail(id + ": cần đúng một lưới, một vật liệu")
	var body: MeshInstance3D = bodies[0]
	var arrays: Array = body.mesh.surface_get_arrays(0)
	arrays[Mesh.ARRAY_TANGENT] = null
	var out: Dictionary = {"arrays": arrays}
	var frames: Array[Node] = scene.find_children("*", "Skeleton3D", true, false)
	if not frames.is_empty():
		var skeleton: Skeleton3D = frames[0]
		var joints: PackedVector3Array = []
		for title: String in NAMES:
			var bone: int = skeleton.find_bone(title)
			if bone < 0:
				scene.free()
				return _fail("%s: thiếu xương %s" % [id, title])
			joints.append(skeleton.get_bone_global_rest(bone).origin)
		out["joints"] = joints
		var held: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
		for i: int in held.size():
			var bind: StringName = body.skin.get_bind_name(held[i])
			held[i] = NAMES.find(bind if not bind.is_empty() else StringName(skeleton.get_bone_name(body.skin.get_bind_bone(held[i]))))
		arrays[Mesh.ARRAY_BONES] = held
	var picture: Image = (body.mesh.surface_get_material(0) as BaseMaterial3D).albedo_texture.get_image()
	scene.free()
	_keep(picture, id)
	return out


func _keep(picture: Image, title: String) -> void:
	picture.convert(Image.FORMAT_RGB8)
	picture.save_png(TARGET + title + ".png")
	if not FileAccess.file_exists(TARGET + title + ".png.import"):
		FileAccess.open(TARGET + title + ".png.import", FileAccess.WRITE).store_string(PICTURE_IMPORT)


func _write(id: String, found: Dictionary) -> void:
	var skin: StandardMaterial3D = StandardMaterial3D.new()
	skin.albedo_texture = load(TARGET + id + ".png")
	skin.roughness = 1.0
	skin.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	var made: ImporterMesh = ImporterMesh.new()
	var arrays: Array = found["arrays"]
	made.add_surface(Mesh.PRIMITIVE_TRIANGLES, arrays, [], {}, skin)
	made.generate_lods(25.0, 60.0, [])
	var mesh: ArrayMesh = made.get_mesh()
	if found.has("joints"):
		mesh.set_meta(&"joints", found["joints"])
	var triangles: int = (arrays[Mesh.ARRAY_INDEX] as PackedInt32Array).size() / 3
	if triangles > MAX_TRIANGLES:
		_fail("%s: %d tam giác, tối đa %d" % [id, triangles, MAX_TRIANGLES])
	elif ResourceSaver.save(mesh, TARGET + id + ".res", ResourceSaver.FLAG_COMPRESS) != OK:
		_fail(id + ": không lưu được")
	else:
		print("%s %d tam giác, %s" % [id, triangles, mesh.get_aabb().size])


func _fail(why: String) -> Dictionary:
	_failed = true
	printerr(why)
	return {}
