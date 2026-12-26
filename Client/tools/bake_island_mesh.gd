extends SceneTree
## Xuất ArrayMesh tĩnh kèm ảnh gốc và các mức thu nhỏ cho đảo. Không ghi đè tệp cũ.
## godot --headless --path Client --script res://tools/bake_island_mesh.gd -- <nguồn.glb> <đích.res>


const Buildings := preload("res://tools/import_buildings.gd")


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
			# Đọc mảng gốc trước khi Godot đóng gói, tránh làm tròn pháp tuyến hai lần.
			baked = bake(state.get_meshes()[0].mesh, source)
	scene.free()
	if baked == null:
		push_error("Cần GLB tĩnh đã áp biến đổi, một bề mặt, một ảnh màu và một trang UV. ", source)
		return false
	if ResourceSaver.save(baked, target, ResourceSaver.FLAG_COMPRESS) != OK:
		push_error("Không thể xuất ", target)
		return false
	print(source.get_file(), " -> ", target, "  ", baked.surface_get_array_index_len(0) / 3, " tam giác")
	return true


## Dùng cùng ngân sách với trình nhập game. Tệp trùng tên ngoài thư mục nguồn
## không được hưởng giới hạn riêng của giàn giáo Nhà chính.
func _triangle_limit(source_path: String) -> int:
	if source_path.is_empty():
		return Buildings.MAX_TRIANGLES
	var path := ProjectSettings.localize_path(source_path.replace("\\", "/").simplify_path())
	if not path.begins_with(Buildings.SOURCE):
		return Buildings.MAX_TRIANGLES
	var id := path.trim_prefix(Buildings.SOURCE).get_basename()
	return Buildings.MORE_TRIANGLES.get(id, Buildings.MAX_TRIANGLES)


func bake(mesh: ImporterMesh, source_path: String = "") -> ArrayMesh:
	if mesh == null or mesh.get_surface_count() != 1 or mesh.get_blend_shape_count() != 0:
		return null
	if mesh.get_surface_primitive_type(0) != Mesh.PRIMITIVE_TRIANGLES:
		return null
	var mat := mesh.get_surface_material(0) as StandardMaterial3D
	if mat == null or mat.albedo_texture == null or mat.transparency != BaseMaterial3D.TRANSPARENCY_DISABLED:
		return null
	if mat.emission_enabled or mat.uv1_offset != Vector3.ZERO or mat.uv1_scale != Vector3.ONE:
		return null
	var source := mat.albedo_texture.get_image()
	if source == null or source.is_empty():
		return null
	# Ở chế độ headless, get_image() có thể trả lại chính ảnh của nguồn.
	var img := source.duplicate() as Image
	if img.is_compressed() and img.decompress() != OK:
		return null
	var a := mesh.get_surface_arrays(0)
	if a[Mesh.ARRAY_INDEX] == null or a[Mesh.ARRAY_TEX_UV] == null or a[Mesh.ARRAY_NORMAL] == null:
		return null
	if a[Mesh.ARRAY_COLOR] != null or a[Mesh.ARRAY_TEX_UV2] != null:
		return null
	var ids: PackedInt32Array = a[Mesh.ARRAY_INDEX]
	var uv: PackedVector2Array = a[Mesh.ARRAY_TEX_UV]
	if ids.is_empty() or ids.size() > _triangle_limit(source_path) * 3 or ids.size() % 3 != 0:
		return null
	for p: Vector2 in uv:
		if not p.is_finite() or p.x < 0 or p.y < 0 or p.x > 1 or p.y > 1:
			return null
	# Giữ nguyên ảnh ở mức gần. Khi vật thể nhỏ trên màn hình, GPU chọn mức lọc phù hợp.
	if not img.has_mipmaps() and img.generate_mipmaps() != OK:
		return null
	var skin := mat.duplicate() as StandardMaterial3D
	skin.albedo_texture = ImageTexture.create_from_image(img)
	skin.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	skin.specular_mode = BaseMaterial3D.SPECULAR_DISABLED
	skin.roughness = 1.0
	var builder := ImporterMesh.new()
	builder.add_surface(Mesh.PRIMITIVE_TRIANGLES, a, [], {}, skin, mesh.get_surface_name(0), mesh.get_surface_format(0))
	builder.generate_lods(25.0, 60.0, [])
	var levels: Array[int] = []
	for level in builder.get_surface_lod_count(0):
		levels.append(builder.get_surface_lod_indices(0, level).size() / 3)
	print("Tam giác theo LOD ", levels)
	return builder.get_mesh()
