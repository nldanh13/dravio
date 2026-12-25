extends TestCase

const Audio: GDScript = preload("res://scripts/core/audio_manager.gd")


func test_every_cue_and_track_has_a_file() -> void:
	for cue_name: String in AudioManager.Cue:
		check(ResourceLoader.exists("res://assets/audio/sfx/%s.ogg" % cue_name.to_lower()), "missing " + cue_name)
	for track: String in ["island_day", "island_night", "explore", "battle", "sea", "storm", "night"]:
		check(ResourceLoader.exists("res://assets/audio/music/%s.ogg" % track), "missing " + track)


func test_every_dragon_has_its_own_voice() -> void:
	var heard: Dictionary[String, String] = {}
	for species: Catalog.Species in Catalog.p1().species_list:
		check(ResourceLoader.exists("res://assets/audio/sfx/voice_%s.ogg" % species.element), "no voice for " + species.element)
		var baby: float = Audio.dragon_pitch(species, DragonState.Age.BABY)
		var young: float = Audio.dragon_pitch(species, DragonState.Age.JUVENILE)
		var adult: float = Audio.dragon_pitch(species, DragonState.Age.ADULT)
		check(baby > young and young > adult and adult > 0.5 and baby < 1.6, species.id + " pitch by age")
		var voice: String = "%s %.3f" % [species.element, young]
		check(not heard.has(voice), "%s sounds like %s" % [species.id, heard.get(voice, "")])
		heard[voice] = species.id


func test_one_tap_makes_one_sound() -> void:
	var last: Dictionary[AudioManager.Cue, int] = {}
	var cue: Dictionary = AudioManager.Cue
	equal(Audio.choose([cue.TAP, cue.PANEL_OPEN] as Array[AudioManager.Cue], last, 1000), [cue.PANEL_OPEN], "panel wins over tap")
	equal(Audio.choose([cue.TAP, cue.HARVEST] as Array[AudioManager.Cue], last, 1000), [cue.HARVEST], "gameplay silences the interface")
	equal(Audio.choose([cue.FEED, cue.HARVEST, cue.LEVEL_UP] as Array[AudioManager.Cue], last, 1000), [cue.LEVEL_UP, cue.HARVEST], "two at most")
	last[AudioManager.Cue.HARVEST] = 900
	equal(Audio.choose([cue.HARVEST] as Array[AudioManager.Cue], last, 1000), [], "too soon")
	equal(Audio.choose([cue.HARVEST] as Array[AudioManager.Cue], last, 1100), [cue.HARVEST], "after the gap")


func test_island_track_follows_the_clock() -> void:
	for minute: int in [0, 60, 84, 110, 119]:
		equal(Audio.island_track(minute * 60), "island_day", str(minute))
	for minute: int in [85, 109, 120 + 90]:
		equal(Audio.island_track(minute * 60), "island_night", str(minute))


func test_receipts_become_cues() -> void:
	var receipt: CommandReceipt = CommandReceipt.new()
	receipt.buildings_collected = 4
	equal(Audio.cues_for(receipt), [AudioManager.Cue.HARVEST], "one cue for a whole harvest")
	receipt.pending = true
	equal(Audio.cues_for(receipt), [], "a pending receipt is silent")


func test_build_done_only_when_the_level_was_reached() -> void:
	var state: IslandState = IslandState.new()
	var building: BuildingState = BuildingState.new()
	building.id = "b1"
	building.level = 1
	state.buildings.append(building)
	var job: JobState = JobState.new()
	job.kind = JobState.Kind.UPGRADE
	job.target_id = "b1"
	job.target_level = 2
	state.jobs.append(job)
	var before: Dictionary[String, int] = Audio.construction_targets(state)
	equal(before, {"b1": 2})
	check(not Audio.any_finished(before, state), "still building")
	state.jobs.clear()
	check(not Audio.any_finished(before, state), "cancelled")
	building.level = 2
	check(Audio.any_finished(before, state), "finished")


func test_battle_events_become_cues() -> void:
	var event: BattleState.Event = BattleState.Event.new()
	equal(Audio.battle_cue(event), AudioManager.Cue.SHIELD, "blocked")
	event.amount = 12
	equal(Audio.battle_cue(event), AudioManager.Cue.HIT, "plain hit")
	event.skill_id = "SKL_001"
	equal(Audio.battle_cue(event), AudioManager.Cue.SKILL, "skill")
	event.defeat = true
	equal(Audio.battle_cue(event), AudioManager.Cue.DOWN, "defeat")
	event = BattleState.Event.new()
	event.skill_id = BattleReplay.DODGE
	equal(Audio.battle_cue(event), -1, "dodged")


func test_map_screens_have_their_own_music() -> void:
	var before: String = AudioManager.current_track()
	AudioManager.play_battle()
	AudioManager.follow_screens()
	equal(AudioManager.current_track(), "battle", "a battle keeps its music while screens change")
	AudioManager.play_island()
	check(AudioManager.current_track().begins_with("island_"), "no map is open")
	AudioManager.play_music(before)


func test_night_sounds_give_way_to_storm_and_battle() -> void:
	var before: String = AudioManager.current_track()
	AudioManager.play_island()
	AudioManager.set_night(true)
	check(AudioManager.is_night_heard(), "crickets after dark")
	AudioManager.set_storm(true)
	AudioManager.set_night(true)
	check(not AudioManager.is_night_heard(), "a storm drowns them")
	AudioManager.set_storm(false)
	AudioManager.set_night(true)
	check(AudioManager.is_night_heard(), "back after the storm")
	AudioManager.play_battle()
	AudioManager.set_night(true)
	check(not AudioManager.is_night_heard(), "not in a battle")
	AudioManager.play_music(before)
	AudioManager.set_night(false)


func test_hungry_or_tired_dragons_sound_weary() -> void:
	var dragon: DragonState = DragonState.new()
	dragon.energy = 80
	dragon.satiety = 80
	check(not MoodRules.is_weary(dragon), "fine")
	dragon.satiety = MoodRules.HUNGRY - 1
	check(MoodRules.is_weary(dragon), "hungry")
	dragon.satiety = 80
	dragon.energy = MoodRules.TIRED - 1
	check(MoodRules.is_weary(dragon), "tired")
