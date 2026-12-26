extends TestCase


func test_every_piece_of_land_fits_the_shader() -> void:
	var catalog: WorldCatalog = WorldCatalog.p2()
	var land: int = catalog.routes.filter(func(route: WorldCatalog.Route) -> bool: return not route.sea).size()
	check(catalog.pois.size() + land <= IsleChart.MOST, "the world map needs %d pieces" % (catalog.pois.size() + land))
	check(PveCatalog.p1().stages.size() <= IsleChart.MOST, "the stage map needs one piece per stage")


func test_every_region_has_its_own_ground() -> void:
	var seen: Dictionary[String, bool] = {}
	for stage: PveCatalog.Stage in PveCatalog.p1().stages:
		check(StageMap.SOIL.has(stage.environment), stage.id + " has no ground colour")
		seen[stage.environment] = true
	equal(seen.size(), StageMap.SOIL.size(), "no ground colour is left over")


func test_the_chart_is_drawn_once_and_not_too_wide() -> void:
	var chart: IsleChart = IsleChart.new()
	Session.add_child(chart)
	chart.paint(Vector2(4000, 1000), [Vector4(100, 100, 200, 100)], [Color.GREEN], 40.0)
	equal(chart.size, Vector2i(1600, 400), "keeps the shape within the widest picture")
	equal(chart.render_target_update_mode, SubViewport.UPDATE_ONCE, "a still picture")
	chart.free()
