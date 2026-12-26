extends TestCase
## Tiếng bước chân, gõ búa và vuốt rồng quanh chỗ đang nhìn.


func test_every_sound_has_a_file() -> void:
	for sound: String in NearSounds.NAMES:
		check(ResourceLoader.exists(NearSounds.FOLDER + sound + ".ogg"), "missing " + sound)


func test_far_away_is_silent() -> void:
	check(NearSounds.loudness(0.0, IslandCamera.NEAR_DISTANCE) > 0.99, "loudest at the middle, up close")
	check(NearSounds.loudness(0.0, 50.0) < NearSounds.loudness(0.0, 30.0), "quieter when the camera backs off")
	check(NearSounds.loudness(5.0, 30.0) < NearSounds.loudness(1.0, 30.0), "quieter to the side")
	equal(NearSounds.loudness(0.0, IslandCamera.FAR_DISTANCE), 0.0)
	equal(NearSounds.loudness(40.0, 30.0), 0.0)


func test_each_step_sounds_once() -> void:
	var beats: PackedFloat32Array = NearSounds.BEATS[&"walk"]
	var steps: int = 0
	var before: float = 0.0
	for frame: int in range(1, 301):
		var now: float = fmod(frame * 0.0333, 1.0)
		if NearSounds.passed(beats, before, now):
			steps += 1
		before = now
	# 300 khung là gần tròn 10 vòng, mỗi vòng hai bước.
	check(steps in [19, 20], "steps: %d" % steps)
	check(not NearSounds.passed(beats, 0.3, 0.3), "standing still is quiet")
	check(NearSounds.passed([0.05], 0.98, 0.1), "a beat just after the loop point")


func test_restarting_a_pet_does_not_sound_the_skipped_stroke() -> void:
	var reduced := Settings.reduced_motion
	Settings.reduced_motion = false
	var herd: Dictionary[String, DragonView] = {}
	var paths := IslandPaths.new()
	var people := IslandPeople.new(paths, herd)
	Settings.add_child(people)
	var camera := IslandCamera.new()
	people.add_child(camera)
	camera.restore(Vector3(32, -32, IslandCamera.NEAR_DISTANCE))
	var leader := PersonView.new(PersonModel.Look.LEADER_M, paths, IslandCamera.CENTER)
	people.add_child(leader)
	var near := NearSounds.new(camera, herd, people)
	people.add_child(near)
	var heard: PackedStringArray = []
	near.heard.connect(func(sound: String) -> void: heard.append(sound))
	leader.model.play(&"pet")
	leader.model.clips().advance(0.8)
	near._follow(leader)
	# Đổi sang con thứ hai trước nhịp vuốt cuối của con thứ nhất.
	leader.model.play(&"pet")
	leader.model.clips().advance(0.1)
	near._follow(leader)
	check(heard.is_empty(), "no stroke at the restart")
	leader.model.clips().advance(0.45)
	near._follow(leader)
	equal(heard, PackedStringArray(["stroke"]), "one stroke when the hand reaches the new dragon")
	leader.model.clips().advance(0.65)
	near._follow(leader)
	equal(heard.size(), 2, "keep the second stroke of the new gesture")
	near._silence()
	people.free()
	Settings.reduced_motion = reduced


func test_beats_belong_to_real_clips() -> void:
	for clip: StringName in NearSounds.BEATS:
		var known: bool = PersonModel.LENGTHS.has(clip)
		for library: String in DragonModel.CLIPS:
			known = known or (load(DragonModel.FOLDER + library) as AnimationLibrary).has_animation(clip)
		check(known, "nobody plays " + clip)


func test_dragons_step_by_their_build() -> void:
	var heard: Dictionary[String, bool] = {}
	for species: Catalog.Species in Catalog.p1().species_list:
		var grown: String = DragonView.footfall(species, DragonState.Age.ADULT)
		check(DragonView.footfall(species, DragonState.Age.BABY) != "stomp", species.id + " is a baby")
		heard[grown] = true
	equal(heard.size(), 3, "paws, stomps and slithers are all used")


func test_near_steps_stop_between_listener_updates() -> void:
	var old_host := Router._host
	var factories := Router._factories.duplicate()
	var reduced := Settings.reduced_motion
	Settings.reduced_motion = false
	var host := Control.new()
	Settings.add_child(host)
	Router.setup(host)
	Router.register("near_test", Control.new)
	var camera := IslandCamera.new()
	host.add_child(camera)
	camera.restore(Vector3(32, -32, IslandCamera.NEAR_DISTANCE))
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var dragon := DragonState.new()
	dragon.id = "one"
	dragon.species_id = "DRG_001"
	dragon.age = DragonState.Age.ADULT
	var herd: Dictionary[String, DragonView] = {}
	var view := DragonView.new(dragon, IslandCamera.CENTER, paths, herd)
	herd[dragon.id] = view
	host.add_child(view)
	var people := IslandPeople.new(paths, herd)
	host.add_child(people)
	var near := NearSounds.new(camera, herd, people)
	host.add_child(near)
	var heard: PackedStringArray = []
	near.heard.connect(func(sound: String) -> void: heard.append(sound))
	var player := view.clips()
	player.play(&"walk", 0.0)
	var step := func(part: float) -> void:
		player.seek(player.current_animation_length * part, true)
		near._process(0.02)

	# Nhịp ở 1/4 và 3/4 vòng. Tất cả thay đổi đều đến trước lần chọn lại sau 0,35 giây.
	step.call(0.1)
	step.call(0.3)
	equal(heard, PackedStringArray(["paw"]), "one step before pause")
	heard.clear()
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	check(not near._voices[0].playing, "pause stops the current footstep")
	step.call(0.8)
	check(heard.is_empty(), "no late step in the background")
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
	heard.clear()
	step.call(0.3)
	check(heard.is_empty(), "no catch-up beat on resume")
	step.call(0.8)
	equal(heard.size(), 1, "the next new step is audible")

	heard.clear()
	Router.open("near_test")
	step.call(0.3)
	check(heard.is_empty(), "silent under a screen even before the next scan")
	Router.clear()
	step.call(0.6)
	step.call(0.8)
	equal(heard.size(), 1, "steps return on the island")
	heard.clear()
	Settings.reduced_motion = true
	check(not player.is_playing(), "reduced motion stops the walk immediately")
	# Giả lập một bước trễ để kiểm tra cả bộ nghe, dù hình đã dừng.
	player.play(&"walk", 0.0)
	step.call(0.3)
	check(heard.is_empty(), "reduced motion takes effect on this frame")
	check(near._parts.is_empty() and near._clips.is_empty(), "no stale beat after muting")
	AudioManager.stop_effects()
	host.free()
	Router._factories.assign(factories)
	Router.setup(old_host if is_instance_valid(old_host) else null)
	Settings.reduced_motion = reduced
