extends TestCase
## Cảnh quanh Tổ rồng: chỉ diễn khi có việc lai mới, trứng mới hoặc con mới nở.


var _state: IslandState
var _paths: IslandPaths
var _herd: Dictionary[String, DragonView]
var _scenes: NestScenes


func _open() -> void:
	_state = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	_state.jobs.clear()
	if _state.building_of_type(IslandState.NEST) == null:
		var nest: BuildingState = BuildingState.new()
		nest.id = "nest"
		nest.type_id = IslandState.NEST
		nest.x = 40
		nest.y = 40
		_state.buildings.append(nest)
	_paths = IslandPaths.new()
	_paths.refresh(_state)
	_herd = {}
	_scenes = NestScenes.new(_paths, _herd)
	Session.add_child(_scenes)
	_scenes.refresh(_state)


func _breed() -> JobState:
	var job: JobState = JobState.new()
	job.id = "breed"
	job.kind = JobState.Kind.BREED
	job.parent_ids = ["one", "two"]
	return job


func test_opening_the_game_plays_nothing() -> void:
	_open()
	equal(_scenes._waiting.size(), 0)
	check(not _scenes.showing_egg, "no egg before anything happened")
	_scenes.free()


func test_a_new_pair_is_met_once() -> void:
	_open()
	_state.jobs.append(_breed())
	_scenes.refresh(_state)
	check(_scenes.has_node("Ring0") and _scenes.has_node("Ring1"), "busy parents still light up the nest")
	var children: int = _scenes.get_child_count()
	_scenes.refresh(_state)
	equal(_scenes.get_child_count(), children, "the same job lights up once")
	_scenes.free()


func test_the_egg_lies_in_the_nest_for_a_while() -> void:
	_open()
	var job: JobState = _breed()
	_state.jobs.append(job)
	_scenes.refresh(_state)
	_state.jobs.erase(job)
	_state.eggs.append(EggState.new())
	_scenes.refresh(_state)
	check(_scenes.showing_egg, "a laid egg is shown")
	_scenes._egg_timer.timeout.emit()
	check(not _scenes.showing_egg, "then it goes to the store")
	_scenes.free()


func test_reduced_motion_skips_the_greeting_but_keeps_the_egg() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = true
	_open()
	var job := _breed()
	_state.jobs.append(job)
	_scenes.refresh(_state)
	check(not _scenes.has_node("Ring0") and not _scenes.has_node("Ring1"), "no animated rings")
	_state.jobs.erase(job)
	_state.eggs.append(EggState.new())
	_scenes.refresh(_state)
	check(_scenes.showing_egg, "the laid egg is still visible with reduced motion")
	_scenes._egg_timer.timeout.emit()
	check(not _scenes.showing_egg, "the egg leaves the nest on time")
	_scenes.free()
	Settings.reduced_motion = before


func test_a_job_without_an_egg_shows_none() -> void:
	_open()
	var job: JobState = _breed()
	_state.jobs.append(job)
	_scenes.refresh(_state)
	_state.jobs.erase(job)
	_scenes.refresh(_state)
	check(not _scenes.showing_egg, "no egg was laid")
	_scenes.free()


func test_scenes_wait_until_the_island_is_seen() -> void:
	_open()
	var before: int = _scenes.get_child_count()
	Router._ids.append("test")
	_state.jobs.append(_breed())
	_scenes.refresh(_state)
	equal(_scenes.get_child_count(), before, "nothing plays behind a screen")
	equal(_scenes._waiting.size(), 1)
	Router._ids.remove_at(Router._ids.size() - 1)
	Router.emptied.emit()
	check(_scenes.has_node("Ring0"), "it plays once the screen is closed")
	_scenes.free()
