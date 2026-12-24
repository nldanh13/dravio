extends TestCase


func _touch(camera: IslandCamera, point: Vector2, down: bool, canceled: bool = false) -> void:
	var event := InputEventScreenTouch.new()
	event.position = point
	event.pressed = down
	event.canceled = canceled
	camera._unhandled_input(event)


func _drag(camera: IslandCamera, canceled: bool) -> void:
	var start := Vector2(640, 360)
	_touch(camera, start, true)
	var drag := InputEventScreenDrag.new()
	drag.position = start + Vector2(120, 0)
	camera._unhandled_input(drag)
	_touch(camera, drag.position, false, canceled)


func _finish_glide(camera: IslandCamera) -> void:
	if camera._glide != null and camera._glide.is_running():
		camera._glide.custom_step(1.0)


func test_canceled_drag_stops_without_momentum() -> void:
	var before: bool = Settings.reduced_motion
	Settings.reduced_motion = false
	var camera := IslandCamera.new()
	Session.add_child(camera)
	var start := camera.view()
	_drag(camera, true)
	var stopped := camera.view()
	check(not start.is_equal_approx(stopped), "drag moved the island")
	_finish_glide(camera)
	check(camera.view().is_equal_approx(stopped), "cancel must not coast")
	camera.restore(start)
	_drag(camera, false)
	var released := camera.view()
	_finish_glide(camera)
	check(not camera.view().is_equal_approx(released), "normal release still coasts")
	camera.free()
	Settings.reduced_motion = before


func test_interruption_breaks_the_double_tap() -> void:
	var point := Vector2(640, 360)
	for reason: int in [0, Node.NOTIFICATION_APPLICATION_FOCUS_OUT, Node.NOTIFICATION_APPLICATION_PAUSED]:
		var camera := IslandCamera.new()
		Session.add_child(camera)
		var start := camera.distance()
		_touch(camera, point, true)
		_touch(camera, point, false)
		_touch(camera, point, true)
		if reason == 0:
			_touch(camera, point, false, true)
		else:
			camera.notification(reason)
		_touch(camera, point, true)
		_touch(camera, point, false)
		_finish_glide(camera)
		equal(camera.distance(), start, "first tap after interruption %d" % reason)
		_touch(camera, point, true)
		_touch(camera, point, false)
		_finish_glide(camera)
		equal(camera.distance(), IslandCamera.NEAR_DISTANCE, "fresh double tap %d" % reason)
		camera.free()
