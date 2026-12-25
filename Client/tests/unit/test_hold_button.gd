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


func test_scrolling_while_holding_needs_a_new_full_press() -> void:
	var host := SubViewport.new()
	host.size = Vector2i(640, 360)
	Session.add_child(host)
	var calls: Array[int] = [0]
	var button := HoldButton.new("Hold", func() -> void: calls[0] += 1)
	button.size = Vector2(250, 90)
	host.add_child(button)
	var point := Vector2(100, 40)
	_press(host, point, true)
	button._process(0.55)
	# Khi FitScroll nhận cử chỉ, Button có thể bỏ qua cả button_up lẫn button_down kế tiếp.
	button.notification(Control.NOTIFICATION_SCROLL_BEGIN)
	check(not button.is_processing(), "scroll starts cancel the hold")
	_press(host, point, false)
	button.notification(Control.NOTIFICATION_SCROLL_END)
	if button.is_processing():
		button._process(1.6)
	equal(calls[0], 0, "no confirmation after releasing during scroll")
	_press(host, point, true)
	check(button.is_processing(), "the first new press starts normally")
	if button.is_processing():
		button._process(1.9)
		equal(calls[0], 0, "old progress is lost")
		button._process(0.2)
	equal(calls[0], 1, "the next full hold works")
	_press(host, point, false)
	host.free()


func test_moving_a_dialog_checks_the_last_pointer_position() -> void:
	var host := SubViewport.new()
	host.size = Vector2i(640, 360)
	Session.add_child(host)
	var dialog := Control.new()
	host.add_child(dialog)
	var calls: Array[int] = [0]
	var button := HoldButton.new("Hold", func() -> void: calls[0] += 1)
	button.position = Vector2(40, 40)
	button.size = Vector2(250, 90)
	dialog.add_child(button)
	var start := Vector2(140, 80)
	for trial: String in ["moved", "returned", "dragged", "inside"]:
		dialog.position = Vector2.ZERO
		calls[0] = 0
		_move(host, start, false)
		_press(host, start, true)
		button._process(0.6)
		var finger := start
		if trial == "dragged" or trial == "inside":
			finger.y += 25 if trial == "dragged" else -25
			_move(host, finger, true)
		check(button.is_processing(), trial + " starts on the button")
		# Dời cả hộp thoại trong cùng viewport, ngón tay không phát thêm sự kiện.
		dialog.position.y = -40 if trial == "dragged" else -65 if trial == "inside" else 105
		equal(button.get_global_rect().has_point(finger), trial == "inside", trial + " under finger")
		if trial == "returned":
			# Nút đã ra ngoài và trở về trước lượt đếm thời gian kế tiếp.
			button.force_update_transform()
			dialog.position = Vector2.ZERO
		if button.is_processing():
			button._process(0.4)
		equal(button.is_processing(), trial == "inside", trial + " still holding")
		if button.is_processing():
			button._process(1.1)
		equal(calls[0], 1 if trial == "inside" else 0, trial + " confirmations")
		_press(host, finger, false)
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
