extends TestCase
## Nắm kéo rồng, thả xuống biển hoặc trên đất.

const STEP: float = 1.0 / 30


class Scene extends RefCounted:
	var host := SubViewport.new()
	var camera := IslandCamera.new()
	var terrain := IslandTerrain.new()
	var paths := IslandPaths.new()
	var herd: Dictionary[String, DragonView] = {}
	var dragon := DragonState.new()
	var view: DragonView
	var sounds: PackedStringArray = []

	func _init(state: IslandState) -> void:
		host.own_world_3d = true
		host.size = Vector2i(1600, 720)
		Session.add_child(host)
		host.add_child(camera)
		host.add_child(terrain)
		terrain.grow(LandRules.grid(state))
		paths.refresh(state)
		dragon.id = "one"
		dragon.species_id = "DRG_001"
		dragon.age = DragonState.Age.ADULT
		dragon.energy = 100
		view = DragonView.new(dragon, IslandCamera.CENTER, paths, herd)
		herd["one"] = view
		view.roaming = true
		host.add_child(view)

	func lift() -> DragonDip:
		var dip := DragonDip.of(view)
		if dip == null:
			dip = DragonDip.new(view, terrain, paths)
			dip.sounded.connect(func(sound: String) -> void: sounds.append(sound))
			view.add_child(dip)
			dip.set_process(false)
		dip.lift(camera)
		return dip

	## Kéo tới [param spot] rồi buông.
	func drop(spot: Vector3) -> DragonDip:
		var dip := lift()
		camera.pulled.emit(spot)
		for i: int in 40:
			dip._process(STEP)
		camera.let_go.emit()
		return dip

	## Chạy tới khi rồng về, trả về các chặng đã qua.
	func finish(dip: DragonDip) -> Array[int]:
		var seen: Array[int] = []
		for i: int in 1200:
			if not view.held:
				break
			if seen.is_empty() or seen[-1] != dip.phase:
				seen.append(dip.phase)
			dip._process(STEP)
		return seen


func _sea(scene: Scene, degrees: float) -> Vector3:
	return scene.terrain.at_ring(deg_to_rad(degrees), IslandTerrain.waterline_radius() + 5.0)


func test_a_dragon_dropped_in_the_sea_swims_back_and_shakes_dry() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var scene := Scene.new(IslandState.new())
	var dip := scene.drop(_sea(scene, 95))
	check(scene.view.held and not scene.view.is_idle() and not scene.view.can_be_petted(), "nobody else plays with a falling dragon")
	var phases := scene.finish(dip)
	equal(phases, [DragonDip.Phase.FALL, DragonDip.Phase.UNDER, DragonDip.Phase.RISE, DragonDip.Phase.SWIM, DragonDip.Phase.RUN, DragonDip.Phase.SHAKE, DragonDip.Phase.HOME] as Array[int], "the whole trip in order")
	equal(scene.sounds, PackedStringArray(["splash", "shake"]), "one splash, one shake")
	check(not scene.view.held and scene.view.visible, "back to its own life")
	check(scene.paths.is_free(IslandPaths.cell_of(scene.view.position)), "on free ground")
	check(is_zero_approx(scene.view.position.y) and is_zero_approx(scene.view.floor_y), "feet on the grass")
	check(scene.view.model().position.is_zero_approx() and scene.view.model().quaternion.is_equal_approx(Quaternion.IDENTITY), "standing straight")
	check(DragonDip.of(scene.view) == null, "a new lift starts afresh")
	scene.host.free()
	Settings.reduced_motion = before


func test_every_side_of_the_island_has_a_way_ashore() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	var steps := Catalog.p1().land_steps
	for land: int in [0, steps.size() - 1] as Array[int]:
		state.land_step = land
		var scene := Scene.new(state)
		var things := scene.terrain.shore_things()
		for side: int in 24:
			var dip := scene.lift()
			var from := dip._clear_of_boats(_sea(scene, side * 15.0))
			check(dip.is_sea(from), "side %d is sea" % side)
			dip._find_way_ashore(from)
			check(scene.paths.is_free(IslandPaths.cell_of(dip._home)), "side %d ends on free ground" % side)
			check(scene.terrain.height_at(dip._sand) > DragonDip.WATER, "side %d shakes on dry sand" % side)
			check(DragonDip._is_clear(from, dip._sand, things) and DragonDip._is_clear(dip._sand, dip._home, things), "side %d, land %d runs into something" % [side, land])
		scene.host.free()
	Settings.reduced_motion = before


func test_a_dragon_dropped_on_land_stands_on_free_ground() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	var scene := Scene.new(state)
	var hall := state.building_of_type(IslandState.HQ)
	var phases := scene.finish(scene.drop(Vector3(hall.x + 1.5, 0, -(hall.y + 1.5))))
	equal(phases, [DragonDip.Phase.FALL] as Array[int], "no swim")
	check(scene.sounds.is_empty(), "no splash")
	check(scene.paths.is_free(IslandPaths.cell_of(scene.view.position)), "not inside the hall")
	phases = scene.finish(scene.drop(scene.terrain.at_ring(deg_to_rad(100), IslandTerrain.HALF + 1.0)))
	equal(phases, [DragonDip.Phase.FALL, DragonDip.Phase.HOME] as Array[int], "dry sand: run in without shaking")
	scene.host.free()
	Settings.reduced_motion = before


func test_news_from_the_server_does_not_cut_the_swim_short() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var scene := Scene.new(IslandState.new())
	var dip := scene.drop(_sea(scene, 95))
	while dip.phase != DragonDip.Phase.SWIM:
		dip._process(STEP)
	var at := scene.view.position
	scene.view.refresh(scene.dragon, MoodRules.Mood.ASLEEP)
	scene.view.reroute()
	scene.view.eat()
	scene.view.cheer()
	scene.view._next()
	equal(scene.view.position, at, "still in the water")
	equal(scene.view.clips().current_animation, "swim", "still swimming")
	# Vớt lên giữa chừng rồi thả lại.
	equal(scene.lift(), dip, "the same dragon is caught again")
	equal(dip.phase, DragonDip.Phase.HELD, "back in hand")
	camera_release(scene)
	scene.finish(dip)
	check(not scene.view.held, "free at last")
	check(scene.view._is_walking(), "sleepy, so it heads for bed")
	scene.host.free()
	Settings.reduced_motion = before


func camera_release(scene: Scene) -> void:
	scene.camera.let_go.emit()
	check(scene.camera.pulled.get_connections().is_empty(), "stops following the finger")


func test_reduced_motion_puts_the_dragon_ashore_at_once() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = true
	var scene := Scene.new(IslandState.new())
	scene.drop(_sea(scene, 95))
	check(not scene.view.held and scene.sounds.is_empty(), "no fall, no splash")
	check(scene.paths.is_free(IslandPaths.cell_of(scene.view.position)), "on free ground")
	scene.host.free()
	Settings.reduced_motion = before


func test_camera_tells_where_the_finger_pulls_and_when_it_lets_go() -> void:
	var host := SubViewport.new()
	host.own_world_3d = true
	host.size = Vector2i(1600, 720)
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var dragon := WorldTarget.new(WorldTarget.Kind.DRAGON, "one", Vector3.ONE * 1.5)
	dragon.position = IslandCamera.CENTER
	host.add_child(dragon)
	camera.hold = func(target: WorldTarget) -> bool: return target == dragon
	var points: Array[Vector3] = []
	var drops: Array[bool] = []
	camera.pulled.connect(func(ground: Vector3) -> void: points.append(ground))
	camera.let_go.connect(func() -> void: drops.append(true))
	var start := camera.view()
	var finger := InputEventScreenTouch.new()
	finger.position = Vector2(800, 360)
	finger.pressed = true
	camera._on_touch(finger)
	check(drops.is_empty(), "nothing in hand yet")
	camera._lifting = false
	camera._dragging = true
	camera._carrying = true
	var drag := InputEventScreenDrag.new()
	drag.position = Vector2(900, 400)
	camera._on_drag(drag)
	equal(points.size(), 1, "one move, one point")
	check(points[0].distance_to(camera.ground_at(drag.position)) < 0.001, "right under the finger")
	equal(camera.view(), start, "the island stays put")
	finger = InputEventScreenTouch.new()
	finger.position = drag.position
	camera._on_touch(finger)
	equal(drops.size(), 1, "let go once")
	host.free()
