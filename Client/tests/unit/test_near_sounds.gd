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
