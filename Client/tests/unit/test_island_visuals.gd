extends TestCase


func test_waterline_matches_beach_slope() -> void:
	var radius: float = IslandTerrain.waterline_radius()
	check(radius > IslandTerrain.HALF and radius < IslandTerrain.HALF + IslandTerrain.SHORE, "water meets the beach")
	var progress: float = (radius - IslandTerrain.HALF) / IslandTerrain.SHORE
	var height: float = lerpf(IslandTerrain.BEACH_START_Y, -IslandTerrain.DEPTH, progress)
	check(is_equal_approx(height, -IslandTerrain.WATER_DEPTH), "foam follows actual waterline")


func test_island_shaders_load() -> void:
	check(load("res://shaders/ground.gdshader") is Shader, "ground shader")
	check(load("res://shaders/sea.gdshader") is Shader, "sea shader")


func test_grid_is_hidden_except_during_placement() -> void:
	var terrain: IslandTerrain = IslandTerrain.new()
	terrain._ground = ShaderMaterial.new()
	terrain._ground.shader = preload("res://shaders/ground.gdshader")
	terrain.set_placing(false)
	check(is_zero_approx(float(terrain._ground.get_shader_parameter("grid_strength"))), "grid hidden at rest")
	terrain.set_placing(true)
	check(float(terrain._ground.get_shader_parameter("grid_strength")) > 0.0, "grid visible while placing")
	terrain.set_placing(false)
	check(is_zero_approx(float(terrain._ground.get_shader_parameter("grid_strength"))), "grid hidden after placement")
	terrain.free()


func test_forest_tints_and_tree_shapes_repeat_within_the_original_footprint() -> void:
	var tints: Array[Color] = []
	for i: int in 4:
		var tint := ShoreLife.tint(i)
		check(not tints.has(tint) and is_equal_approx(tint.a, 1.0), "distinct opaque tint")
		equal(tint, ShoreLife.tint(i + 4), "stable palette")
		tints.append(tint)
	var shapes: Array[Vector3] = []
	for i: int in 3:
		var shape := ShoreLife.tree_shape(i)
		check(shape[shape.min_axis_index()] > 0.85 and shape[shape.max_axis_index()] <= 1.0, "within original bounds")
		check(not shapes.has(shape), "distinct tree silhouettes")
		equal(shape, ShoreLife.tree_shape(i + 3), "repeatable shapes")
		shapes.append(shape)


func test_imported_grove_keeps_paint_and_repeatable_variation() -> void:
	var spots: Array[Vector3] = []
	for i: int in 40:
		spots.append(Vector3(i, 0, -i))
	var rng := RandomNumberGenerator.new()
	rng.seed = 20261223
	var forest := ShoreLife.plant(spots, rng)
	equal(forest.size(), ShoreLife.FOREST.size(), "one batch per original mesh")
	for kind: int in forest.size():
		var wood := forest[kind]
		var many := wood.multimesh
		var original := many.mesh.surface_get_material(0) as StandardMaterial3D
		var skin := wood.material_override as StandardMaterial3D
		equal(many.mesh, load(ShoreLife.FOLDER + (ShoreLife.FOREST[kind][0] as String) + ".res"), "imported mesh")
		check(many.use_colors and skin != null and skin.vertex_color_use_as_albedo, "instance tints %d" % kind)
		if skin != null:
			check(skin != original and not original.vertex_color_use_as_albedo, "does not mutate shared material")
			equal(skin.albedo_texture, original.albedo_texture, "same painted atlas")
	for wood: MultiMeshInstance3D in forest:
		wood.free()


func test_waterline_and_props_follow_every_expansion() -> void:
	var land := IslandTerrain.new()
	Settings.add_child(land)
	var shore := land.get_child(-1) as ShoreLife
	if shore == null:
		check(false, "missing imported shore")
		land.free()
		return
	equal(shore.get_child_count(), ShoreLife.PIECES.size(), "all original props")
	var center := Vector3(IslandTerrain.CENTER.x, 0, -IslandTerrain.CENTER.y)
	var start_water: float = land.sea().get_shader_parameter("shore_radius")
	for step: Catalog.LandStep in Catalog.p1().land_steps:
		land.grow(step.grid)
		var factor := float(step.grid) / Catalog.UNLOCKED_GRID
		var water: MeshInstance3D = land.get_child(1)
		var radius: float = land.sea().get_shader_parameter("shore_radius")
		var fraction := (radius / factor - IslandTerrain.HALF) / IslandTerrain.SHORE
		var beach := (land.get_child(0) as MeshInstance3D).mesh.surface_get_arrays(0)
		var vertices: PackedVector3Array = beach[Mesh.ARRAY_VERTEX]
		var first := 6 * IslandTerrain.SEGMENTS * 2
		var point := vertices[first].lerp(vertices[first + 1], fraction)
		check(is_equal_approx(point.y, water.position.y), "foam meets slope on grid %d" % step.grid)
		var low := LandRules.square(step.grid).position
		equal(land._ground.get_shader_parameter("unlocked"), Vector4(low.x, low.y, step.grid, step.grid), "build bounds")
		for i: int in shore.get_child_count():
			var info: Array = ShoreLife.PIECES[i]
			var piece := shore.get_child(i) as MeshInstance3D
			var angle := deg_to_rad(info[1] as float)
			# Trên đảo ban đầu, mọi vật đều đo từ mép cỏ. Sau đó bến và tàu đi theo nước.
			var shift := IslandTerrain.HALF * (factor - 1.0)
			if info[0] in ["ShoreDock", "Sailboat"]:
				shift = radius - start_water
			var reach := (IslandTerrain.HALF + shift) * IslandTerrain.reach(angle) + (info[2] as float)
			var at := center + Vector3(cos(angle) * reach, info[3] as float, sin(angle) * reach)
			check(piece.position.is_equal_approx(at), "%s grid %d" % [info[0], step.grid])
			check(piece.scale.is_equal_approx(Vector3.ONE * (info[5] as float)), "props stay same size")
			if info[0] == "ShoreDock":
				check(_spans_waterline(piece, water.position, radius), "dock spans the waterline on grid %d" % step.grid)
	land.free()


## Cùng đường bờ với shader biển, chỉ xét phần nổi của cầu và thuyền.
func _spans_waterline(dock: MeshInstance3D, water: Vector3, radius: float) -> bool:
	var points: PackedVector3Array = dock.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
	var limit := radius * radius * radius
	var on_sand := false
	var over_water := false
	for vertex: Vector3 in points:
		var p := dock.transform * vertex - water
		if p.y <= 0.0:
			continue
		var side := pow(absf(p.x), 3.0) + pow(absf(p.z), 3.0)
		on_sand = on_sand or side < limit
		over_water = over_water or side > limit
		if on_sand and over_water:
			return true
	return false
