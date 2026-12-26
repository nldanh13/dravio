extends TestCase
## Khi nào dùng vệt bóng mờ thay cho bóng nắng.


func test_weak_phones_always_and_middling_ones_with_a_big_herd() -> void:
	check(SoftShades.needed("low", 1, false), "The low level draws no sun shadows, so dragons need a soft one")
	check(not SoftShades.needed("medium", SoftShades.FEW, false), "A small herd keeps its real shadows")
	check(SoftShades.needed("medium", SoftShades.FEW + 1, false), "A big herd is too heavy for real shadows")
	check(not SoftShades.needed("high", 40, false), "A strong phone always draws real shadows")
	check(SoftShades.needed("high", 1, true), "A software renderer draws no sun shadows")


func test_shade_is_as_long_as_the_dragon() -> void:
	var small: DragonModel = DragonModel.new("DRG_001", DragonState.Age.BABY)
	var big: DragonModel = DragonModel.new("DRG_001", DragonState.Age.ADULT)
	check(SoftShades.footprint(small).y < SoftShades.footprint(big).y, "A baby should have a smaller shade")
	check(SoftShades.footprint(big).x < SoftShades.footprint(big).y, "A dragon is longer than it is wide")
	small.free()
	big.free()


func test_shade_follows_the_growing_model_through_the_bounce() -> void:
	var model := DragonModel.new("DRG_001", DragonState.Age.JUVENILE)
	var full := SoftShades.footprint(model)
	var start := DragonModel.AGE_SIZE[DragonState.Age.BABY] / DragonModel.AGE_SIZE[DragonState.Age.JUVENILE]
	for factor: float in [start, lerpf(start, 1.0, 0.5), 1.015, 1.0]:
		model.scale = Vector3.ONE * factor
		check(SoftShades.footprint(model).is_equal_approx(full * factor), "shade at scale %s" % factor)
	model.free()


func test_island_uses_one_shadow_per_dragon_as_the_herd_and_quality_change() -> void:
	var previous := Settings.quality
	var paths := IslandPaths.new()
	var herd: Dictionary[String, DragonView] = {}
	var people := IslandPeople.new(paths, herd)
	var shades := SoftShades.new(herd, people)
	Settings.add_child(people)
	Settings.add_child(shades)
	for i: int in SoftShades.FEW + 1:
		var dragon := DragonState.new()
		dragon.id = str(i)
		dragon.species_id = "DRG_001" if i == 0 else "DRG_002"
		herd[dragon.id] = DragonView.new(dragon, Vector3.ZERO, paths, herd)
		Settings.add_child(herd[dragon.id])
	var shadow := herd["0"].model().find_child("Contact", true, false) as MeshInstance3D
	Settings.quality = PaceKeeper.MEDIUM
	shades.refresh()
	check(shades.visible and not shadow.visible, "Large herd uses the shared shade alone")
	var last := str(SoftShades.FEW)
	herd[last].free()
	herd.erase(last)
	shades.refresh()
	equal(shadow.visible, not Gpu.is_software(), "Small herd restores contact on hardware")
	Settings.quality = PaceKeeper.LOW
	Settings.changed.emit()
	check(shades.visible and not shadow.visible, "Low quality returns to the shared shade")
	Settings.quality = PaceKeeper.HIGH
	Settings.changed.emit()
	equal(shadow.visible, not Gpu.is_software(), "High quality restores contact on hardware")
	for view: DragonView in herd.values() as Array[DragonView]:
		view.free()
	shades.free()
	people.free()
	Settings.quality = previous
	Settings.changed.emit()
