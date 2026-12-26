extends "res://tools/bake_island_mesh.gd"
## godot --headless --path Client --script res://tools/tests/bake_island_mesh_test.gd


func _initialize() -> void:
	var sample := _sample()
	var result := bake(sample)
	if result == null or result.get_surface_count() != 1:
		push_error("Không tạo được một bề mặt.")
		quit(1)
		return
	var ok := _keeps_detail(sample.get_mesh(), result)
	var mat := sample.get_surface_material(0) as StandardMaterial3D
	mat.emission_enabled = true
	ok = ok and bake(sample) == null
	mat.emission_enabled = false
	mat.albedo_texture = null
	ok = ok and bake(sample) == null
	ok = ok and bake(_sample(true)) == null
	# Nhà chính hiện có 2.983 tam giác. Không được cắt lưới để qua trần cũ 2.200.
	var hall := bake(_grid(30))
	if hall == null or hall.surface_get_array_index_len(0) != 3000 * 3:
		push_error("Không giữ được 3.000 tam giác hợp lệ ở mức gần.")
		ok = false
	ok = ok and bake(_grid(31)) == null
	var scaffold := "res://art/props/Scaffold_5.glb"
	var large := _grid(72)
	var result_large := bake(large, ProjectSettings.globalize_path(scaffold))
	ok = ok and result_large != null and result_large.surface_get_array_index_len(0) == 7200 * 3
	ok = ok and bake(_grid(73), scaffold) == null
	ok = ok and bake(large, "res://art/buildings/Scaffold_5.glb") == null
	ok = ok and bake(large, "res://other/props/Scaffold_5.glb") == null
	if not ok:
		push_error("Mất ảnh gốc, sai UV, lưới hoặc điều kiện nhận nguồn.")
	else:
		print("OK • Giữ chi tiết ảnh, UV, lưới và từ chối nguồn không phù hợp")
	quit(0 if ok else 1)


func _keeps_detail(source: ArrayMesh, result: ArrayMesh) -> bool:
	var input := source.surface_get_arrays(0)
	var output := result.surface_get_arrays(0)
	# Hai mặt chung vị trí nhưng tách UV phải đọc đúng hai nửa ảnh.
	for slot: int in [Mesh.ARRAY_VERTEX, Mesh.ARRAY_INDEX, Mesh.ARRAY_NORMAL, Mesh.ARRAY_TEX_UV]:
		if output[slot] != input[slot]:
			return false
	var original := source.surface_get_material(0) as StandardMaterial3D
	var skin := result.surface_get_material(0) as StandardMaterial3D
	if skin == null or skin.albedo_texture == null or skin == original:
		return false
	var image := skin.albedo_texture.get_image()
	var before := original.albedo_texture.get_image()
	return image != null and image.has_mipmaps() and not before.has_mipmaps() \
			and image.get_size() == before.get_size() and image.get_format() == before.get_format() \
			and image.get_data().slice(0, image.get_mipmap_offset(1)) == before.get_data() \
			and skin.albedo_color == original.albedo_color and skin.cull_mode == original.cull_mode \
			and skin.specular_mode == BaseMaterial3D.SPECULAR_DISABLED


## Mỗi hàng có 50 ô, mỗi ô hai tam giác.
func _grid(rows: int) -> ImporterMesh:
	var plane := PlaneMesh.new()
	plane.subdivide_width = 49
	plane.subdivide_depth = rows - 1
	var mesh := ImporterMesh.new()
	mesh.add_surface(Mesh.PRIMITIVE_TRIANGLES, plane.get_mesh_arrays(), [], {}, _sample().get_surface_material(0))
	return mesh


func _sample(outside: bool = false) -> ImporterMesh:
	var img := Image.create(16, 16, false, Image.FORMAT_RGB8)
	img.fill(Color.RED)
	img.fill_rect(Rect2i(8, 0, 8, 16), Color.GREEN)
	# Chi tiết một pixel ở giữa tam giác sẽ biến mất nếu chỉ lấy màu đỉnh.
	img.set_pixel(3, 4, Color.WHITE)
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(0.9, 0.85, 0.8)
	mat.cull_mode = BaseMaterial3D.CULL_DISABLED
	mat.albedo_texture = ImageTexture.create_from_image(img)
	var a := []
	a.resize(Mesh.ARRAY_MAX)
	var normals := PackedVector3Array()
	normals.resize(6)
	normals.fill(Vector3.UP)
	a[Mesh.ARRAY_VERTEX] = PackedVector3Array([
		Vector3.ZERO, Vector3.RIGHT, Vector3.BACK,
		Vector3.BACK, Vector3.RIGHT, Vector3.RIGHT + Vector3.BACK])
	a[Mesh.ARRAY_NORMAL] = normals
	a[Mesh.ARRAY_TEX_UV] = PackedVector2Array([
		Vector2(-0.1 if outside else 0.1, 0.1), Vector2(0.4, 0.1), Vector2(0.1, 0.9),
		Vector2(0.6, 0.9), Vector2(0.9, 0.1), Vector2(0.9, 0.9)])
	a[Mesh.ARRAY_INDEX] = PackedInt32Array([0, 1, 2, 3, 4, 5])
	var mesh := ImporterMesh.new()
	mesh.add_surface(Mesh.PRIMITIVE_TRIANGLES, a, [], {}, mat, "mẫu", Mesh.ARRAY_FLAG_COMPRESS_ATTRIBUTES)
	return mesh
