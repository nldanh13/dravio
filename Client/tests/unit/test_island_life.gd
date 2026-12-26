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
			var spot: Vector3 = paths.post(building.id, order, true)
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


func test_leader_can_still_visit_the_only_free_cell_by_hq() -> void:
	var paths := IslandPaths.new()
	var state := _island()
	var hall := state.building_of_type(IslandState.HQ)
	var area := Rect2i(1, 1, 3, 3)
	paths._land = area.grow(1)
	paths._footprints[hall.id] = area
	IslandPaths._fill(paths._solid, paths._land)
	var door := Vector2i(2, 0)
	paths._solid.erase(door)
	var herd: Dictionary[String, DragonView] = {}
	var people := IslandPeople.new(paths, herd)
	Session.add_child(people)
	equal(people._door(state), RoadView.middle(door), "a single exit is enough for the leader")
	paths._solid[door] = true
	equal(people._door(state), Vector3.INF, "never spawn a leader on an obstacle")
	people.free()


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
			var spot: Vector3 = paths.post("site", order, true)
			if spot == Vector3.INF:
				continue
			var cell: Vector2i = IslandPaths.cell_of(spot)
			check(ring.has(cell) and paths.is_free(cell), "worker outside the available ring")
			used[cell] = true
		equal(used.size(), remaining, "distinct posts with %d spaces" % remaining)
		equal(paths.post("site", remaining, true), Vector3.INF, "no space left with %d posts" % remaining)
		# Khi hết ô trống bên ngoài, thợ vẫn đứng trong lô, rồng không chiếm chỗ thợ.
		if remaining == 0:
			for order: int in 5:
				var worker := paths.workplace("site", order)
				check(worker.is_finite() and site.has_point(IslandPaths.cell_of(worker)), "builder stays inside the plot")
				equal(paths.post("site", order, true), Vector3.INF, "no dragon post inside the plot")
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


func _dragon(id: String, parents: PackedStringArray = []) -> DragonState:
	var dragon: DragonState = DragonState.new()
	dragon.id = id
	dragon.species_id = "DRG_001"
	dragon.parent_ids = parents
	return dragon


func test_only_island_ornaments_use_coarser_lods_on_low_quality() -> void:
	var before: String = Settings.quality
	Settings.quality = PaceKeeper.LOW
	var form: Catalog.Evolution = Catalog.p1().evolutions[0]
	var dragon := _dragon("grown")
	dragon.age = DragonState.Age.ADULT
	dragon.species_id = form.species_id
	dragon.form = form.id
	var paths := IslandPaths.new()
	paths.refresh(_island())
	var herd: Dictionary[String, DragonView] = {}
	var view := DragonView.new(dragon, Vector3(30.5, 0, -30.5), paths, herd)
	Settings.add_child(view)
	var crest: MeshInstance3D = view._model.find_child("Evolved", true, false)
	var body: MeshInstance3D = view._model.find_child("Body", true, false)
	check(crest.lod_bias < 1.0, "switch small ornaments to a simpler mesh earlier")
	equal(body.lod_bias, 1.0, "preserve the eyes")
	Settings.quality = PaceKeeper.MEDIUM
	Settings.changed.emit()
	equal(crest.lod_bias, 1.0, "restore full detail without reopening the island")
	Settings.quality = PaceKeeper.LOW
	Settings.changed.emit()
	check(crest.lod_bias < 1.0, "apply low quality to existing dragons")
	check(view.clips() == view._model._player, "footsteps still follow the visible dragon after a quality change")
	equal(view.step_sound, DragonView.footfall(Catalog.p1().species(dragon.species_id), dragon.age), "keep the evolved dragon's step")
	view.free()
	Settings.quality = before
	Settings.changed.emit()


func test_homes_stay_on_land_when_the_nest_is_at_the_edge() -> void:
	var state := IslandState.new()
	var nest := BuildingState.new()
	nest.type_id = IslandState.NEST
	nest.id = "nest"
	var edge: Vector2i = LandRules.area(state).position + Vector2i(0, 3)
	check(BuildRules.can_place(Catalog.p1().building(nest.type_id), edge, state), "valid nest site")
	nest.x = edge.x
	nest.y = edge.y
	state.buildings.append(nest)
	var paths := IslandPaths.new()
	paths.refresh(state)
	var herd: Dictionary[String, DragonView] = {}
	# Hai hàng bên trái Tổ rồng đều rơi ra ngoài phần đất đã mở.
	for i: int in 4:
		var wanted := IslandPaths.home_slot(edge, i)
		var id := str(i)
		var view := DragonView.new(_dragon(id), wanted, paths, herd)
		for other: DragonView in herd.values():
			check(view.home.distance_to(other.home) >= 2.0, "room for both dragons")
		herd[id] = view
		Settings.add_child(view)
		check(paths.is_free(IslandPaths.cell_of(view.position)), "on land outside the nest " + id)
		check(LandRules.area(state).grow(-1).has_point(IslandPaths.cell_of(view.home)), "clear of shoreline trees " + id)
		check(not paths._footprints[nest.id].grow(1).has_point(IslandPaths.cell_of(view.home)), "clear of nest roof " + id)
		check(not paths.route(view.position, paths.post(nest.id, 0)).is_empty(), "can leave home " + id)
	for view: DragonView in herd.values():
		view.free()


func test_large_herd_leaves_room_between_original_and_relocated_homes() -> void:
	var state := _island()
	state.land_step = Catalog.p1().land_steps.size() - 1
	var nest := state.building_of_type(IslandState.NEST)
	var corner := Vector2i(nest.x, nest.y)
	var paths := IslandPaths.new()
	paths.refresh(state)
	var inside := LandRules.area(state).grow(-1)
	var herd: Dictionary[String, DragonView] = {}
	var closest: float = INF
	var farthest: float = 0.0
	for i: int in 40:
		var wanted := IslandPaths.home_slot(corner, i)
		var id := str(i)
		var view := DragonView.new(_dragon(id), wanted, paths, herd)
		var cell := IslandPaths.cell_of(view.home)
		check(paths.is_free(cell) and inside.has_point(cell), "clear of obstacles and shoreline " + id)
		farthest = maxf(farthest, view.home.distance_to(RoadView.middle(corner)))
		for other: DragonView in herd.values():
			closest = minf(closest, view.home.distance_to(other.home))
		herd[id] = view
	check(closest >= 2.0, "room for the closest pair, got %f" % closest)
	check(farthest < 16.0, "the herd stays near the nest, farthest %f" % farthest)
	for view: DragonView in herd.values():
		view.free()


func test_free_cell_next_to_a_relocated_home_can_still_be_too_close() -> void:
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var occupied: Array[Vector3] = [Vector3(25.5, 0, -39.5)]
	var wanted := Vector3(25.0, 0, -38.4)
	check(paths.is_free(IslandPaths.cell_of(wanted)), "the second row is free")
	equal(paths.home_near(wanted, []), wanted, "keep the row when there is room")
	check(paths.home_near(wanted, occupied).distance_to(occupied[0]) >= 2.0, "do not crowd the first dragon")


func test_home_uses_the_last_free_cell_even_next_to_another_dragon() -> void:
	var paths := IslandPaths.new()
	var state := IslandState.new()
	paths.refresh(state)
	var land := LandRules.area(state)
	IslandPaths._fill(paths._solid, land)
	var corner := land.end - Vector2i.ONE
	paths._solid.erase(corner)
	paths._solid.erase(corner + Vector2i.LEFT)
	var occupied: Array[Vector3] = [RoadView.middle(corner + Vector2i.LEFT)]
	var home := paths.home_near(RoadView.middle(land.position), occupied)
	equal(home, RoadView.middle(corner), "only free spot is on the far edge")


func test_building_over_a_sleeping_dragon_moves_its_home() -> void:
	var state := IslandState.new()
	var paths := IslandPaths.new()
	paths.refresh(state)
	var spot := RoadView.middle(LandRules.area(state).get_center())
	var herd: Dictionary[String, DragonView] = {}
	var dragon := _dragon("sleeper")
	var view := DragonView.new(dragon, spot, paths, herd)
	herd[dragon.id] = view
	view.refresh(dragon, MoodRules.Mood.ASLEEP)
	Settings.add_child(view)
	equal(view.position, spot, "keep an available home")
	var building := BuildingState.new()
	building.id = "site"
	building.type_id = "BLD_008"
	building.x = IslandPaths.cell_of(spot).x
	building.y = IslandPaths.cell_of(spot).y
	state.buildings.append(building)
	check(paths.refresh(state), "new building")
	view.reroute()
	check(paths.is_free(IslandPaths.cell_of(view.home)), "home outside the building")
	equal(view.position, view.home, "sleeper moved with home")
	equal(view._model.rest, &"sleep", "still asleep")
	view.free()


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


func test_child_needs_a_clear_path_and_stops_short_on_a_short_walk() -> void:
	var state: IslandState = IslandState.new()
	var paths: IslandPaths = IslandPaths.new()
	paths.refresh(state)
	var corner: Vector2i = LandRules.area(state).position
	var herd: Dictionary[String, DragonView] = {}
	var child: DragonView = DragonView.new(_dragon("child"), RoadView.middle(corner), paths, herd)
	# Đặt đúng vào góc để thử đường đi bị chặn, dù chỗ nghỉ tự chọn tránh mép đảo.
	child.home = RoadView.middle(corner)
	var mum: DragonView = DragonView.new(_dragon("mum"), child.home + Vector3.RIGHT * 2, paths, herd)
	mum.home = child.home + Vector3.RIGHT * 2
	herd["child"] = child
	herd["mum"] = mum
	child.roaming = true
	mum.roaming = true
	Settings.add_child(child)
	Settings.add_child(mum)
	var way: PackedVector3Array = paths.route(mum.position, mum.position + Vector3.RIGHT)
	equal(way.size(), 1, "one step for the leader")
	# Chặn hai lối ra ở góc đảo. Rồng mẹ vẫn đi được, con không thể tới chỗ mẹ.
	for offset: Vector2i in [Vector2i.RIGHT, Vector2i.DOWN]:
		paths._grid.set_point_solid(corner + offset)
		paths._solid[corner + offset] = true
	check(paths.route(child.position, mum.position).is_empty(), "no path out of the corner")
	var roll: int = mum._random.state
	check(not mum._play_chase(), "cannot start a chase across the wall")
	check(not mum._chased and not mum._is_walking(), "no chase role when the other dragon cannot follow")
	check(not child._follow(mum, way, 1.0, DragonView.BEHIND, child._pause), "cannot start a chase through a wall")
	if child._is_walking():
		child._walk.custom_step(60.0)
	equal(child.position, child.home, "stays on its side of the wall")
	# Mở lại lối ra. Mẹ đi một ô nên con phải dừng trước cả chỗ mẹ vừa đứng.
	paths.refresh(state)
	child.position = child.home
	check(not child._follow(mum, way, 1.0, 3.0, child._pause), "stays put if the whole route fits in the gap")
	check(child._follow(mum, way, 1.0, DragonView.BEHIND, child._pause), "joins after the path opens")
	if child._is_walking():
		child._walk.custom_step(60.0)
	equal(child.position, way[-1] - Vector3.RIGHT * DragonView.BEHIND, "keeps the gap on the first segment")
	child.position = child.home
	mum._random.state = roll
	check(mum._play_chase() and child._is_walking(), "both can chase once the exit opens")
	child.free()
	mum.free()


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


func test_short_gestures_do_not_cross_an_obstacle_between_dragons() -> void:
	var paths: IslandPaths = IslandPaths.new()
	var state: IslandState = IslandState.new()
	paths.refresh(state)
	var start: Vector2i = LandRules.area(state).get_center()
	var wall: Vector2i = start + Vector2i.RIGHT
	paths._grid.set_point_solid(wall)
	paths._solid[wall] = true
	var herd: Dictionary[String, DragonView] = {}
	for id: String in ["one", "two"]:
		var cell: Vector2i = start if id == "one" else start + Vector2i(3, 0)
		herd[id] = DragonView.new(_dragon(id), RoadView.middle(cell), paths, herd)
		herd[id].roaming = true
		Settings.add_child(herd[id])
	var one: DragonView = herd["one"]
	var two: DragonView = herd["two"]
	one.kin = ["two"]
	two.kin = ["one"]
	# Có thể đi vòng, nhưng cử chỉ cụng mũi và vồ nhau đi theo đường thẳng.
	check(not paths.route(one.position, two.position).is_empty(), "there is a detour")
	check(not paths.clear_segment(two.position, one.position), "blocked from either side")
	check(not paths.clear_segment(one.position, RoadView.middle(wall)), "cannot dodge into a building")
	check(paths.clear_segment(one.position, RoadView.middle(start + Vector2i(1, 2))), "a diagonal away from the obstacle is clear")
	one._meet(two)
	if one._is_walking():
		one._walk.custom_step(5.0)
	equal(one.position, one.home, "no step into the blocked cell")
	check(_clip(two) != "nose_touch", "no nose touch through the wall")
	one.position = one.home
	two.position = RoadView.middle(start + Vector2i(2, 0))
	one._rejoice(two)
	check(not one._is_walking() and _clip(one) != "play_pounce", "no pounce through the wall")
	paths.refresh(state)
	one._rejoice(two)
	equal(_clip(one), "play_pounce", "same gesture works after removing the obstacle")
	one.free()
	two.free()


func test_visiting_dragons_stop_at_their_combined_reach() -> void:
	var before: bool = Settings.reduced_motion
	Settings.reduced_motion = false
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var spot := RoadView.middle(Vector2i(32, 32))
	for species: String in ["DRG_001", "DRG_006", "DRG_011", "DRG_016", "DRG_021", "DRG_026"]:
		var herd: Dictionary[String, DragonView] = {}
		for id: String in ["one", "two"]:
			var dragon := _dragon(id)
			dragon.species_id = species
			dragon.age = DragonState.Age.ADULT
			var start := spot if id == "one" else spot + Vector3.RIGHT * 5
			herd[id] = DragonView.new(dragon, start, paths, herd)
			herd[id].roaming = true
			Settings.add_child(herd[id])
		var one: DragonView = herd["one"]
		var two: DragonView = herd["two"]
		one.kin = ["two"]
		two.kin = ["one"]
		var gap := one._model.reach + two._model.reach + 0.1
		one.position = two.position - Vector3.RIGHT * (gap - 0.2)
		one._meet(two)
		check(_clip(two) != "nose_touch", species + " too close after the friend moved")
		one.position = one.home
		check(one._visit(two), species + " has room for a visit")
		if one._is_walking():
			one._walk.custom_step(10.0)
		check(absf(one.position.distance_to(two.position) - gap) <= 0.05, species + " keeps room for both heads")
		equal([_clip(one), _clip(two)], ["nose_touch", "nose_touch"], species + " touches noses")
		one.free()
		two.free()
	Settings.reduced_motion = before


func test_delayed_yawn_rechecks_the_island_before_interrupting_a_walk() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var host := SubViewport.new()
	host.own_world_3d = true
	host.size = Vector2i(1600, 720)
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var herd: Dictionary[String, DragonView] = {}
	var view := DragonView.new(_dragon("one"), IslandCamera.CENTER, paths, herd)
	herd["one"] = view
	view.roaming = true
	host.add_child(view)
	var hours := HerdHours.new(herd)
	host.add_child(hours)
	view._go(PackedVector3Array([view.home + Vector3.RIGHT * 3.0]), 0.8, view._arrive)
	view._walk.custom_step(0.2)
	check(view.can_gesture(&"yawn") and camera.is_position_in_frustum(view.global_position), "in view at dusk")

	# Trong lúc chờ tới lượt ngáp, người chơi kéo sang bên kia đảo hoặc mở màn che đảo.
	var start := camera.view()
	camera.restore(Vector3(44, -20, IslandCamera.NEAR_DISTANCE))
	check(not camera.is_position_in_frustum(view.global_position), "out of frame after panning")
	hours._play("one", &"yawn", hours._turn)
	check(view._is_walking(), "off-screen dragon keeps walking")
	camera.restore(start)
	view.process_mode = Node.PROCESS_MODE_DISABLED
	hours._play("one", &"yawn", hours._turn)
	check(view._is_walking(), "a frozen island keeps the unfinished trip")
	view.process_mode = Node.PROCESS_MODE_INHERIT
	hours._play("one", &"yawn", hours._turn)
	equal(_clip(view), "yawn", "a visible dragon still yawns")

	Settings.reduced_motion = true
	check(view._rest.is_stopped(), "no scheduled walk with reduced motion")
	hours._play("one", &"yawn", hours._turn)
	check(view._rest.is_stopped(), "a late callback cannot restart the timer")
	host.free()
	Settings.reduced_motion = before


func test_a_scheduled_yawn_and_a_walk_wait_for_feeding() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var herd: Dictionary[String, DragonView] = {}
	var view := DragonView.new(_dragon("one"), RoadView.middle(Vector2i(32, 32)), paths, herd)
	herd["one"] = view
	view.roaming = true
	Settings.add_child(view)
	view._model.rest = &"idle"
	var hours := HerdHours.new(herd)
	check(view.can_gesture(&"yawn"), "eligible when the gesture is scheduled")
	view.eat()
	view.clips().advance(0.25)
	hours._play("one", &"yawn", hours._turn)
	equal(_clip(view), "eat", "a delayed dusk gesture must not interrupt a meal")
	view.clips().advance(view._model.duration(&"eat"))
	check(view.can_gesture(&"yawn"), "eligible again after eating")
	hours.free()

	# Hết giờ nghỉ khi rồng ở xa nhà, bình thường nó sẽ quay về ngay.
	view.position = view.home + Vector3.RIGHT * DragonView.WANDER * 2
	view.eat()
	view._rest.stop()
	view._next()
	check(not view._is_walking(), "finish the meal before heading home")
	check(not view._rest.is_stopped(), "try again after the meal")
	view.clips().advance(view._model.duration(&"eat") + 0.1)
	view._next()
	check(view._is_walking(), "walk home once the meal is over")
	view.free()
	Settings.reduced_motion = before


func test_growth_finishes_before_a_scheduled_walk_home() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var dragon := _dragon("growing")
	dragon.energy = 100
	var view := DragonView.new(dragon, RoadView.middle(Vector2i(32, 32)), paths, {} as Dictionary[String, DragonView])
	view.roaming = true
	Settings.add_child(view)
	view.position = view.home + Vector3.RIGHT * DragonView.WANDER * 2
	view.model().rest = &"idle"
	dragon.age = DragonState.Age.JUVENILE
	view.refresh(dragon, MoodRules.Mood.FREE)
	view.clips().advance(0.35)
	# Hết giờ nghỉ cũ giữa cú nhảy mừng lớn lên.
	view._rest.stop()
	view._next()
	equal(_clip(view), "happy", "keep celebrating the new age")
	check(not view.can_gesture(&"yawn"), "a dusk gesture must not interrupt growth")
	check(not view._is_walking(), "stay in place until the jump ends")
	var remaining := view.model().duration(&"happy") - 0.35
	check(is_equal_approx(view._rest.time_left, remaining), "wait only for the rest of the jump")
	view.clips().advance(remaining + 0.01)
	check(view.can_gesture(&"yawn"), "free to react again after the jump")
	view._rest.stop()
	view._next()
	check(view._is_walking(), "walk home after celebrating")
	view.free()
	Settings.reduced_motion = before


func test_new_look_keeps_the_same_trip_and_growth_stops_the_feet() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var dragon := _dragon("walking")
	dragon.energy = 100
	var view := DragonView.new(dragon, RoadView.middle(Vector2i(32, 32)), paths, {} as Dictionary[String, DragonView])
	Settings.add_child(view)
	view.refresh(dragon, MoodRules.Mood.FREE)
	var goal := view.home + Vector3.RIGHT * 5.0
	var arrivals: PackedStringArray = []
	view._go(PackedVector3Array([goal]), 0.8, func() -> void: arrivals.append("home"))
	var trip := view._walk
	# Đi qua cả đoạn chuyển từ đứng sang bước như khi chạy ở 60 hình/giây.
	for frame: int in 30:
		trip.custom_step(1.0 / 60.0)
		view.clips().advance(1.0 / 60.0)
	var cadence := view.clips().get_playing_speed()
	# Cùng vận tốc trên đảo, bước chân ngắn cần phát clip nhanh hơn.
	var adjusted := cadence * 1.1
	view.model().play(&"walk", adjusted)
	var phase := view.clips().current_animation_position
	var old_rig: Skeleton3D = view.model().find_child("Skeleton", true, false)
	dragon.known_genes["base_color"] = "palette_b"
	view.refresh(dragon, MoodRules.Mood.FREE)
	equal(_clip(view), "walk", "keep walking after revealing a colour")
	check(is_equal_approx(view.clips().current_animation_position, phase), "same foot on the ground")
	check(is_equal_approx(view.clips().get_playing_speed(), adjusted), "keep the adjusted stride after a colour change")
	var rig: Skeleton3D = view.model().find_child("Skeleton", true, false)
	for bone: int in rig.get_bone_count():
		check(old_rig.get_bone_pose_rotation(bone).angle_to(rig.get_bone_pose_rotation(bone)) < 0.002, rig.get_bone_name(bone))
	view.clips().advance(0.1)
	var expected := fposmod(phase + adjusted * 0.1, view.clips().current_animation_length)
	check(is_equal_approx(view.clips().current_animation_position, expected), "same stride on the next frames")
	dragon.age = DragonState.Age.JUVENILE
	view.refresh(dragon, MoodRules.Mood.FREE)
	equal(_clip(view), "happy", "celebrate growing up")
	check(not trip.is_running() and view._is_walking(), "stand still but keep the trip")
	check(is_equal_approx(view._rest.time_left, view.model().duration(&"happy")), "resume at the end of the celebration")
	view.clips().advance(view.model().duration(&"happy") + 0.1)
	view._rest.stop()
	view._next()
	check(view._walk == trip and trip.is_running(), "resume the original trip")
	equal(_clip(view), "walk", "no sliding after the celebration")
	check(is_equal_approx(view.clips().get_playing_speed(), view.model().step_rate(&"walk", 0.8)), "longer legs take slower steps for the same trip")
	trip.custom_step(8.0)
	equal(view.position, goal, "reach the same destination")
	equal(arrivals.size(), 1, "arrive exactly once")
	# Lộ gen khi còn chờ đi theo đàn, rồi bật Giảm chuyển động lúc nhảy mừng.
	view._go(PackedVector3Array([view.home]), 0.8, func() -> void: arrivals.append("again"), 0.5)
	dragon.known_genes["base_color"] = "palette_a"
	view.refresh(dragon, MoodRules.Mood.FREE)
	check(not _clip(view).begins_with("walk"), "wait for the group before stepping out")
	view._walk.custom_step(0.7)
	dragon.age = DragonState.Age.ADULT
	view.refresh(dragon, MoodRules.Mood.FREE)
	Settings.reduced_motion = true
	check(not view._is_walking() and view._rest.is_stopped(), "cancel the paused trip")
	check(view.position.is_equal_approx(view.home) and not view.clips().is_playing(), "rest at home")
	equal(arrivals.size(), 1, "a cancelled trip cannot call back later")
	view.free()
	Settings.reduced_motion = before


func test_growth_on_the_same_update_as_a_reroute_keeps_the_jump() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var island := IslandState.new()
	var paths := IslandPaths.new()
	paths.refresh(island)
	var dragon := _dragon("rerouted")
	dragon.energy = 100
	var view := DragonView.new(dragon, RoadView.middle(Vector2i(25, 28)), paths, {} as Dictionary[String, DragonView])
	view.roaming = true
	Settings.add_child(view)
	view.refresh(dragon, MoodRules.Mood.FREE)
	view.position = view.home + Vector3.FORWARD * 9.0
	view._travel(view.home, view._arrive)
	view._walk.custom_step(0.3)
	view.clips().advance(0.3)
	var spot := view.position

	# IslandScene tính lại đường trước khi thay hình, cả hai cùng một bản đảo.
	island.roads[Vector2i(25, 32)] = 1
	check(paths.refresh(island), "a new road changes the route")
	view.reroute()
	var trip := view._walk
	dragon.age = DragonState.Age.JUVENILE
	view.refresh(dragon, MoodRules.Mood.FREE)
	trip.custom_step(1.0 / 60.0)
	equal(_clip(view), "happy", "a new route cannot interrupt the first frame of growth")
	equal(view.position, spot, "stay in place through the jump")
	check(not trip.is_running() and view._is_walking(), "keep the new route paused")
	view.clips().advance(view.model().duration(&"happy") + 0.01)
	view._rest.stop()
	view._next()
	check(view._walk == trip and trip.is_running(), "resume the same route")
	equal(_clip(view), "walk", "walk after growth")
	trip.custom_step(30.0)
	equal(view.position, view.home, "reach home")

	# Lệnh giao việc được ưu tiên ngay cả khi đang mừng.
	dragon.age = DragonState.Age.ADULT
	view.refresh(dragon, MoodRules.Mood.WORKING, "farm", spot)
	view._walk.custom_step(DragonView.TURN_LONGEST + 0.2)
	equal(_clip(view), "walk", "work starts without waiting for the jump")
	check(view.position != view.home, "leave for the assigned post")
	view.free()
	Settings.reduced_motion = before


func test_growth_while_waiting_for_a_parent_finishes_before_the_first_step() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var dragon := _dragon("following")
	var child := DragonView.new(dragon, RoadView.middle(Vector2i(32, 32)), paths, {} as Dictionary[String, DragonView])
	Settings.add_child(child)
	var goal := child.home + Vector3.RIGHT * 3.0
	var arrivals: PackedStringArray = []
	# Đã quay sẵn về hướng đi, khỏi mất nhịp xoay người lúc khởi hành.
	child.rotation.y = PI / 2
	child._go(PackedVector3Array([goal]), 0.8, func() -> void: arrivals.append("child"), 0.5)
	child._gait = &"walk_young"
	var trip := child._walk
	trip.custom_step(0.2)
	dragon.age = DragonState.Age.JUVENILE
	child.refresh(dragon, MoodRules.Mood.FREE)
	child.clips().advance(0.4)
	trip.custom_step(0.4)
	equal(_clip(child), "happy", "the first step cannot interrupt growth")
	equal(child.position, child.home, "no sliding during the jump")
	check(not trip.is_running() and child._is_walking(), "keep the route while growing")
	var remaining := child.model().duration(&"happy") - 0.4
	check(is_equal_approx(child._rest.time_left, remaining), "only wait for the rest of the jump")
	child.clips().advance(remaining + 0.01)
	child._rest.stop()
	child._next()
	check(trip.is_running(), "resume the same route")
	trip.custom_step(0.5)
	equal(_clip(child), "walk_young", "use the family gait after the jump")
	check(is_equal_approx(child.position.distance_to(child.home), 0.4), "the child covers half a second at the family pace")
	var cadence := child.clips().get_playing_speed()
	trip.custom_step(5.0)
	equal(child.position, goal, "reach the original destination")
	equal(arrivals.size(), 1, "arrive only once")
	child._go(PackedVector3Array([child.home]), 0.8, child._arrive)
	child._gait = &"walk_young"
	child._walk.custom_step(0.1)
	check(is_equal_approx(child.clips().get_playing_speed(), cadence), "same cadence with or without waiting")
	child.free()
	Settings.reduced_motion = before


func test_reduced_motion_finishes_the_turn_and_growth_while_the_island_is_paused() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var dragon := _dragon("growing")
	var view := DragonView.new(dragon, RoadView.middle(Vector2i(32, 32)), paths, {} as Dictionary[String, DragonView])
	Settings.add_child(view)
	view._turn_to(-PI / 2)
	var old_turn := view._turn
	view.be_petted(view.position + Vector3.RIGHT)
	check(not old_turn.is_running(), "only the latest turn can move the dragon")
	dragon.age = DragonState.Age.JUVENILE
	view.refresh(dragon, MoodRules.Mood.FREE)
	# Mở Cài đặt ngay khi rồng đang quay về phía thủ lĩnh và lớn lên.
	view._turn.custom_step(0.08)
	view._growth.custom_step(0.08)
	view.process_mode = Node.PROCESS_MODE_DISABLED
	Settings.changed.emit()
	check(not view.model().scale.is_equal_approx(Vector3.ONE), "other settings keep the growth animation")
	check(not is_zero_approx(angle_difference(view.rotation.y, PI / 2)), "the turn is still underway")
	Settings.reduced_motion = true
	check(view.model().scale.is_equal_approx(Vector3.ONE), "use the final age size before the island resumes")
	check(is_zero_approx(angle_difference(view.rotation.y, PI / 2)), "finish turning towards the leader")
	check(not view._turn.is_running() and not view._growth.is_running(), "no motion left behind the screen")
	view.process_mode = Node.PROCESS_MODE_INHERIT
	dragon.age = DragonState.Age.ADULT
	view.refresh(dragon, MoodRules.Mood.FREE)
	check(view.model().scale.is_equal_approx(Vector3.ONE), "the next age stays at full size")
	view.free()
	Settings.reduced_motion = before


func test_settings_do_not_send_the_herd_walking_or_cut_short_a_greeting() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var herd: Dictionary[String, DragonView] = {}
	var view := DragonView.new(_dragon("one"), RoadView.middle(Vector2i(32, 32)), paths, herd)
	herd["one"] = view
	view.roaming = true
	Settings.add_child(view)
	# Hết giờ nghỉ thì rồng ở xa sẽ đi về. Đổi âm lượng không được kết thúc giờ nghỉ.
	view.position = view.home + Vector3.RIGHT * DragonView.WANDER * 2
	view.gesture(&"yawn")
	var remaining := view._rest.time_left
	var leader := PersonModel.new(PersonModel.Look.LEADER_F)
	Settings.add_child(leader)
	leader.play(&"wave")
	leader.clips().advance(0.2)
	Settings.reduced_motion = false
	Settings.changed.emit()
	check(not view._is_walking(), "do not send a yawning dragon home")
	equal(view._rest.time_left, remaining, "keep the scheduled break")
	equal(leader.clips().current_animation, "wave", "finish the greeting")
	check(is_equal_approx(leader.clips().current_animation_position, 0.2), "keep the wave in step")
	Settings.reduced_motion = true
	Settings.changed.emit()
	check(view.position.is_equal_approx(view.home), "return home without walking on reduced motion")
	check(not leader.clips().is_playing() and not view.clips().is_playing(), "pause both models")
	leader.free()
	view.free()
	Settings.reduced_motion = before
	Settings.changed.emit()


func test_leader_arriving_during_a_yawn_waits_for_idle() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var herd: Dictionary[String, DragonView] = {}
	var view := DragonView.new(_dragon("one"), RoadView.middle(Vector2i(32, 32)), paths, herd)
	herd["one"] = view
	view.roaming = true
	Settings.add_child(view)
	var people := IslandPeople.new(paths, herd)
	Settings.add_child(people)
	people.leader = PersonView.new(PersonModel.Look.LEADER_M, paths, view.position + Vector3.RIGHT * view.arm_length())
	people.add_child(people.leader)
	# Thủ lĩnh đã lên đường trước khi trời chuyển buổi.
	view._model.rest = &"idle"
	check(view.is_idle(), "free to visit before dusk")
	view.gesture(&"yawn")
	check(not view.is_idle(), "a one-shot gesture is not the idle pose queued after it")
	# Khi mất tiêu điểm, đồng hồ vẫn chạy nhưng clip có thể đang tạm dừng.
	# Mô phỏng hết thời gian chờ mà không bắt bộ kiểm thử ngủ theo thời gian thật.
	view._gesture_ends = Time.get_ticks_msec()
	check(not view.can_be_petted(), "wall time alone cannot finish a paused yawn")
	people._pet("one")
	equal(_clip(view), "yawn", "arriving at dusk must not interrupt the yawn")
	view._model._player.advance(view._model.duration(&"yawn") + 0.1)
	check(view.is_idle(), "available again when the gesture ends")
	people._pet("one")
	equal(_clip(view), "happy", "the next visit can go ahead")
	people.free()
	view.free()
	Settings.reduced_motion = before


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
	for actor: DragonView in [one, two]:
		check(not actor.is_idle(), "finish greet_bow before the next interaction")
		actor._model._player.advance(actor._model.duration(&"greet_bow") + 0.1)
	one.kin = ["two"]
	two.kin = ["one"]
	one._nuzzle(two)
	equal([_clip(one), _clip(two)], ["nose_touch", "nose_touch"], "family touches noses")
	for actor: DragonView in [one, two]:
		check(not actor.is_idle(), "finish nose_touch before the next interaction")
		actor._model._player.advance(actor._model.duration(&"nose_touch") + 0.1)
	two._chased = true
	one._rejoice(two)
	equal(_clip(one), "play_pounce", "the chaser pounces")
	one._walk.custom_step(0.5)
	equal(_clip(two), "play_dodge", "the other jumps aside")
	two._walk.custom_step(2.0)
	one._walk.custom_step(2.0)
	equal([_clip(one), _clip(two)], ["happy", "happy"], "both laugh")
	check(one.position.distance_to(two.position) > 0.8, "nobody lands on the other")
	two.position = one.position + Vector3(DragonView.CUDDLE[one._age] + DragonView.CUDDLE[two._age], 0, 0)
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


## Quay lưng lại đích thì xoay người trước, không trượt lùi; quay sẵn về đích thì đi ngay.
func test_a_dragon_turns_before_walking_the_other_way() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var view := DragonView.new(_dragon("turning"), RoadView.middle(Vector2i(32, 32)), paths, {} as Dictionary[String, DragonView])
	Settings.add_child(view)
	for facing: float in [PI / 2, -PI / 2]:
		view.position = view.home
		view.rotation.y = facing
		view._go(PackedVector3Array([view.home + Vector3.RIGHT * 3.0]), 0.8, func() -> void: pass)
		view._walk.custom_step(0.25)
		equal(view.position != view.home, facing > 0.0, "facing %.1f" % facing)
	view.free()
	Settings.reduced_motion = before
