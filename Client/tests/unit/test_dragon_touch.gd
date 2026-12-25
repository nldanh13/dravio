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
