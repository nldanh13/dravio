extends TestCase


func test_every_piece_of_land_fits_the_shader() -> void:
	var catalog: WorldCatalog = WorldCatalog.p2()
	var land: int = catalog.routes.filter(func(route: WorldCatalog.Route) -> bool: return not route.sea).size()
	check(catalog.pois.size() + land <= IsleChart.MOST, "the world map needs %d pieces" % (catalog.pois.size() + land))


func test_every_region_has_its_own_shore() -> void:
	var seen: Dictionary[String, bool] = {}
	for stage: PveCatalog.Stage in PveCatalog.p1().stages:
		seen[stage.environment] = true
	for look: Dictionary in [BattleShore.SAND, BattleShore.GRASS, BattleShore.SIDES] as Array[Dictionary]:
		equal(look.size(), seen.size(), "one entry per region")
		for place: String in seen:
			check(look.has(place), place + " has no entry")
	for place: String in seen:
		var shore: BattleShore = BattleShore.new(place)
		equal(shore.get_child_count(), 3, "ground, one merged mesh and the region's own scenery")
		var scenery: MultiMesh = (shore.get_child(2) as MultiMeshInstance3D).multimesh
		check(scenery.mesh != null and scenery.instance_count >= 2, place + " has its own scenery")
		var triangles: int = ((shore.get_child(1) as MeshInstance3D).mesh.get_faces().size() + scenery.mesh.get_faces().size() * scenery.instance_count) / 3
		check(triangles < 18000, "%s has %d triangles" % [place, triangles])
		shore.free()


func test_the_chart_is_drawn_once_and_not_too_wide() -> void:
	var chart: IsleChart = IsleChart.new()
	Session.add_child(chart)
	chart.paint(Vector2(4000, 1000), [Vector4(100, 100, 200, 100)], [Color.GREEN], 40.0)
	equal(chart.size, Vector2i(1600, 400), "keeps the shape within the widest picture")
	equal(chart.render_target_update_mode, SubViewport.UPDATE_ONCE, "a still picture")
	chart.free()
