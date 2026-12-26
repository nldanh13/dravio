extends TestCase
## Rồng chọc phá nhau: mỗi hệ một trò, con bị cháy phải đi kiếm nước.

const STEP: float = 1.0 / 30
const JOKERS: Dictionary[String, String] = {
	"fire": "DRG_006", "water": "DRG_016", "ice": "DRG_015", "lightning": "DRG_008", "wind": "DRG_003",
	"earth": "DRG_011", "dark": "DRG_004", "light": "DRG_009",
}


class Scene extends RefCounted:
	var host := SubViewport.new()
	var camera := IslandCamera.new()
	var terrain := IslandTerrain.new()
	var paths := IslandPaths.new()
	var herd: Dictionary[String, DragonView] = {}
	var pranks: DragonPranks

	func _init() -> void:
		var state := IslandState.new()
		host.own_world_3d = true
		host.size = Vector2i(1600, 720)
		Session.add_child(host)
		host.add_child(camera)
		host.add_child(terrain)
		terrain.grow(LandRules.grid(state))
		paths.refresh(state)
		var sounds := NearSounds.new(camera, herd, null)
		host.add_child(sounds)
		pranks = DragonPranks.new(camera, terrain, paths, herd, null, sounds)
		host.add_child(pranks)

	func add(species: String, offset: Vector3) -> DragonView:
		var dragon := DragonState.new()
		dragon.id = "%s_%d" % [species, herd.size()]
		dragon.species_id = species
		dragon.age = DragonState.Age.ADULT
		dragon.energy = 100
		var view := DragonView.new(dragon, IslandCamera.CENTER, paths, herd)
		herd[dragon.id] = view
		view.roaming = true
		host.add_child(view)
		view.position = IslandCamera.CENTER + offset
		view._halt()
		view._walk = null
		view._rest.start(600)
		view._gesture_ends = 0
		view.model().play(&"idle")
		return view

	## Chạy trò tới khi xong. [param watch] được gọi sau mỗi nhịp.
	func finish(watch: Callable = Callable()) -> void:
		for i: int in 3000:
			var busy := pranks.is_busy()
			if busy and pranks._play.steps != null and pranks._play.steps.is_valid():
				pranks._play.steps.custom_step(STEP)
			for view: DragonView in herd.values() as Array[DragonView]:
				if view.held and view._walk != null and view._walk.is_valid():
					view._walk.custom_step(STEP)
				var dip := DragonDip.of(view)
				if dip != null and dip.phase != DragonDip.Phase.WAIT:
					busy = true
					dip._process(STEP)
				var fire := Burning.of(view)
				if fire != null:
					fire._process(STEP)
			if watch.is_valid():
				watch.call()
			if not busy:
				return


func test_every_element_has_a_prank_that_ends_well() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	for element: String in JOKERS:
		var scene := Scene.new()
		var joker := scene.add(JOKERS[element], Vector3.ZERO)
		var victim := scene.add("DRG_001", Vector3(2.6, 0, 0))
		equal(joker.model().element(), element, "%s is what it says" % element)
		scene.pranks.start(joker, victim)
		check(joker.held and victim.held and scene.pranks.is_busy(), "%s: both are busy" % element)
		scene.finish()
		check(not joker.held and not victim.held and not scene.pranks.is_busy(), "%s: both go back to their life" % element)
		check(Burning.of(victim) == null, "%s: nothing burns any more" % element)
		check(is_zero_approx(victim.position.y) and victim.model().position.is_zero_approx(), "%s: feet on the grass" % element)
		check(scene.paths.is_free(IslandPaths.cell_of(victim.position)), "%s: on free ground" % element)
		scene.host.free()
	Settings.reduced_motion = before


func test_a_burning_dragon_runs_to_the_sea() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var scene := Scene.new()
	var joker := scene.add("DRG_006", Vector3.ZERO)
	var victim := scene.add("DRG_001", Vector3(2.6, 0, 0))
	var seen: Dictionary[String, bool] = {}
	scene.pranks.start(joker, victim)
	scene.finish(func() -> void:
		var dip := DragonDip.of(victim)
		var burning := Burning.of(victim) != null
		if burning and victim._walk != null:
			seen["runs burning"] = true
		if dip != null and dip.phase == DragonDip.Phase.LEAP and burning:
			seen["leaps burning"] = true
		if dip != null and dip.phase >= DragonDip.Phase.UNDER:
			seen["under"] = true
			if burning:
				seen["burns under water"] = true)
	check(seen.has("runs burning") and seen.has("leaps burning") and seen.has("under"), "runs, leaps and dives: %s" % [seen.keys()])
	check(not seen.has("burns under water"), "the sea puts it out")
	scene.host.free()
	Settings.reduced_motion = before


func test_a_water_dragon_nearby_puts_the_fire_out() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var scene := Scene.new()
	var joker := scene.add("DRG_006", Vector3.ZERO)
	var victim := scene.add("DRG_001", Vector3(2.6, 0, 0))
	var helper := scene.add("DRG_016", Vector3(2.6, 0, -6))
	var seen: Dictionary[String, bool] = {}
	scene.pranks.start(joker, victim)
	scene.finish(func() -> void:
		if helper.held:
			seen["helps"] = true
		if DragonDip.of(victim) != null:
			seen["sea"] = true)
	check(seen.has("helps") and not seen.has("sea"), "asks the water dragon, not the sea")
	check(Burning.of(victim) == null and not helper.held and not victim.held, "out, and everybody is free")
	scene.host.free()
	Settings.reduced_motion = before


func test_a_water_dragon_does_not_burn_and_spits_back() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var scene := Scene.new()
	var joker := scene.add("DRG_006", Vector3.ZERO)
	var victim := scene.add("DRG_016", Vector3(2.8, 0, 0))
	var seen: Dictionary[String, bool] = {}
	scene.pranks.start(joker, victim)
	scene.finish(func() -> void:
		if Burning.of(victim) != null:
			seen["burns"] = true
		if joker.model().find_child("Clips", true, false).get("current_animation") == "shake_dry":
			seen["wet joker"] = true)
	check(not seen.has("burns") and seen.has("wet joker"), "the joker gets wet instead")
	scene.host.free()
	Settings.reduced_motion = before


func test_lifting_a_dragon_stops_the_prank() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var scene := Scene.new()
	var joker := scene.add("DRG_015", Vector3.ZERO)
	var victim := scene.add("DRG_001", Vector3(2.6, 0, 0))
	scene.pranks.start(joker, victim)
	while scene.pranks._play.ice == null:
		scene.pranks._play.steps.custom_step(STEP)
	var dip := DragonDip.new(victim, scene.terrain, scene.paths)
	victim.add_child(dip)
	dip.set_process(false)
	dip.lift(scene.camera)
	scene.pranks._play._process(STEP)
	check(not scene.pranks.is_busy() and not joker.held, "the joker is free again")
	check(victim.held and dip.phase == DragonDip.Phase.HELD, "the other one stays in hand")
	check(victim.get_children().all(func(child: Node) -> bool: return not child is IceBlock or child.is_queued_for_deletion()), "no ice left behind")
	scene.host.free()
	Settings.reduced_motion = before


func test_dropping_a_dragon_next_to_another_starts_a_prank() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var scene := Scene.new()
	var joker := scene.add("DRG_006", Vector3.ZERO)
	var near := scene.add("DRG_004", Vector3(2.2, 0, 0))
	var wood := scene.add("DRG_001", Vector3(-2.8, 0, 0))
	scene.pranks.provoke(joker)
	check(wood.held and not near.held, "fire picks the wood dragon")
	scene.pranks._stop()
	check(not wood.held and not joker.held, "stopped cleanly")
	Settings.reduced_motion = true
	for view: DragonView in [joker, near, wood] as Array[DragonView]:
		view._halt()
		view._walk = null
	scene.pranks.provoke(joker)
	check(not scene.pranks.is_busy(), "reduced motion: no pranks")
	scene.host.free()
	Settings.reduced_motion = before


## Luồng trên đảo dùng chung hình và màu với hơi thở trong trận, dừng ở chỗ trúng rồi tự dọn.
func test_the_stream_reaches_the_target_and_cleans_up() -> void:
	var scene := Scene.new()
	var joker := scene.add("DRG_006", Vector3.ZERO)
	var to := joker.position + Vector3(2.5, 0.6, 0)
	var stream := PrankStream.pour(scene.pranks, joker, to, 0.5)
	var paint: ShaderMaterial = stream.material_override
	equal(paint.get_shader_parameter(&"color"), FxLibrary.main().style("fire").color, "same colour as in battle")
	var hit := stream.transform * Vector3(PrankStream.CONTACT * 2.0 - 1.0, 0, 0)
	check(hit.distance_to(to) < 0.01, "the hit point sits on the target")
	stream._process(0.5 + PrankStream.FADE)
	check(stream.is_queued_for_deletion(), "gone after the breath")
	scene.host.queue_free()


## Bố mẹ được gọi về tổ giữa lúc bị chọc: thôi trò, tới nơi rồi mới chơi tiếp.
func test_a_call_to_the_nest_ends_the_prank() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var scene := Scene.new()
	var joker := scene.add("DRG_015", Vector3.ZERO)
	var victim := scene.add("DRG_001", Vector3(2.6, 0, 0))
	scene.pranks.start(joker, victim)
	var spot := victim.position + Vector3(2.0, 0, 0)
	var came: Array[bool] = [false]
	victim.come_to(spot, func() -> void: came[0] = true)
	check(victim.held and victim.is_awaited(), "the call waits while the prank holds it")
	scene.pranks._play._process(STEP)
	check(not scene.pranks.is_busy() and not joker.held and not victim.held, "the prank gives way")
	check(victim._is_walking() and not victim.is_playful(), "it is on its way and nobody can stop it to play")
	for i: int in 600:
		if victim._walk != null and victim._walk.is_valid():
			victim._walk.custom_step(STEP)
	check(came[0] and victim.position.distance_to(spot) < 0.1, "it arrives")
	check(not victim.is_awaited(), "the call is answered once")
	scene.host.free()
	Settings.reduced_motion = before


func test_a_dragon_leaving_the_island_ends_the_prank() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	for by_step: bool in [true, false]:
		var scene := Scene.new()
		var joker := scene.add("DRG_015", Vector3.ZERO)
		var victim := scene.add("DRG_001", Vector3(2.6, 0, 0))
		scene.pranks.start(joker, victim)
		for i: int in 600:
			if scene.pranks._play.ice != null:
				break
			scene.pranks._play.steps.custom_step(STEP)
		check(scene.pranks._play.ice != null, "the victim is frozen")
		scene.herd.erase(victim.dragon_id)
		victim.free()
		if by_step:
			scene.pranks._play.steps.custom_step(60.0)
		else:
			scene.pranks._play._process(STEP)
		check(not scene.pranks.is_busy() and not joker.held, "the joker goes back to its life")
		scene.host.free()
	Settings.reduced_motion = before
