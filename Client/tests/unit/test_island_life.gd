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


func _dragon(id: String, parents: PackedStringArray = []) -> DragonState:
	var dragon: DragonState = DragonState.new()
	dragon.id = id
	dragon.species_id = "DRG_001"
	dragon.parent_ids = parents
	return dragon


func test_family_circles() -> void:
	var state: IslandState = IslandState.new()
	state.dragons = [_dragon("child", ["mum", "dad"]), _dragon("mum"), _dragon("dad"), _dragon("half", ["mum", "gone"]), _dragon("stranger")]
	var circles: Dictionary[String, PackedStringArray] = KinRules.circles(state)
	for pair: PackedStringArray in [PackedStringArray(["child", "mum"]), PackedStringArray(["child", "dad"]), PackedStringArray(["mum", "dad"]), PackedStringArray(["child", "half"])]:
		check(circles[pair[0]].has(pair[1]) and circles[pair[1]].has(pair[0]), " ".join(pair))
	check(not circles["half"].has("dad"), "a half sibling is not dad's")
	check(circles["stranger"].is_empty(), "no family")
	equal(circles.size(), 5, "nobody who left the island")


func test_child_walks_behind_and_family_sleeps_together() -> void:
	var state: IslandState = _island()
	var paths: IslandPaths = IslandPaths.new()
	paths.refresh(state)
	var spots: Array[Vector3] = []
	for x: int in range(10, 54):
		for y: int in range(10, 54):
			if spots.size() < 1 and range(-3, 8).all(func(dx: int) -> bool: return range(-3, 4).all(func(dy: int) -> bool: return paths.is_free(Vector2i(x + dx, y + dy)))):
				spots.append(RoadView.middle(Vector2i(x, y)))
	var mum: Vector3 = spots[0]
	var herd: Dictionary[String, DragonView] = {}
	for id: String in ["mum", "child"]:
		herd[id] = DragonView.new(_dragon(id), mum if id == "mum" else mum + Vector3(3, 0, 0), paths, herd)
		herd[id].roaming = true
		Settings.add_child(herd[id])
	herd["child"].kin = ["mum"]
	herd["child"].parents = ["mum"]
	herd["mum"].kin = ["child"]
	equal(herd["mum"]._children_near(), [herd["child"]] as Array[DragonView], "the child is near")
	var way: PackedVector3Array = paths.route(mum, mum + Vector3(6, 0, 0))
	herd["child"]._follow(herd["mum"], way, 1.0, DragonView.BEHIND, herd["child"]._pause)
	herd["child"]._walk.custom_step(60.0)
	check(absf(herd["child"].position.distance_to(way[-1]) - DragonView.BEHIND) < 0.05, "stops a step behind")
	for id: String in ["mum", "child"]:
		herd[id].refresh(_dragon(id), MoodRules.Mood.ASLEEP)
	equal(herd["mum"]._place(), herd["mum"].home, "the first to sleep stays home")
	check(herd["child"]._place().distance_to(herd["mum"].home) < DragonView.TALK_DISTANCE, "the child lies beside her")
	for id: String in herd:
		herd[id].free()


func test_personality_only_shapes_behaviour() -> void:
	var dragon: DragonState = _dragon("one")
	equal(TemperRules.level(dragon, "activity"), TemperRules.MIDDLE, "unknown is the middle")
	check(not TemperRules.is_known(dragon), "nothing to show")
	dragon.known_genes = {"activity": "active_active", "sociability": "calm_calm"}
	check(TemperRules.is_known(dragon), "known")
	equal([TemperRules.level(dragon, "activity"), TemperRules.level(dragon, "sociability")], [2, 0], "lively and shy")
	equal(TemperRules.act(0, 0.0), TemperRules.Act.WALK, "first act")
	equal(TemperRules.act(2, 0.999), TemperRules.Act.SIGNATURE, "last act")
	var naps: Array[int] = [0, 0, 0]
	for activity: int in 3:
		for i: int in 100:
			naps[activity] += 1 if TemperRules.act(activity, i / 100.0) == TemperRules.Act.REST else 0
	check(naps[0] > naps[1] and naps[1] > naps[2], "calm ones rest more")
	check(TemperRules.social(0) < TemperRules.social(2), "friendly ones visit more")
	equal([TemperRules.stance(0, 0.5), TemperRules.stance(1, 0.5), TemperRules.stance(2, 0.5)], [&"idle_lazy", &"idle", &"idle_restless"], "each stands its own way")


## Cụng mũi, tựa nhau ngủ và vồ nhau: hai con luôn diễn cùng một cảnh.
func test_dragons_act_together() -> void:
	var before: bool = Settings.reduced_motion
	Settings.reduced_motion = false
	var paths: IslandPaths = IslandPaths.new()
	var state: IslandState = _island()
	state.buildings.clear()
	paths.refresh(state)
	var spot: Vector3 = RoadView.middle(Vector2i(32, 32))
	var herd: Dictionary[String, DragonView] = {}
	for id: String in ["one", "two"]:
		herd[id] = DragonView.new(_dragon(id), spot if id == "one" else spot + Vector3(2, 0, 0), paths, herd)
		herd[id].roaming = true
		Settings.add_child(herd[id])
	var one: DragonView = herd["one"]
	var two: DragonView = herd["two"]
	one._meet(two)
	equal([_clip(one), _clip(two)], ["greet_bow", "greet_bow"], "strangers bow")
	one.kin = ["two"]
	two.kin = ["one"]
	one._nuzzle(two)
	equal([_clip(one), _clip(two)], ["nose_touch", "nose_touch"], "family touches noses")
	two._chased = true
	one._rejoice(two)
	equal(_clip(one), "play_pounce", "the chaser pounces")
	one._walk.custom_step(0.5)
	equal(_clip(two), "play_dodge", "the other jumps aside")
	two._walk.custom_step(2.0)
	one._walk.custom_step(2.0)
	equal([_clip(one), _clip(two)], ["happy", "happy"], "both laugh")
	check(one.position.distance_to(two.position) > 0.8, "nobody lands on the other")
	two.position = one.position + Vector3(1.2, 0, 0)
	for view: DragonView in [one, two]:
		view.mood = MoodRules.Mood.ASLEEP
		view._bed = view.position
		view._lie_down()
	equal([one._model.rest, two._model.rest], [&"sleep_left", &"sleep_right"], "they lean on each other")
	for id: String in herd:
		herd[id].free()
	Settings.reduced_motion = before


func _clip(view: DragonView) -> String:
	return view._model._player.current_animation


func test_a_big_herd_stays_on_dry_land() -> void:
	var state: IslandState = _island()
	var paths: IslandPaths = IslandPaths.new()
	paths.refresh(state)
	var nest: BuildingState = state.building_of_type(IslandState.NEST)
	var first: Array[Vector3] = paths.homes(Vector2i(nest.x, nest.y), [], 3)
	var all: Array[Vector3] = first.duplicate()
	all.append_array(paths.homes(Vector2i(nest.x, nest.y), first, 37))
	equal(all.size(), 40)
	for i: int in all.size():
		check(paths.is_free(IslandPaths.cell_of(all[i])), "home %d is taken or in the sea" % i)
		for k: int in i:
			check(all[i].distance_to(all[k]) >= IslandPaths.HOME_ROOM - 0.001, "homes %d and %d overlap" % [k, i])
