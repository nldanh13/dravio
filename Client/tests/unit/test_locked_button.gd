extends TestCase
## Chạm nút khóa phải có phản hồi, và không bao giờ chạy việc của nút (S20 §8).


func _touch(node: Button, pressed: bool, at: Vector2) -> void:
	var event: InputEventMouseButton = InputEventMouseButton.new()
	event.button_index = MOUSE_BUTTON_LEFT
	event.pressed = pressed
	event.global_position = at
	node.gui_input.emit(event)


func test_a_tap_on_a_locked_button_shakes_it_but_a_scroll_does_not() -> void:
	var calm: bool = Settings.reduced_motion
	Settings.reduced_motion = false
	var ran: Array[int] = [0]
	var box: VBoxContainer = VBoxContainer.new()
	Session.add_child(box)
	var reason: Label = UiKit.label("vì sao", "ErrorLabel")
	box.add_child(reason)
	var node: Button = UiKit.button("Xây", func() -> void: ran[0] += 1)
	box.add_child(node)
	_touch(node, true, Vector2.ZERO)
	_touch(node, false, Vector2.ZERO)
	check(not node.offset_transform_enabled, "an open button does not shake")
	node.disabled = true
	_touch(node, true, Vector2.ZERO)
	_touch(node, false, Vector2(0, 80))
	check(not node.offset_transform_enabled, "scrolling over a locked button does nothing")
	equal(Juice.reason_near(node), reason, "the reason beside it is found")
	_touch(node, true, Vector2.ZERO)
	_touch(node, false, Vector2(3, 3))
	check(node.offset_transform_enabled and reason.offset_transform_enabled, "a tap shakes the button and lifts the reason")
	equal(ran[0], 0, "a locked button never acts")
	box.free()
	Settings.reduced_motion = calm
