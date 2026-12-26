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


func test_repeated_gestures_start_over_but_steps_keep_their_phase() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var leader := PersonModel.new(PersonModel.Look.LEADER_F)
	Settings.add_child(leader)
	var player := leader.clips()
	# Còn nửa giây ở lần vuốt trước. Sau 0,8 giây, thủ lĩnh phải đang vuốt
	# con thứ hai, không phải đã về dáng nghỉ của lần vuốt đầu.
	for clip: StringName in [&"pet", &"wave", &"cheer", &"point", &"talk"]:
		leader.play(clip)
		player.advance(PersonModel.LENGTHS[clip] - 0.5)
		leader.play(clip)
		player.advance(0.8)
		equal(player.current_animation, String(clip), "repeat " + clip)
		check(is_equal_approx(player.current_animation_position, 0.8), "new gesture time " + clip)
		player.advance(PersonModel.LENGTHS[clip])
		equal(player.current_animation, "idle", "return to rest after " + clip)
	for loop: StringName in [&"walk", &"carry", &"hammer"]:
		leader.play(loop)
		player.advance(0.3)
		leader.play(loop)
		player.advance(0.1)
		check(is_equal_approx(player.current_animation_position, 0.4), "keep the phase of " + loop)
	leader.free()
	Settings.reduced_motion = before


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


func test_every_look_is_one_mesh_on_seven_bones() -> void:
	for look: PersonModel.Look in PersonModel.Look.values():
		var person: PersonModel = PersonModel.new(look)
		var body: MeshInstance3D = person.get_node("Skeleton/Body")
		equal(body.mesh.get_surface_count(), 1)
		equal((person.get_node("Skeleton") as Skeleton3D).get_bone_count(), PersonModel.NAMES.size())
		check(absf(body.mesh.get_aabb().end.y - PersonModel.HEIGHT) < 0.15, "height %.2f" % body.mesh.get_aabb().end.y)
		person.free()


func test_every_outfit_changes_the_leader() -> void:
	for look: PersonModel.Look in [PersonModel.Look.LEADER_F, PersonModel.Look.LEADER_M] as Array[PersonModel.Look]:
		for id: String in ["outfit.holiday.christmas", "outfit.holiday.tet", "outfit.holiday.halloween", "outfit.season.1", "outfit.season.12"]:
			var person: PersonModel = PersonModel.new(look, id)
			var body: MeshInstance3D = person.get_node("Skeleton/Body")
			var dyed: StandardMaterial3D = body.material_override
			check(dyed != null and dyed.albedo_texture != null or person.get_node("Skeleton").get_child_count() > 1, id + " looks like everyday clothes")
			person.free()


func test_reducing_motion_finishes_an_island_trip_once() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var paths := IslandPaths.new()
	paths.refresh(IslandState.new())
	var start := RoadView.middle(Vector2i(30, 32))
	var arrivals: PackedStringArray = []
	var actor := PersonView.new(PersonModel.Look.BUILDER, paths, start)
	Settings.add_child(actor)
	# Đích thứ hai không có đường đi. Đích cuối phải rẽ, bật giảm chuyển động
	# ngay khi giao việc, trước cả khung hình đầu của chuyến đi.
	var bend := RoadView.middle(Vector2i(21, 28))
	for goal: Vector3 in [start + Vector3.RIGHT * 5, RoadView.middle(Vector2i.ZERO), bend]:
		actor.position = start
		var arrived := func() -> void:
			arrivals.append("work")
			actor.model.rest = &"hammer"
		actor.travel(goal, arrived, true, true)
		check(actor.is_walking(), "a trip has started")
		if goal != bend:
			actor._walk.custom_step(0.12)
		# Màn Cài đặt đang che đảo.
		actor.process_mode = Node.PROCESS_MODE_DISABLED
		Settings.reduced_motion = true
		check(not actor.is_walking() and actor.position.is_equal_approx(goal), "arrive without sliding")
		check(actor.model.scale.is_equal_approx(PersonView.SIZE), "restore full size")
		check(actor.model._load == null and actor.model.rest == &"hammer", "drop the wood and start work")
		actor.process_mode = Node.PROCESS_MODE_INHERIT
		Settings.reduced_motion = false
		equal(arrivals.size(), 1, "finish each trip only once")
		arrivals.clear()
	actor.face(1.5)
	Settings.reduced_motion = true
	check(is_zero_approx(angle_difference(actor.rotation.y, 1.5)), "finish the current turn")
	actor.free()
	Settings.reduced_motion = before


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
