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


func test_walk_uses_a_cheaper_paved_detour_until_removed() -> void:
	var state: IslandState = IslandState.new()
	var paths: IslandPaths = IslandPaths.new()
	var start: Vector2i = LandRules.area(state).position + Vector2i(1, 1)
	var from: Vector3 = RoadView.middle(start)
	var to: Vector3 = RoadView.middle(start + Vector2i(8, 0))
	paths.refresh(state)
	equal(paths.route(from, to), PackedVector3Array([to]), "straight across empty land")
	# Hàng lát cách hai ô. Vòng qua đó có chi phí thấp hơn đi thẳng tám ô đất.
	for x: int in 9:
		state.roads[start + Vector2i(x, 2)] = 1
	check(paths.refresh(state), "road laid")
	var way: PackedVector3Array = paths.route(from, to)
	var paved: bool = false
	for i: int in range(1, way.size()):
		if state.roads.has(IslandPaths.cell_of(way[i - 1])) and state.roads.has(IslandPaths.cell_of(way[i])):
			paved = true
	check(paved and way[-1] == to, "workers should follow the paved row, got " + str(way))
	state.roads.clear()
	check(paths.refresh(state), "road removed")
	equal(paths.route(from, to), PackedVector3Array([to]), "no stale road preference")


func test_same_cell_destination_must_still_be_walkable() -> void:
	var state: IslandState = _island()
	var paths: IslandPaths = IslandPaths.new()
	paths.refresh(state)
	var building: BuildingState = state.buildings[0]
	var inside: Vector3 = RoadView.middle(Vector2i(building.x, building.y))
	check(paths.route(inside, inside).is_empty(), "no destination inside a building")
	var outside: Vector3 = RoadView.middle(LandRules.area(state).end)
	check(paths.route(outside, outside).is_empty(), "no destination beyond the island")
	var spot: Vector3 = paths.post(building.id, 0)
	equal(paths.route(spot, spot), PackedVector3Array([spot]), "same valid post")


func test_crowded_worksite_fills_each_open_cell_once() -> void:
	# Công trình 2×2 có 12 ô xung quanh. Lấp dần để thử cả khi chỉ còn ba ô.
	var paths: IslandPaths = IslandPaths.new()
	paths._land = Rect2i(0, 0, 4, 4)
	var site: Rect2i = Rect2i(1, 1, 2, 2)
	paths._footprints["site"] = site
	var ring: Array[Vector2i] = []
	for x: int in 4:
		for y: int in 4:
			if not site.has_point(Vector2i(x, y)):
				ring.append(Vector2i(x, y))
	for remaining: int in range(ring.size(), -1, -1):
		var used: Dictionary[Vector2i, bool] = {}
		for order: int in remaining:
			var spot: Vector3 = paths.post("site", order)
			if spot == Vector3.INF:
				continue
			var cell: Vector2i = IslandPaths.cell_of(spot)
			check(ring.has(cell) and paths.is_free(cell), "worker outside the available ring")
			used[cell] = true
		equal(used.size(), remaining, "distinct posts with %d spaces" % remaining)
		equal(paths.post("site", remaining), Vector3.INF, "no space left with %d posts" % remaining)
		if remaining > 0:
			paths._solid[ring[remaining - 1]] = true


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
