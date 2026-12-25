extends TestCase
## UX04 F-22. Thử bộ đếm bằng hàm cục bộ, không gửi lệnh thả rồng.


func _press(host: SubViewport, point: Vector2, down: bool) -> void:
	var event := InputEventMouseButton.new()
	event.position = point
	event.button_index = MOUSE_BUTTON_LEFT
	event.button_mask = MOUSE_BUTTON_MASK_LEFT if down else 0
	event.pressed = down
	host.push_input(event, true)


func _move(host: SubViewport, point: Vector2, down: bool) -> void:
	var event := InputEventMouseMotion.new()
	event.position = point
	event.button_mask = MOUSE_BUTTON_MASK_LEFT if down else 0
	host.push_input(event, true)


func test_hold_requires_two_uninterrupted_seconds() -> void:
	var host := SubViewport.new()
	host.size = Vector2i(640, 360)
	Session.add_child(host)
	var calls: Array[int] = [0]
	var button := HoldButton.new("Hold", func() -> void: calls[0] += 1)
	button.position = Vector2(40, 40)
	button.size = Vector2(250, 90)
	host.add_child(button)
	var inside := Vector2(100, 80)
	for reason: String in ["slide", "pause", "focus", "tab", "release", "disable", "resize"]:
		_move(host, inside, false)
		_press(host, inside, true)
		check(button.is_processing(), reason + " starts the hold")
		button._process(1.5)
		match reason:
			"slide":
				_move(host, Vector2(420, 230), true)
				_move(host, inside, true)
			"pause": button.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
			"focus": button.notification(Node.NOTIFICATION_APPLICATION_FOCUS_OUT)
			"tab":
				button.grab_focus()
				button.release_focus()
			"release": _press(host, inside, false)
			"disable": button.disabled = true
			"resize": host.size = Vector2i(960, 432)
		check(not button.is_processing(), reason + " cancels the hold")
		equal(button._line.size, Vector2.ZERO, reason + " clears progress")
		if button.is_processing():
			button._process(0.6)
		equal(calls[0], 0, reason + " never confirms")
		_press(host, inside, false)
		button.disabled = false
		calls[0] = 0
	_press(host, inside, true)
	button._process(1.9)
	equal(calls[0], 0, "fresh press starts from zero")
	button._process(0.1)
	equal(calls[0], 1, "a full hold confirms once")
	check(not button.is_processing(), "keeping the button down cannot repeat the action")
	_press(host, inside, false)
	host.free()


func test_closing_screen_cancels_the_last_frame_of_a_hold() -> void:
	var host := SubViewport.new()
	host.size = Vector2i(640, 360)
	Session.add_child(host)
	var screen := Control.new()
	host.add_child(screen)
	var dialog := Control.new()
	screen.add_child(dialog)
	var calls: Array[int] = [0]
	var button := HoldButton.new("Hold", func() -> void: calls[0] += 1)
	button.size = Vector2(250, 90)
	dialog.add_child(button)
	_press(host, Vector2(100, 40), true)
	check(button.is_processing(), "hold started inside the dialog")
	button._process(HoldButton.SECONDS - 0.01)
	# Router gỡ cả màn bằng queue_free, nút vẫn còn trong cây đến cuối khung.
	screen.queue_free()
	if button.is_processing():
		button._process(0.02)
	equal(calls[0], 0, "a closing screen must not confirm")
	check(not button.is_processing(), "the old hold has ended")
	host.free()
