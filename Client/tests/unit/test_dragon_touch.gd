extends TestCase
## UX10 §7. Vùng chạm tối thiểu của rồng ở mức vừa và gần.


func _tap(camera: IslandCamera, point: Vector2) -> WorldTarget:
	var picked: Array[WorldTarget] = []
	var remember := func(target: WorldTarget) -> void: picked.append(target)
	camera.target_tapped.connect(remember)
	camera._tap(point)
	camera.target_tapped.disconnect(remember)
	return null if picked.is_empty() else picked[0]


func test_dragon_tap_area_on_phone() -> void:
	var host := SubViewport.new()
	host.own_world_3d = true
	host.size = Vector2i(1600, 720)
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var dragon := WorldTarget.new(WorldTarget.Kind.DRAGON, "baby", Vector3(1.3, 0.85, 1.3))
	dragon.position = IslandCamera.CENTER
	host.add_child(dragon)
	var center := camera.unproject_position(dragon.position + Vector3.UP * 0.425)
	# 720 px cho khung cao 360 dp. Lệch 47 px vẫn trong bán kính 24 dp.
	var edge := center + Vector2(47, 0)
	check(_tap(camera, edge) == dragon, "tap beside a small dragon")
	camera._forget_taps()
	check(_tap(camera, center + Vector2(51, 0)) == null, "ground beyond the target")
	var farm := WorldTarget.new(WorldTarget.Kind.BUILDING, "farm", Vector3.ONE)
	host.add_child(farm)
	camera.floating = func(_at: Vector2) -> WorldTarget: return farm
	camera._forget_taps()
	check(_tap(camera, edge) == farm, "harvest bubble takes priority")
	camera.floating = Callable()
	dragon.hide()
	camera._forget_taps()
	check(_tap(camera, edge) == null, "ignore hidden dragons")
	dragon.show()
	camera._forget_taps()
	camera._set_view(IslandCamera.CENTER, IslandCamera.FAR_DISTANCE)
	check(_tap(camera, camera.unproject_position(dragon.position) + Vector2(36, 0)) == null, "overview keeps ground taps")
	host.free()


## Màn 4:3 có khung logic 1280 × 960. Tia trượt thân rồng chưa chắc đã chạm đất trống.
func test_ground_search_avoids_the_touch_margin_when_double_tapping() -> void:
	var host := SubViewport.new()
	host.own_world_3d = true
	host.size = Vector2i(1280, 960)
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var baby := WorldTarget.new(WorldTarget.Kind.DRAGON, "baby", Vector3.ONE * 0.2)
	baby.position = camera.ground_at(Vector2(160, 300))
	host.add_child(baby)
	var edge := Vector2(200, 300)
	check(camera._target_at(edge) == baby, "a short tap at the edge is not bare ground")
	check(_tap(camera, edge) == baby, "a short tap selects the baby")
	var held: Array[WorldTarget] = []
	camera.hold = func(target: WorldTarget) -> bool:
		held.append(target)
		return false
	camera._start = edge
	camera._on_held()
	check(held.is_empty(), "the touch margin must not extend a long press")
	camera._forget_taps()
	var ground := Vector2(240, 300)
	check(camera._target_at(ground) == null, "the next point is bare ground")
	var spot := edge if camera._target_at(edge) == null else ground
	var before := camera.distance()
	_tap(camera, spot)
	_tap(camera, spot)
	if camera._glide != null:
		camera._glide.custom_step(1.0)
	check(camera.distance() < before, "two ground taps zoom in")
	host.free()


func test_nearest_dragon_and_repeated_taps() -> void:
	var host := SubViewport.new()
	host.own_world_3d = true
	host.size = Vector2i(1280, 720)
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var tap := Vector2(640, 360)
	var left := WorldTarget.new(WorldTarget.Kind.DRAGON, "left", Vector3.ONE * 0.2)
	var right := WorldTarget.new(WorldTarget.Kind.DRAGON, "right", Vector3.ONE * 0.2)
	left.position = camera.ground_at(tap - Vector2(44, 0))
	right.position = camera.ground_at(tap + Vector2(32, 0))
	host.add_child(left)
	host.add_child(right)
	check(_tap(camera, tap) == right, "nearest dragon first")
	check(_tap(camera, tap) == left, "tap again for the next dragon")
	check(_tap(camera, tap) == right, "cycle after both have been picked")
	camera._forget_taps()
	right.collision_layer = 0
	check(_tap(camera, tap) == left, "inactive hit box stays inactive")
	left.queue_free()
	camera._forget_taps()
	check(_tap(camera, tap) == null, "ignore a dragon leaving the island")
	host.free()


func test_quick_taps_on_neighboring_signs_before_the_farm() -> void:
	var host := SubViewport.new()
	host.own_world_3d = true
	host.size = Vector2i(1600, 720)
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var farm := WorldTarget.new(WorldTarget.Kind.BUILDING, "farm", Vector3(3, 1, 3))
	farm.position = IslandCamera.CENTER
	host.add_child(farm)
	var hungry := WorldTarget.new(WorldTarget.Kind.DRAGON, "hungry", Vector3.ONE)
	var sick := WorldTarget.new(WorldTarget.Kind.DRAGON, "sick", Vector3.ONE)
	host.add_child(hungry)
	host.add_child(sick)
	# Hai dấu cách nhau 26 px, nằm trong ngưỡng coi là chạm lại cùng chỗ.
	var fruit := Vector2(787, 360)
	var heart := Vector2(813, 360)
	camera.floating = func(point: Vector2) -> WorldTarget: return hungry if point.x < 800 else sick
	for first: Vector2 in [fruit, heart]:
		camera._forget_taps()
		var next := heart if first == fruit else fruit
		var chosen := hungry if first == fruit else sick
		check(_tap(camera, first) == chosen, "tap the first sign")
		check(_tap(camera, next) == (sick if next == heart else hungry), "the other sign still precedes the farm")
		check(_tap(camera, first) == chosen, "switch back to the first sign")
		check(_tap(camera, first) == farm, "repeat on that sign to reach the farm")
		check(_tap(camera, first) == chosen, "after the farm the cycle starts again")
	host.free()


## _sync_dragons gỡ con rồng khỏi đàn ngay, nhưng va chạm còn tới cuối khung hình.
func test_departed_dragon_does_not_cover_the_farm() -> void:
	var host := SubViewport.new()
	host.own_world_3d = true
	host.size = Vector2i(1280, 720)
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var farm := WorldTarget.new(WorldTarget.Kind.BUILDING, "farm", Vector3.ONE)
	farm.position = IslandCamera.CENTER
	host.add_child(farm)
	var view := Node3D.new()
	view.position = farm.position + camera.basis.z * 2.0
	host.add_child(view)
	var dragon := WorldTarget.new(WorldTarget.Kind.DRAGON, "leaving", Vector3.ONE)
	view.add_child(dragon)
	var point := camera.unproject_position(view.position + Vector3.UP * 0.5)
	check(camera._target_at(point) == dragon, "hit the visible dragon first")
	view.hide()
	check(camera._target_at(point) == farm, "hidden dragon yields to the building")
	view.show()
	view.queue_free()
	check(_tap(camera, point) == farm, "tap through a departing dragon in the same frame")
	camera._forget_taps()
	camera.floating = func(_at: Vector2) -> WorldTarget: return dragon
	check(_tap(camera, point) == farm, "a stale sign cannot select a departed dragon")
	host.free()


func test_cancelled_foundation_does_not_steal_a_tap_in_its_last_frame() -> void:
	var host := SubViewport.new()
	host.own_world_3d = true
	host.size = Vector2i(1600, 720)
	Session.add_child(host)
	var camera := IslandCamera.new()
	host.add_child(camera)
	var farm := BuildingState.new()
	farm.id = "farm"
	farm.type_id = "BLD_004"
	farm.x = 31
	farm.y = 31
	var view := BuildingView.new(farm)
	host.add_child(view)
	var point := camera.unproject_position(view.position + Vector3.UP * view.height * 0.4)
	check(camera._target_at(point) == view.target, "a live foundation is selectable")
	# _sync_buildings bỏ nhà khỏi đảo trước khi Godot gỡ va chạm của nó.
	view.queue_free()
	check(camera._target_at(point) == null, "return the cleared plot to the ground")
	var dragon := WorldTarget.new(WorldTarget.Kind.DRAGON, "behind", Vector3.ONE)
	dragon.position = camera.ground_at(point)
	host.add_child(dragon)
	camera.floating = func(_at: Vector2) -> WorldTarget: return view.target
	check(_tap(camera, point) == dragon, "ignore the old icon and hit box together")
	host.free()


func test_cleared_obstacle_releases_its_hit_box_immediately() -> void:
	var host := SubViewport.new()
	host.own_world_3d = true
	host.size = Vector2i(1280, 720)
	Session.add_child(host)
	var camera := IslandCamera.new()
	var wild := ObstacleView.new()
	host.add_child(camera)
	host.add_child(wild)
	var state := IslandState.new()
	var bush := ObstacleState.new()
	bush.id = "bush"
	bush.type_id = "OBS_001"
	bush.cell = Vector2i(32, 32)
	state.wild[bush.id] = bush
	wild.refresh(state)
	var target := wild._targets[bush.id]
	target.force_update_transform()
	var point := camera.unproject_position(target.global_position + Vector3.UP * 0.5)
	check(camera._target_at(point) == target, "still standing")
	state.wild.erase(bush.id)
	wild.refresh(state)
	check(_tap(camera, point) == null, "the removed bush no longer consumes a tap")
	host.free()
