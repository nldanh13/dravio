extends TestCase


## Khi góc máy chuyển từ giữ chiều cao sang giữ chiều rộng, rồng vẫn chiếm
## gần như cùng tỷ lệ khung. Đuôi dài buộc máy lùi ở cả hai phía mốc 0,82.
func test_narrow_profile_keeps_the_same_width_when_turning() -> void:
	var dragon := DragonState.new()
	dragon.species_id = "DRG_030"
	dragon.age = DragonState.Age.ADULT
	var stage := DragonStage.new(dragon, "")
	Settings.add_child(stage)
	var scene := stage.get_child(-1) as DragonDiorama
	var view := scene.get_child(0) as SubViewport
	var camera := view.get_camera_3d()
	var center := Vector3.UP * scene.reach * 0.4
	var previous := 0.0
	for width: int in [240, 234, 188, 234, 240]:
		scene.size = Vector2(width, 288)
		var left := camera.unproject_position(center - camera.basis.x * scene.reach)
		var right := camera.unproject_position(center + camera.basis.x * scene.reach)
		var share := left.distance_to(right) / view.size.x
		check(share > 0.0, "visible dragon at %d" % width)
		if previous > 0.0:
			check(absf(share / previous - 1.0) < 0.05, "profile width at %d changed from %.3f to %.3f" % [width, previous, share])
		previous = share
	stage.free()


func test_fire_and_wings_apply_age_once() -> void:
	for age: int in 3:
		var model := DragonModel.new("DRG_006", age as DragonState.Age)
		var bones := model.find_child("Skeleton", true, false) as Skeleton3D
		for side: String in ["wing_l_upper", "wing_r_upper"]:
			var wing := bones.get_bone_pose_scale(bones.find_bone(side)).x
			check(is_equal_approx(wing, DragonModel.AGE_WING[age]), "one growth factor for " + side)
		var fire := model.find_child("TailFire", true, false) as TailFire
		if age == DragonState.Age.BABY:
			check(fire == null, "no flame on the baby")
		else:
			var tip := bones.get_bone_pose_scale(bones.find_bone("tip")).y
			check(fire != null and is_equal_approx(tip * fire.scale.y, TailFire.HEIGHT[age]), "flame grows once with age")
		model.free()
