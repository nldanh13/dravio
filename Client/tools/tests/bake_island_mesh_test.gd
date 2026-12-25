extends "res://tools/bake_island_mesh.gd"
## godot --headless --path Client --script res://tools/tests/bake_island_mesh_test.gd


func _initialize() -> void:
	var sample := _sample()
	var result := bake(sample)
	if result == null or result.get_surface_count() != 1:
		push_error("Không tạo được một bề mặt.")
		quit(1)
		return
	var output := result.surface_get_arrays(0)
	var colors: PackedColorArray = output[Mesh.ARRAY_COLOR]
	var ok := output[Mesh.ARRAY_TEX_UV] == null and result.surface_get_material(0) == null
	ok = ok and result.surface_get_array_index_len(0) == 6 and colors.size() == 6
	# Hai mặt chung vị trí nhưng tách UV phải giữ hai màu riêng.
	for i in colors.size():
		var expected := Color.RED if i < 3 else Color.GREEN
		ok = ok and colors[i].is_equal_approx(expected)
	var mat := sample.surface_get_material(0) as StandardMaterial3D
	mat.emission_enabled = true
	ok = ok and bake(sample) == null
	mat.emission_enabled = false
	mat.albedo_texture = null
	ok = ok and bake(sample) == null
	ok = ok and bake(_sample(true)) == null
	if not ok:
		push_error("Sai màu, số tam giác hoặc điều kiện nhận lưới.")
	else:
		print("OK • Chuyển màu đỉnh và từ chối nguồn không phù hợp")
	quit(0 if ok else 1)


func _sample(outside: bool = false) -> ArrayMesh:
	var img := Image.create(16, 16, false, Image.FORMAT_RGB8)
	img.fill(Color.RED)
	img.fill_rect(Rect2i(8, 0, 8, 16), Color.GREEN)
	var mat := StandardMaterial3D.new()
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
	var mesh := ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a)
	mesh.surface_set_material(0, mat)
	return mesh
