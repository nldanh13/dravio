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
