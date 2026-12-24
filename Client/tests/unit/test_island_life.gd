extends TestCase

func _island() -> IslandState:
	return IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state


func test_mood_follows_what_the_server_says() -> void:
	var day: int = MoodRules.DAY * 100
	var night: int = day + MoodRules.NIGHT_FROM
	var dragon: DragonState = DragonState.new()
	dragon.energy = 50
	dragon.satiety = 80
	equal(MoodRules.of(dragon, day), MoodRules.Mood.FREE, "awake by day")
	equal(MoodRules.of(dragon, night), MoodRules.Mood.ASLEEP, "a sleepy one lies down at night")
	dragon.task = DragonState.Task.new()
	dragon.task.kind = "production"
	dragon.task.end_at = day + 100
	equal(MoodRules.of(dragon, night), MoodRules.Mood.WORKING, "work goes on at night")
	dragon.task.end_at = WorkRules.WAITING
	equal(MoodRules.of(dragon, day), MoodRules.Mood.POSTED, "a full store leaves nothing to do")
	dragon.energy = 10
	equal(MoodRules.of(dragon, day), MoodRules.Mood.ASLEEP, "too tired to work")
	check(not MoodRules.is_night(day + MoodRules.NIGHT_TO), "dawn")


func test_paths_go_around_buildings_and_prefer_roads() -> void:
	var state: IslandState = _island()
	var paths: IslandPaths = IslandPaths.new()
	check(paths.refresh(state), "first look")
	check(not paths.refresh(state), "nothing moved")
	for building: BuildingState in state.buildings:
		var posts: Dictionary[Vector3, bool] = {}
		for order: int in 3:
			var spot: Vector3 = paths.post(building.id, order)
			check(paths.is_free(IslandPaths.cell_of(spot)), building.id + " post is taken")
			posts[spot] = true
		equal(posts.size(), 3, building.id + " has a place for each")
	var first: Vector3 = paths.post(state.buildings[0].id, 0)
	for building: BuildingState in state.buildings:
		var goal: Vector3 = paths.post(building.id, 0)
		var way: PackedVector3Array = paths.route(first, goal)
		equal(way[-1], goal, "arrives at " + building.id)
		var from: Vector3 = first
		for stop: Vector3 in way:
			for i: int in 20:
				check(paths.is_free(IslandPaths.cell_of(from.lerp(stop, i / 20.0))), "walks through something on the way to " + building.id)
			from = stop


## Hướng dẫn và giảm chuyển động: rồng đứng đúng chỗ, không đi lung tung.
func test_working_dragon_stands_at_its_post_without_motion() -> void:
	var before: bool = Settings.reduced_motion
	Settings.reduced_motion = true
	var state: IslandState = _island()
	var paths: IslandPaths = IslandPaths.new()
	paths.refresh(state)
	var herd: Dictionary[String, DragonView] = {}
	var view: DragonView = DragonView.new(state.dragons[0], Vector3(30.5, 0, -30.5), paths, herd)
	view.roaming = true
	var job: String = state.buildings[0].id
	Settings.add_child(view)
	equal(view.position, view.home, "at home")
	view.refresh(state.dragons[0], MoodRules.Mood.WORKING, job, paths.post(job, 0))
	equal(view.position, paths.post(job, 0), "at work")
	equal(view._model.rest, &"work", "busy")
	view.refresh(state.dragons[0], MoodRules.Mood.ASLEEP)
	equal(view.position, view.home, "back home")
	equal(view._model.rest, &"sleep", "asleep")
	view.free()
	Settings.reduced_motion = before
