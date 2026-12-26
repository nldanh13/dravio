extends TestCase
## Đảo nghỉ sau màn lớn, và rồng ngoài khung nhìn chỉ nhích hoạt cảnh.


func test_only_large_windows_hide_the_island() -> void:
	var large: GameWindow = GameWindow.new("ui.btn.close")
	var small: SmallWindow = SmallWindow.new("ui.btn.close")
	var battle: BattleScreen = BattleScreen.new()
	check(StillIsland.hides_island(large), "a large window covers it")
	check(not StillIsland.hides_island(small), "a small box leaves it alive")
	check(not StillIsland.hides_island(battle), "a battle draws in the same view")
	check(not StillIsland.hides_island(null), "nothing is open")
	for screen: Control in [large, small, battle] as Array[Control]:
		screen.free()


func test_unseen_people_still_move_on() -> void:
	var person: PersonModel = PersonModel.new(PersonModel.Look.BUILDER)
	Session.add_child(person)
	person.play(&"walk")
	person.clips().seek(0.0, true)
	StillIsland._pace(person.clips(), false)
	equal(person.clips().callback_mode_process, AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL)
	check(absf(person.clips().current_animation_position - StillIsland.TICK) < 0.01, "one coarse step: %.2f" % person.clips().current_animation_position)
	StillIsland._pace(person.clips(), true)
	equal(person.clips().callback_mode_process, AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_IDLE, "smooth again once seen")
	person.free()


func test_unseen_builder_keeps_the_reduced_motion_pose() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = true
	var person := PersonModel.new(PersonModel.Look.BUILDER)
	person.rest = &"hammer"
	Session.add_child(person)
	var player := person.clips()
	var skeleton: Skeleton3D = person.get_node("Skeleton")
	var arm := skeleton.get_bone_pose(PersonModel.Bone.ARM_R)
	check(not player.is_playing(), "reduced motion pauses the hammer")
	for i: int in 2:
		StillIsland._pace(player, false)
	StillIsland._pace(player, true)
	equal(player.current_animation_position, 0.0, "no manual step while paused")
	equal(skeleton.get_bone_pose(PersonModel.Bone.ARM_R), arm, "same pose when panning back")
	equal(player.callback_mode_process, AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_IDLE)
	person.free()
	Settings.reduced_motion = before
