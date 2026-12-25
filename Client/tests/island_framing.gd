extends Node
## godot --headless --path Client res://tests/island_framing.tscn

var _failures: int = 0


func _ready() -> void:
	var camera: IslandCamera = preload("res://scripts/world/island_framing.gd").new()
	var host := SubViewport.new()
	host.size = Vector2i(1280, 720)
	add_child(host)
	host.add_child(camera)
	var centre := IslandCamera.CENTER
	var corner := Vector3(1.5, 0, 1.5)
	var frames := [Vector2i(1280, 720), Vector2i(1600, 720), Vector2i(2340, 1080), Vector2i(2400, 1080)]
	for frame: Vector2i in frames:
		camera._set_view(centre, IslandCamera.START_DISTANCE)
		host.size = frame
		await get_tree().process_frame
		var width := camera.unproject_position(centre + corner).distance_to(camera.unproject_position(centre - corner))
		var share := 0.20 if frame.x == 1280 else 0.21
		_check(absf(width - frame.y * share) < 0.5, "Sai tỉ lệ ở %s" % frame)
		_check(is_equal_approx(host.scaling_3d_scale, 1.0), "Thay độ phân giải 3D")
		camera._zoom(1.0, Vector2(frame) * 0.5)
		_check(camera.distance() == IslandCamera.START_DISTANCE, "Chỉ kéo ngang mà đổi cự ly")
		var finger := Vector2(frame) * Vector2(0.43, 0.52)
		var anchor := camera.ground_at(finger)
		camera._zoom(0.88, finger)
		_check(camera.ground_at(finger).distance_to(anchor) < 0.001, "Lệch điểm chạm ở %s" % frame)
		# Tách hoặc chụm hai ngón phải phóng ảnh theo đúng tỉ lệ ở cả hai phía mức mở đảo.
		for start: float in [40.0, IslandCamera.START_DISTANCE, 68.0]:
			for factor: float in [0.8, 1.25]:
				camera._set_view(centre, start)
				var middle := Vector2(frame) * 0.5
				var before := camera.unproject_position(centre + corner)
				camera._zoom(factor, middle)
				var expected := middle + (before - middle) / factor
				var actual := camera.unproject_position(centre + corner)
				var error := actual.distance_to(expected)
				_check(error < 0.1, "Lệch %.2f px ở %s, cự ly %s, hệ số %s" % [error, frame, start, factor])
		camera._zoom(0.01, finger)
		_check(is_equal_approx(camera.distance(), IslandCamera.NEAR_DISTANCE), "Vượt cận gần")
		camera._zoom(10.0, finger)
		_check(is_equal_approx(camera.distance(), IslandCamera.FAR_DISTANCE), "Vượt cận xa")
		var last := INF
		for step in range(28, 111):
			camera._set_view(centre, float(step))
			var now := camera.unproject_position(centre + corner).distance_to(camera.unproject_position(centre - corner))
			_check(now < last, "Đảo đổi chiều thu phóng ở %d" % step)
			last = now
			if step == 28 or step >= 84:
				_check(is_equal_approx(camera.fov, 20.0), "Đổi góc nhìn cận hoặc toàn đảo")
	if _failures == 0:
		print("OK 4 khung hình, 24 lần thu phóng, điểm chạm và giới hạn camera")
	get_tree().quit(0 if _failures == 0 else 1)


func _check(condition: bool, message: String) -> void:
	if not condition:
		_failures += 1
		push_error(message)
