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


func test_pause_discards_pending_and_late_effects_until_resume() -> void:
	var harvest: AudioManager.Cue = AudioManager.Cue.HARVEST
	AudioManager.play(harvest)
	check(AudioManager._wanted.has(harvest), "queued before pause")
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	check(AudioManager._wanted.is_empty(), "drops the pending cue")
	# Một biên nhận tới muộn trong khung hình cuối vẫn có thể yêu cầu phát tiếng và rung.
	var before: int = AudioManager._last_ms.get(harvest, -1)
	var receipt: CommandReceipt = CommandReceipt.new()
	receipt.buildings_collected = 1
	AudioManager._on_receipt(receipt)
	check(AudioManager._wanted.is_empty(), "ignores late effects in the background")
	AudioManager._flush()
	equal(AudioManager._last_ms.get(harvest, -1), before, "no emission or cooldown while paused")
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
	check(AudioManager._wanted.is_empty(), "no replay after resume")
	AudioManager._on_receipt(receipt)
	check(AudioManager._wanted.has(harvest), "a new cue works immediately")
	AudioManager.stop_effects()


func test_hatch_reveal_owns_the_tutorial_hatch_sound() -> void:
	var receipt: CommandReceipt = CommandReceipt.new()
	receipt.tutorial_event = "egg_hatched"
	var cues: Array[AudioManager.Cue] = Audio.cues_for(receipt)
	check(not cues.has(AudioManager.Cue.HATCH) and not cues.has(AudioManager.Cue.HATCH_RARE), "no double hatch sound before the reveal")


func test_dragon_voice_only_applies_to_its_own_chirp() -> void:
	var cue := AudioManager.Cue.CHIRP
	var before := AudioManager._last_ms.duplicate()
	AudioManager.stop_effects()
	AudioManager._last_ms.erase(cue)
	AudioManager.play_dragon("DRG_001", DragonState.Age.BABY)
	AudioManager._flush()
	check(AudioManager._voices.any(func(v: AudioStreamPlayer) -> bool: return v.playing and v.bus == "Voice" and v.pitch_scale > 1.0), "baby voice")
	# Sau thời gian chờ, lời báo trứng nở phải dùng tiếng mặc định.
	AudioManager._last_ms.erase(cue)
	AudioManager.play(cue)
	AudioManager._flush()
	check(AudioManager._voices.any(func(v: AudioStreamPlayer) -> bool:
		return v.playing and v.bus == "SFX" and v.stream == AudioManager._streams[cue] and v.pitch_scale == 1.0), "plain chirp after a dragon")
	AudioManager._last_ms[cue] = Time.get_ticks_msec()
	AudioManager.play_dragon("DRG_001", DragonState.Age.BABY)
	AudioManager._flush()
	check(AudioManager._chirp == null, "a throttled voice is discarded")
	AudioManager.play_dragon("DRG_001", DragonState.Age.BABY)
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	check(AudioManager._chirp == null, "pause drops a queued voice")
	AudioManager.play_dragon("DRG_001", DragonState.Age.BABY)
	check(AudioManager._chirp == null, "a background tap cannot change the next voice")
	AudioManager.play_weary_dragon("DRG_001", DragonState.Age.BABY)
	equal(AudioManager._chirp_pitch, 1.0, "a late weary voice cannot change the pitch")
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
	AudioManager._last_ms.assign(before)


func test_scene_changes_while_paused_only_start_music_on_resume() -> void:
	# Dữ liệu đảo hoặc kết quả trận có thể đến ngay sau lúc app xuống nền.
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	AudioManager.play_island()
	equal(AudioManager.current_track(), "", "do not start the island in the background")
	check(not AudioManager._sea.playing, "no waves in the background")
	AudioManager.play_battle()
	check(not AudioManager.is_music_playing(), "a late battle must also wait")
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
	equal(AudioManager.current_track(), "battle", "resume only the latest scene")
	check(AudioManager.is_music_playing() and not AudioManager._sea.playing, "battle without waves")

	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	AudioManager.play_island()
	equal(AudioManager.current_track(), "battle", "do not switch away while paused")
	check(not AudioManager._sea.playing, "no waves on a late return to the island")
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
	check(AudioManager.current_track().begins_with("island_"), "return to island")
	check(AudioManager.is_music_playing() and AudioManager._sea.playing, "island with waves")
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	check(AudioManager._clock.paused, "clock cannot override a pending scene")
	check(AudioManager._sea.stream_paused, "existing waves paused")
	AudioManager.set_storm(true)
	check(AudioManager._sea.stream_paused, "a storm cannot start in the background")
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
	check(not AudioManager._clock.paused and AudioManager._sea.playing, "island continues")
	check(AudioManager._sea.stream.resource_path.ends_with("/storm.ogg"), "storm arrived during pause")
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	AudioManager.set_storm(false)
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
	check(AudioManager._sea.stream.resource_path.ends_with("/sea.ogg"), "storm ended during pause")

	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	AudioManager.play_battle()
	AudioManager.follow_screens()
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
	equal(AudioManager.current_track(), "battle", "a screen change cannot cancel a queued battle")
	check(not AudioManager._sea.playing, "ambience stays off in battle")
	_stop_test_music()


func _stop_test_music() -> void:
	AudioManager._clock.stop()
	AudioManager._sea.stop()
	if AudioManager._night_fade != null:
		AudioManager._night_fade.kill()
	AudioManager._night.stop()
	AudioManager._night_wanted = false
	AudioManager._fade.kill()
	for player: AudioStreamPlayer in AudioManager._players:
		player.stop()
	AudioManager._track = ""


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
	AudioManager.play_battle()
	AudioManager.follow_screens()
	equal(AudioManager.current_track(), "battle", "a battle keeps its music while screens change")
	AudioManager.play_island()
	check(AudioManager.current_track().begins_with("island_"), "no map is open")
	_stop_test_music()


func test_night_sounds_give_way_to_storm_and_battle() -> void:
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
	_stop_test_music()


func test_late_night_update_during_pause_waits_for_the_island() -> void:
	AudioManager.play_island()
	AudioManager.set_night(true)
	check(AudioManager.is_night_heard(), "night before pause")
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	check(not AudioManager._night.playing, "night stops on pause")
	AudioManager.set_night(true)
	check(not AudioManager._night.playing, "a late lighting update cannot restart night in the background")
	AudioManager.play_battle()
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
	check(not AudioManager._night.playing, "no night sound after resuming into a battle")
	AudioManager.play_island()
	AudioManager.set_night(true)
	check(AudioManager.is_night_heard(), "the next island update can restart night")
	_stop_test_music()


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
