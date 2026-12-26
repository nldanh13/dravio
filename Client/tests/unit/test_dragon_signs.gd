extends TestCase
## Dấu trên đầu rồng: ai có, và có dấu nào.


func _dragon(id: String, satiety: int, energy: int = 100, health: int = 100) -> DragonState:
	var dragon: DragonState = DragonState.new()
	dragon.id = id
	dragon.species_id = "DRG_001"
	dragon.satiety = satiety
	dragon.energy = energy
	dragon.health = health
	return dragon


func test_a_healthy_dragon_has_none() -> void:
	equal(MoodRules.sign_of(_dragon("a", 25, 20, PveRules.MIN_HEALTH), false), "")
	equal(MoodRules.sign_of(_dragon("a", 24, 5, 5), true), "hungry", "one sign each, hunger first")
	equal(MoodRules.sign_of(_dragon("a", 80, 19, 5), false), "tired")
	equal(MoodRules.sign_of(_dragon("a", 80, 80, PveRules.MIN_HEALTH - 1), false), "sick")
	equal(MoodRules.sign_of(_dragon("a", 80), true), "evolved")
	for id: String in ["hungry", "tired", "sick", "evolved"]:
		check(Art.sign_of(id) != null, "a picture for " + id)


func test_a_neglected_herd_shows_the_most_urgent_ones() -> void:
	var state: IslandState = IslandState.new()
	for i: int in 10:
		state.dragons.append(_dragon("tired%d" % i, 80, 5))
	for i: int in 10:
		state.dragons.append(_dragon("hungry%d" % i, 5))
	var ids: Array[String] = []
	for dragon: DragonState in state.dragons:
		ids.append(dragon.id)
	var shown: Dictionary[String, String] = DragonSigns.wanted(state, 0, ids)
	equal(shown.size(), DragonSigns.MOST)
	equal(shown.values().count("hungry"), 10, "every hungry one is there")


func test_hidden_dragons_do_not_use_up_the_signs() -> void:
	var state := IslandState.new()
	for i: int in DragonSigns.MOST:
		state.dragons.append(_dragon("hidden%d" % i, 5))
	var visible := _dragon("visible", 15)
	state.dragons.append(visible)
	var herd: Dictionary[String, DragonView] = {}
	var signs := DragonSigns.new(herd)
	var paths := IslandPaths.new()
	paths.refresh(state)
	var view := DragonView.new(visible, Vector3(30.5, 0, -30.5), paths, herd)
	herd[visible.id] = view
	signs.refresh(state)
	equal(signs._signs.keys(), [visible.id], "only the dragon on the island gets a sign")
	herd.clear()
	signs.refresh(state)
	check(signs._signs.is_empty(), "the last sign goes away when its dragon is hidden")
	herd[visible.id] = view
	signs.refresh(state)
	equal(signs._signs.keys(), [visible.id], "the sign comes back when shown again")
	view.free()


func test_overlapping_signs_pick_the_nearest_visible_center() -> void:
	var host := SubViewport.new()
	host.own_world_3d = true
	host.size = Vector2i(1280, 720)
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var state := IslandState.new()
	state.dragons.assign([_dragon("hungry", 15), _dragon("sick", 90, 100, 35)])
	var paths := IslandPaths.new()
	paths.refresh(state)
	var herd: Dictionary[String, DragonView] = {}
	for dragon: DragonState in state.dragons:
		var view := DragonView.new(dragon, IslandCamera.CENTER, paths, herd)
		herd[dragon.id] = view
		host.add_child(view)
	# Rồng đi ngang nhau. Dấu đói được treo trước, tâm trái tim nằm trong vùng chạm của nó.
	herd["hungry"].position = IslandCamera.CENTER
	herd["sick"].position = IslandCamera.CENTER + camera.basis.x * 0.5
	var signs := DragonSigns.new(herd)
	signs.refresh(state)
	signs.fit(camera)
	var fruit := camera.unproject_position(signs._signs["hungry"].global_position)
	var heart := camera.unproject_position(signs._signs["sick"].global_position)
	check(fruit.distance_to(heart) < DragonSigns._side(camera) * 0.5, "the two signs overlap")
	check(signs.at(heart, camera) == herd["sick"].target(), "tap the heart")
	check(signs.at(fruit.lerp(heart, 0.7), camera) == herd["sick"].target(), "closer to the heart")
	check(signs.at(fruit.lerp(heart, 0.3), camera) == herd["hungry"].target(), "closer to the fruit")
	herd["hungry"].hide()
	check(signs.at(fruit, camera) == herd["sick"].target(), "ignore the hidden sign")
	check(signs.at(heart + Vector2(0, 35), camera) == null, "outside both signs")
	camera.restore(Vector3(32, -32, IslandCamera.FAR_DISTANCE))
	signs.fit(camera)
	check(signs.at(camera.unproject_position(signs._signs["sick"].global_position), camera) == null, "overview")
	host.free()
