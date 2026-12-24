extends SceneTree
## Xuất sáu khung xương chuẩn thành .glb để mở trong Blender làm khung mẫu: đúng tên và chỗ khớp, có thân tự dựng
## để so tỷ lệ, đủ clip và sáu điểm gắn.
## Chạy: godot --headless --path <thư mục client> -s res://tools/export_rigs.gd -- <thư mục nhận>

const Import := preload("models/dragon_import.gd")
const DRAGONS: String = "res://assets/models/dragons/"
const CLIPS: PackedStringArray = ["clips_forest.res", "clips_winged.res", "clips_heavy.res", "clips_serpent.res", "clips_feathered.res", "clips_aquatic.res"]


func _initialize() -> void:
	var folder: String = OS.get_cmdline_user_args()[0] if not OS.get_cmdline_user_args().is_empty() else ""
	if folder.is_empty() or DirAccess.make_dir_recursive_absolute(folder) != OK:
		printerr("Cần một thư mục nhận: -- <thư mục>")
		quit(1)
		return
	var failed: bool = false
	for family: int in CLIPS.size():
		var id: String = Import.REPRESENTATIVES[family]
		var library: AnimationLibrary = load(DRAGONS + CLIPS[family])
		var scene: Node = (load(DRAGONS + id + ".scn") as PackedScene).instantiate()
		var made: Import = Import.new()
		var fine: bool = made.convert_scene(scene, id, library)
		scene.free()
		if not fine:
			printerr("%s: %s" % [id, "; ".join(made.errors)])
			failed = true
			continue
		var body: MeshInstance3D = made.root.get_node("Skeleton/Body")
		body.mesh = _linear(body.mesh as ArrayMesh)
		(made.root.get_node("Clips") as AnimationPlayer).add_animation_library("", library)
		# Nhường tên cho nút con, vì .glb không cho hai nút trùng tên.
		for holder: Node in made.root.find_children("sk_*", "BoneAttachment3D", true, false):
			holder.name = "on_" + holder.name
		var file: String = folder.path_join("%s-%s.glb" % [CLIPS[family].trim_prefix("clips_").get_basename(), id])
		var state: GLTFState = GLTFState.new()
		var document: GLTFDocument = GLTFDocument.new()
		var error: Error = document.append_from_scene(made.root, state)
		if error == OK:
			error = document.write_to_filesystem(state, file)
		made.root.free()
		failed = failed or error != OK
		print("%s %s" % [file, error_string(error)])
	quit(1 if failed else 0)


## Màu đỉnh trong game là sRGB, còn .glb quy định màu tuyến tính.
func _linear(mesh: ArrayMesh) -> ArrayMesh:
	var arrays: Array = mesh.surface_get_arrays(0)
	var colors: PackedColorArray = arrays[Mesh.ARRAY_COLOR]
	for i: int in colors.size():
		colors[i] = colors[i].srgb_to_linear()
	arrays[Mesh.ARRAY_COLOR] = colors
	var made: ArrayMesh = ArrayMesh.new()
	made.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	return made
