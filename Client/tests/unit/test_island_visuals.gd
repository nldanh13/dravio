extends TestCase


func test_waterline_matches_beach_slope() -> void:
	var radius: float = IslandTerrain.waterline_radius()
	check(radius > IslandTerrain.HALF and radius < IslandTerrain.HALF + IslandTerrain.SHORE, "water meets the beach")
	var progress: float = (radius - IslandTerrain.HALF) / IslandTerrain.SHORE
	var height: float = lerpf(IslandTerrain.BEACH_START_Y, -IslandTerrain.DEPTH, progress)
	check(is_equal_approx(height, -IslandTerrain.WATER_DEPTH), "foam follows actual waterline")


func test_scatter_palette_is_deterministic_and_opaque() -> void:
	var base: Color = Color("779b4c")
	equal(IslandTerrain.scatter_color(base, 0), base, "base tint")
	var colors: Array[Color] = []
	for i: int in 4:
		var tint: Color = IslandTerrain.scatter_color(base, i)
		check(not colors.has(tint), "distinct tint %d" % i)
		check(is_equal_approx(tint.a, 1.0), "opaque batch")
		equal(tint, IslandTerrain.scatter_color(base, i + 4), "stable palette")
		colors.append(tint)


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


func test_crown_variants_keep_horizontal_bounds() -> void:
	for upper: bool in [false, true]:
		var limit: float = 1.0 if upper else 1.5
		var shapes: Array[Vector3] = []
		for i: int in 3:
			var shape: Vector3 = IslandTerrain.crown_scale(i, upper)
			check(shape.x > 0.0 and shape.y > 0.0 and shape.z > 0.0, "positive crown dimensions")
			check(shape.x <= limit and shape.z <= limit, "no larger horizontal extent")
			check(not shapes.has(shape), "distinct crown silhouette")
			equal(IslandTerrain.crown_scale(i + 3, upper), shape, "deterministic silhouette")
			shapes.append(shape)


func test_crown_pair_shares_tree_tint() -> void:
	var base: Color = Color("779b4c")
	for i: int in 4:
		var tint: Color = IslandTerrain.scatter_color(base, i)
		equal(IslandTerrain.crown_color(base, i * 2), tint, "lower crown")
		equal(IslandTerrain.crown_color(base, i * 2 + 1), tint.lightened(0.06), "upper crown")
