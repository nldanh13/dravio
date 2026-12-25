extends SceneTree
## Xuất ArrayMesh tĩnh cho vật liệu màu đỉnh của đảo, không sửa tệp đang dùng.
## godot --headless --path Client --script res://tools/bake_island_mesh.gd -- <nguồn.glb> <đích.res>


const MAX_TRIANGLES := 2200
const SAMPLES := [Vector2(0.08, 0.08), Vector2(0.28, 0.08), Vector2(0.08, 0.28), Vector2(0.23, 0.23)]


func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() != 2:
		push_error("Cần đường dẫn GLB nguồn và đường dẫn RES mới.")
		quit(2)
		return
	quit(0 if convert_glb(args[0], args[1]) else 1)


func convert_glb(source: String, target: String) -> bool:
	if source.get_extension().to_lower() != "glb" or target.get_extension() != "res" or FileAccess.file_exists(target):
		push_error("Kiểm tra định dạng và chọn đích chưa tồn tại. ", target)
		return false
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(source, state) != OK:
		push_error("Không đọc được ", source)
		return false
	# Từ chối tệp có rig, hoạt ảnh hoặc nhiều phần vì ArrayMesh chỉ chứa hình tĩnh.
	if not state.get_skins().is_empty() or not state.get_animations().is_empty() or state.get_meshes().size() != 1:
		push_error("Cần một lưới tĩnh. ", source)
		return false
	var scene := doc.generate_scene(state)
	if scene == null:
		return false
	var list := scene.find_children("*", "MeshInstance3D", true, false)
	if scene is MeshInstance3D:
		list.append(scene)
	var baked: ArrayMesh
	if list.size() == 1:
		var node := list[0] as MeshInstance3D
		var parent := node as Node3D
		var applied := true
		while parent != null:
			if not parent.transform.is_equal_approx(Transform3D.IDENTITY):
				applied = false
			parent = parent.get_parent() as Node3D
		if applied and node.mesh != null:
			baked = bake(node.mesh)
	scene.free()
	if baked == null:
		push_error("Cần GLB tĩnh đã áp biến đổi, một bề mặt, một ảnh màu và một trang UV. ", source)
		return false
	if ResourceSaver.save(baked, target, ResourceSaver.FLAG_COMPRESS) != OK:
		push_error("Không thể xuất ", target)
		return false
	print(source.get_file(), " -> ", target, "  ", baked.surface_get_array_index_len(0) / 3, " tam giác")
	return true


func bake(mesh: Mesh) -> ArrayMesh:
	if mesh.get_surface_count() != 1 or mesh.get_blend_shape_count() != 0:
		return null
	if mesh.surface_get_primitive_type(0) != Mesh.PRIMITIVE_TRIANGLES:
		return null
	var mat := mesh.surface_get_material(0) as StandardMaterial3D
	if mat == null or mat.albedo_texture == null or mat.transparency != BaseMaterial3D.TRANSPARENCY_DISABLED:
		return null
	if mat.emission_enabled or mat.uv1_offset != Vector3.ZERO or mat.uv1_scale != Vector3.ONE:
		return null
	var img := mat.albedo_texture.get_image()
	if img == null or img.is_empty() or (img.is_compressed() and img.decompress() != OK):
		return null
	var a := mesh.surface_get_arrays(0)
	if a[Mesh.ARRAY_INDEX] == null or a[Mesh.ARRAY_TEX_UV] == null or a[Mesh.ARRAY_NORMAL] == null:
		return null
	if a[Mesh.ARRAY_COLOR] != null or a[Mesh.ARRAY_TEX_UV2] != null:
		return null
	var ids: PackedInt32Array = a[Mesh.ARRAY_INDEX]
	var uv: PackedVector2Array = a[Mesh.ARRAY_TEX_UV]
	if ids.is_empty() or ids.size() > MAX_TRIANGLES * 3 or ids.size() % 3 != 0:
		return null
	var colors := PackedColorArray()
	var weights := PackedFloat32Array()
	colors.resize(uv.size())
	weights.resize(uv.size())
	colors.fill(Color(0, 0, 0, 0))
	for p: Vector2 in uv:
		if not p.is_finite() or p.x < 0 or p.y < 0 or p.x > 1 or p.y > 1:
			return null
	# Lấy màu bên trong tam giác để tránh viền atlas. Các đỉnh tách tại đường UV giữ màu riêng.
	var size := Vector2(img.get_size())
	for t in range(0, ids.size(), 3):
		for k in 3:
			var i := ids[t + k]
			var u := uv[i]
			var b := uv[ids[t + (k + 1) % 3]] - u
			var c := uv[ids[t + (k + 2) % 3]] - u
			var weight := sqrt(absf(b.cross(c)))
			var total := Color(0, 0, 0, 0)
			for offset: Vector2 in SAMPLES:
				var pos: Vector2 = (u + b * offset.x + c * offset.y) * size
				total += img.get_pixelv(Vector2i(pos).clamp(Vector2i.ZERO, img.get_size() - Vector2i.ONE))
			colors[i] += total * weight
			weights[i] += SAMPLES.size() * weight
	for i in colors.size():
		if weights[i] <= 0.0:
			return null
		var col := colors[i] / weights[i] * mat.albedo_color
		colors[i] = Color(col.r, col.g, col.b)
	var data := []
	data.resize(Mesh.ARRAY_MAX)
	data[Mesh.ARRAY_VERTEX] = a[Mesh.ARRAY_VERTEX]
	data[Mesh.ARRAY_NORMAL] = a[Mesh.ARRAY_NORMAL]
	data[Mesh.ARRAY_COLOR] = colors
	data[Mesh.ARRAY_INDEX] = ids
	var builder := ImporterMesh.new()
	builder.add_surface(Mesh.PRIMITIVE_TRIANGLES, data)
	builder.generate_lods(25.0, 60.0, [])
	var levels: Array[int] = []
	for level in builder.get_surface_lod_count(0):
		levels.append(builder.get_surface_lod_indices(0, level).size() / 3)
	print("Tam giác theo LOD ", levels)
	return builder.get_mesh()
