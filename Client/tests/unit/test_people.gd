extends TestCase

const NOW: int = 1000


func _state() -> IslandState:
	var state: IslandState = IslandState.new()
	state.account.tutorial_done = true
	for i: int in 3:
		var building: BuildingState = BuildingState.new()
		building.id = "b%d" % i
		building.level = 1
		state.buildings.append(building)
	return state


func _job(building: String, end_at: int = NOW + 100) -> JobState:
	var job: JobState = JobState.new()
	job.kind = JobState.Kind.UPGRADE
	job.target_id = building
	job.end_at = end_at
	return job


func test_builders_stand_where_the_server_has_them() -> void:
	var state: IslandState = _state()
	equal(IslandPeople.places(state).size(), 0, "nothing is being built")
	state.jobs.assign([_job("b0"), _job("b1"), _job("b2", JobState.PAUSED), _job("gone")])
	state.work_crews["b1"] = 2
	equal(Array(IslandPeople.places(state)), ["b0#0", "b1#0", "b1#1"], "one for each builder, none on paused work")
	state.work_crews["b0"] = 9
	equal(IslandPeople.places(state).size(), IslandPeople.MOST_BUILDERS, "never more than five")


## Clip lặp phải khép kín, cử chỉ diễn một lần phải bắt đầu và kết thúc ở dáng đứng.
func test_clips_join_without_a_jump() -> void:
	var stand: PackedVector3Array = PersonModel.pose_at(&"none", 0.0)
	for clip: StringName in PersonModel.LENGTHS:
		var first: PackedVector3Array = PersonModel.pose_at(clip, 0.0)
		var last: PackedVector3Array = PersonModel.pose_at(clip, 1.0)
		for i: int in first.size():
			check(first[i].distance_to(last[i]) < 0.5, "%s does not close at %d" % [clip, i])
			if not PersonModel.LOOPS.has(clip):
				check(first[i].distance_to(stand[i]) < 0.5, "%s does not start standing at %d" % [clip, i])


func test_workplaces_stay_on_the_plot() -> void:
	var paths: IslandPaths = IslandPaths.new()
	paths._footprints["b0"] = Rect2i(10, 20, 3, 3)
	var seen: Dictionary[Vector3, bool] = {}
	for i: int in IslandPeople.MOST_BUILDERS:
		var spot: Vector3 = paths.workplace("b0", i)
		check(Rect2(10, 20, 3, 3).has_point(Vector2(spot.x, -spot.z)), str(spot))
		seen[spot] = true
	equal(seen.size(), IslandPeople.MOST_BUILDERS, "nobody shares a spot")
	equal(paths.workplace("gone", 0), Vector3.INF)


func test_new_builder_carries_wood_to_the_edge_without_opening_the_plot() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	var farm := state.building_of_type("BLD_004")
	state.jobs.assign([_job(farm.id)])
	var paths := IslandPaths.new()
	paths.refresh(state)
	var people := IslandPeople.new(paths, {} as Dictionary[String, DragonView])
	Settings.add_child(people)
	people._opened = true
	people._sync_builders(state)
	var worker := people._builders[farm.id + "#0"]
	var home := worker.position
	var spot := paths.workplace(farm.id, 0)
	check(paths.route(home, spot).is_empty(), "the plot stays blocked for ordinary trips")
	check(worker.model._load != null, "pick up the wood")
	equal(worker.model.clips().current_animation, "carry")
	worker._walk.custom_step(0.25)
	check(home.distance_to(worker.position) > 0.2, "leave the door on foot")
	check(worker.model.scale.is_equal_approx(PersonView.SIZE), "no immediate fade at the door")
	worker._walk.custom_step(3.5)
	check(not worker.is_walking() and worker.position.is_equal_approx(spot), "finish a long trip after the fade")
	check(worker.model._load == null and worker.model.rest == &"hammer", "set down wood before work")
	people.free()
	# Vào lại đảo thì thợ đã ở công trình, không phát lại lượt vác gỗ.
	people = IslandPeople.new(paths, {} as Dictionary[String, DragonView])
	Settings.add_child(people)
	people._sync_builders(state)
	worker = people._builders[farm.id + "#0"]
	check(not worker.is_walking() and worker.model.rest == &"hammer", "resume at the worksite")
	people.free()
	Settings.reduced_motion = before


func test_builder_follows_a_moved_farm_during_and_after_delivery() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	state.account.tutorial_done = true
	state.jobs.clear()
	var farm := state.building_of_type("BLD_004")
	var paths := IslandPaths.new()
	var people := IslandPeople.new(paths, {} as Dictionary[String, DragonView])
	Settings.add_child(people)
	people.refresh(state, paths.refresh(state))
	state.jobs.assign([_job(farm.id)])
	people.refresh(state, paths.refresh(state))
	var worker := people._builders[farm.id + "#0"]
	worker._walk.custom_step(0.25)
	var here := worker.position
	check(BuildRules.can_place(Catalog.p1().building(farm.type_id), Vector2i(farm.x + 1, farm.y), state, farm.id), "legal move")
	farm.x += 1
	people.refresh(state, paths.refresh(state))
	check(worker.position.is_equal_approx(here) and worker.model._load != null, "keep carrying from the current position")
	var trip := worker._walk
	people.refresh(state, true)
	check(worker._walk == trip, "other changes on the island do not restart this trip")
	trip.custom_step(4.0)
	people.refresh(state, paths.refresh(state))
	check(worker.position.is_equal_approx(paths.workplace(farm.id, 0)), "deliver to the new plot")
	check(worker.model._load == null and worker.model.rest == &"hammer", "put down the wood once")
	farm.x -= 1
	people.refresh(state, paths.refresh(state))
	check(worker.is_walking() and worker.model._load == null, "move again without a second load")
	if worker.is_walking():
		worker._walk.custom_step(4.0)
	check(worker.position.is_equal_approx(paths.workplace(farm.id, 0)) and worker.model.rest == &"hammer", "resume work")
	people.free()
	Settings.reduced_motion = before


func test_builder_detours_only_if_the_delivery_route_is_blocked() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	# Cùng một ô đặt kho, nhưng lần thứ hai thợ đã bước vào trong nền kho.
	for delay: float in [0.25, 2.1 / PersonView.SPEED]:
		var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
		var farm := state.building_of_type(IslandState.FARM)
		var store := state.building_of_type(LedgerScreen.STORAGE)
		state.account.tutorial_done = true
		state.jobs.assign([_job(farm.id)])
		var paths := IslandPaths.new()
		var people := IslandPeople.new(paths, {} as Dictionary[String, DragonView])
		Settings.add_child(people)
		people._opened = true
		people.refresh(state, paths.refresh(state))
		var worker := people._builders[farm.id + "#0"]
		var original_trip := worker._walk
		var wood := worker.model._load
		var player := worker.model.clips()
		player.advance(delay)
		var phase := player.current_animation_position
		var pace := player.get_playing_speed()
		worker._walk.custom_step(delay)
		var here := worker.position
		var dest := Vector2i(27, 26)
		check(BuildRules.can_place(Catalog.p1().building(store.type_id), dest, state, store.id), "store can legally move onto the route")
		store.x = dest.x
		store.y = dest.y
		people.refresh(state, paths.refresh(state))
		var trip := worker._walk
		check(trip != original_trip, "replace the blocked route")
		if delay == 0.25:
			check(worker.position.is_equal_approx(here) and worker.model._load == wood, "turn with the same bundle")
			check(player.current_animation == &"carry" and is_equal_approx(player.current_animation_position, phase), "keep the current step when turning")
			check(pace > 0.0 and is_equal_approx(player.get_playing_speed(), pace), "keep the walking pace")
			people.refresh(state, true)
			check(worker._walk == trip, "keep the detour if it is clear")
			var crossed := false
			var distance := 0.0
			const SAMPLES := 26
			const STEP := 0.1
			for i: int in SAMPLES:
				var previous := worker.position
				trip.custom_step(STEP)
				distance += previous.distance_to(worker.position)
				if not paths.is_free(IslandPaths.cell_of(worker.position)):
					crossed = true
			check(not crossed, "walk around the store")
			# Tổng quãng đường theo lối vòng. Cho phép sai số một bước đo ở góc rẽ.
			check(absf(distance - SAMPLES * STEP * PersonView.SPEED) < STEP * PersonView.SPEED, "keep moving at walking speed")
			trip.custom_step(0.9)
		else:
			check(not paths.is_free(IslandPaths.cell_of(here)), "store covers the worker")
			check(worker.position.is_equal_approx(worker.work_spot) and worker.model.scale.x < 0.1, "appear at work instead of inside the store")
			trip.custom_step(PersonView.FADE + 0.01)
		check(not worker.is_walking() and worker.position.is_equal_approx(worker.work_spot), "detour keeps the three-second walking limit")
		check(worker.model.rest == &"hammer" and worker.model._load == null, "put down the wood at the farm")
		people.free()
	Settings.reduced_motion = before


func test_offscreen_builder_keeps_moving_after_leaving_the_job() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	for clip: String in ["cheer", "rest", "walk"]:
		var state := IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
		var farm := state.building_of_type("BLD_004")
		var job := _job(farm.id)
		job.target_level = farm.level + 1
		state.jobs.assign([job])
		var paths := IslandPaths.new()
		paths.refresh(state)
		var people := IslandPeople.new(paths, {} as Dictionary[String, DragonView])
		Settings.add_child(people)
		# Hủy giữa đường vác gỗ, còn lúc xong hoặc nghỉ thì thợ đã ở công trình.
		people._opened = clip == "walk"
		people._sync_builders(state)
		var worker := people._builders[farm.id + "#0"]
		var clips := worker.model.clips()
		StillIsland._pace(clips, false)
		equal(clips.callback_mode_process, AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL)
		match clip:
			"cheer":
				farm.level = job.target_level
				state.jobs.clear()
			"rest":
				job.end_at = JobState.PAUSED
				state.work_pauses[farm.id] = WorkPause.new()
			"walk":
				worker._walk.custom_step(1.5)
				state.jobs.clear()
		people._sync_builders(state)
		check(not people.everyone().has(worker), "no longer paced by StillIsland")
		equal(clips.current_animation, clip)
		equal(clips.callback_mode_process, AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_IDLE, clip)
		people.free()
	Settings.reduced_motion = before


func test_every_look_is_one_mesh_on_seven_bones() -> void:
	for look: PersonModel.Look in PersonModel.Look.values():
		var person: PersonModel = PersonModel.new(look)
		var body: MeshInstance3D = person.get_node("Skeleton/Body")
		equal(body.mesh.get_surface_count(), 1)
		equal((person.get_node("Skeleton") as Skeleton3D).get_bone_count(), PersonModel.NAMES.size())
		# Cả Đẽo và Thầy Lục để đầu trần nên thấp hơn người đội mũ.
		var bare: float = 0.35 if look >= PersonModel.Look.FERRY else 0.15
		check(absf(body.mesh.get_aabb().end.y - PersonModel.HEIGHT) < bare, "height %.2f" % body.mesh.get_aabb().end.y)
		person.free()


func test_every_outfit_changes_the_leader() -> void:
	var plain: int = PersonModel._build(PersonModel.Look.LEADER_F, "").surface_get_array_len(0)
	for id: String in ["outfit.holiday.christmas", "outfit.holiday.tet", "outfit.holiday.halloween", "outfit.season.1", "outfit.season.12"]:
		check(PersonModel._build(PersonModel.Look.LEADER_F, id).surface_get_array_len(0) != plain, id + " looks like everyday clothes")


func test_wood_is_put_down() -> void:
	var person: PersonModel = PersonModel.new(PersonModel.Look.BUILDER)
	person.set_loaded(true)
	check(person._load != null, "wood on the shoulder")
	person.set_loaded(true)
	person.set_loaded(false)
	check(person._load == null, "wood put down")
	person.free()


## Con rồng đang ngáp thì thủ lĩnh không vuốt cắt ngang.
func test_a_yawn_is_not_cut_short() -> void:
	var state: IslandState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	var paths: IslandPaths = IslandPaths.new()
	paths.refresh(state)
	var herd: Dictionary[String, DragonView] = {}
	var view: DragonView = DragonView.new(state.dragons[0], Vector3(30.5, 0, -30.5), paths, herd)
	view.roaming = true
	Session.add_child(view)
	view._halt()
	view.mood = MoodRules.Mood.FREE
	view._model.rest = &"idle"
	check(view.can_be_petted(), "an idle dragon can be petted")
	view.gesture(&"yawn")
	check(not view.can_be_petted(), "not while it yawns")
	view.free()


## Rời phiên chơi khi thủ lĩnh còn đang đi thì tới nơi không hỏi đảo đã đóng.
func test_the_leader_may_outlive_the_session() -> void:
	check(Session.state == null, "no island is open in this test")
	var people: IslandPeople = IslandPeople.new(IslandPaths.new(), {} as Dictionary[String, DragonView])
	var rest: Timer = people._rest
	people._look_over("b0", true)
	people._stroll()
	people.free()
	check(not is_instance_valid(rest), "free the timer even before the people enter the tree")
