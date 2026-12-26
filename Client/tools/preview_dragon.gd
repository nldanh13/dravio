extends SceneTree
## Xuất GLB xem thử cho họa sĩ, tách khỏi cảnh và thư viện đang dùng trong game.
## godot --headless --path Client -s res://tools/preview_dragon.gd -- res://assets/models/raw/DRG_001.glb

const Import := preload("models/dragon_import.gd")
const PostImport := preload("import_dragon.gd")


func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() != 1:
		push_error("Cần đường dẫn đến một GLB vẽ tay đã gắn xương.")
		quit(2)
		return
	var path := args[0].replace("\\", "/")
	var id := path.get_file().get_basename()
	if not RegEx.create_from_string("^DRG_0(0[1-9]|[12][0-9]|30)\\.glb$").search(path.get_file()):
		push_error("Tên tệp phải từ DRG_001.glb đến DRG_030.glb.")
		quit(2)
		return
	if not FileAccess.file_exists(path):
		push_error("Không tìm thấy " + path)
		quit(2)
		return
	var clips_path: String = PostImport.DRAGONS + PostImport.CLIPS[Import.family_of(id)]
	var shared := load(clips_path) as AnimationLibrary
	if shared == null:
		push_error("Cần thư viện " + clips_path)
		quit(1)
		return
	var reader := GLTFDocument.new()
	var state := GLTFState.new()
	var error := reader.append_from_file(path, state)
	if error != OK:
		push_error("Không đọc được %s (%s)" % [path, error_string(error)])
		quit(1)
		return
	var source := reader.generate_scene(state)
	if source == null:
		push_error("Không có cảnh trong " + path)
		quit(1)
		return
	var made := Import.new()
	var ok := made.convert_scene(source, id, shared)
	for line: String in made.warnings:
		push_warning(line)
	for line: String in made.errors:
		push_error(line)
	if ok:
		var clips := made.library if made.library != null else shared
		var own: AnimationLibrary = preload("models/dragon_feet.gd").new().bake(made.root, Import.family_of(id), clips)
		if own != null:
			var shared_clips := clips
			clips = AnimationLibrary.new()
			for clip: String in shared_clips.get_animation_list():
				clips.add_animation(clip, _fitted(shared_clips.get_animation(clip), own.get_animation(clip)) if own.has_animation(clip) else shared_clips.get_animation(clip))
		ok = _prepare(made.root, source, clips) and _write(made.root, id)
		made.root.free()
	source.free()
	quit(0 if ok else 1)


func _prepare(model: Node3D, source: Node, clips: AnimationLibrary) -> bool:
	var selected := AnimationLibrary.new()
	for key: String in Import.CLIPS:
		if not clips.has_animation(key):
			push_error("Thiếu clip " + key)
			return false
		selected.add_animation(key, clips.get_animation(key))
	var player: AnimationPlayer = model.get_node("Clips")
	if player.add_animation_library("", selected) != OK:
		push_error("Không gắn được thư viện chuyển động.")
		return false
	var body: MeshInstance3D = model.get_node("Skeleton/Body")
	var skin := body.material_override as StandardMaterial3D
	if skin == null or skin.albedo_texture == null:
		push_error("Cần mô hình vẽ tay có ảnh màu.")
		return false
	for mesh: MeshInstance3D in source.find_children("*", "MeshInstance3D", true, false):
		if mesh.mesh == null:
			continue
		for surface in mesh.mesh.get_surface_count():
			var mat := mesh.get_active_material(surface) as BaseMaterial3D
			if mat != null and mat.emission_enabled and mat.emission_texture != null:
				skin.emission_enabled = true
				skin.emission_texture = mat.emission_texture
				skin.emission = Color.WHITE
	# Trình xem GLB không dùng bảng màu gen hay chỉ số LOD riêng của Godot.
	var arrays := body.mesh.surface_get_arrays(0)
	arrays[Mesh.ARRAY_COLOR] = null
	arrays[Mesh.ARRAY_TEX_UV2] = null
	_compact_lod0(arrays)
	var visible := ArrayMesh.new()
	visible.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	skin.vertex_color_use_as_albedo = false
	visible.surface_set_material(0, skin)
	body.mesh = visible
	body.material_override = null
	# Tránh tên trùng với điểm gắn con khi Godot trải phẳng BoneAttachment3D.
	for holder: Node in model.find_children("sk_*", "BoneAttachment3D", true, false):
		holder.name = "on_" + holder.name
	return true


## Các mức dùng chung bộ đỉnh. Bản xem chỉ vẽ các tam giác LOD0, nên bỏ đỉnh
## không được tham chiếu và dời đồng bộ cả UV, tiếp tuyến, xương và trọng số.
static func _compact_lod0(arrays: Array) -> void:
	var indices: PackedInt32Array = arrays[Mesh.ARRAY_INDEX]
	var count: int = arrays[Mesh.ARRAY_VERTEX].size()
	var remap := PackedInt32Array()
	remap.resize(count)
	remap.fill(-1)
	for index: int in indices:
		remap[index] = 0
	var kept := 0
	for i: int in count:
		if remap[i] != -1:
			remap[i] = kept
			kept += 1
	if kept == count:
		return
	for slot: int in Mesh.ARRAY_INDEX:
		var values: Variant = arrays[slot]
		if values == null:
			continue
		var width: int = values.size() / count
		for i: int in count:
			if remap[i] == -1 or remap[i] == i:
				continue
			for j: int in width:
				values[remap[i] * width + j] = values[i * width + j]
		values.resize(kept * width)
		arrays[slot] = values
	for i: int in indices.size():
		indices[i] = remap[indices[i]]
	arrays[Mesh.ARRAY_INDEX] = indices


func _write(model: Node3D, id: String) -> bool:
	var state := GLTFState.new()
	state.bake_fps = Import.FPS
	var writer := GLTFDocument.new()
	writer.image_format = "PNG"
	var error := writer.append_from_scene(model, state)
	var folder := ProjectSettings.globalize_path("res://.godot/dragon-preview-" + ResourceUID.id_to_text(ResourceUID.create_id()).trim_prefix("uid://"))
	var path := folder.path_join(id + "_motion.glb")
	if error == OK:
		error = DirAccess.make_dir_absolute(folder)
	if error == OK:
		error = writer.write_to_filesystem(state, path)
	if error != OK:
		push_error("Không xuất được bản xem thử (%s)" % error_string(error))
		return false
	print("GLB ", path)
	return true


## Như DragonModel._fitted; công cụ này mở trước các autoload nên không nạp lớp ấy được.
static func _fitted(shared: Animation, feet: Animation) -> Animation:
	var made: Animation = shared.duplicate()
	for track: int in feet.get_track_count():
		var old: int = made.find_track(feet.track_get_path(track), feet.track_get_type(track))
		if old >= 0:
			made.remove_track(old)
		feet.copy_track(track, made)
	return made
