class_name ToggleSwitch
extends Button
## Công tắc bật tắt: vị trí núm và dấu ✓ cho biết trạng thái, không chỉ dựa vào màu.

const SIZE: Vector2 = Vector2(112, 64)


func _init(caption: String, on: bool, flip: Callable) -> void:
	theme_type_variation = "GhostButton"
	toggle_mode = true
	set_pressed_no_signal(on)
	custom_minimum_size = SIZE
	size_flags_vertical = Control.SIZE_SHRINK_CENTER
	accessibility_name = "%s: %s" % [caption, I18n.t("ui.set.on" if on else "ui.set.off")]
	pressed.connect(func() -> void:
		AudioManager.play(AudioManager.Cue.TAP)
		flip.call())


func _draw() -> void:
	var track: StyleBoxFlat = StyleBoxFlat.new()
	track.set_corner_radius_all(24)
	track.bg_color = Palette.MOSS if button_pressed else Palette.SHUT.darkened(0.12)
	if Settings.high_contrast:
		track.set_border_width_all(Contrast.EDGE)
		track.border_color = Contrast.INK
	var box: Rect2 = Rect2((size - Vector2(100, 48)) / 2, Vector2(100, 48))
	draw_style_box(track, box)
	var spot: Vector2 = Vector2(box.end.x - 24 if button_pressed else box.position.x + 24, size.y / 2)
	draw_circle(spot + Vector2(0, 3), 20, Color(Palette.TEXT, 0.25), true, -1.0, true)
	draw_circle(spot, 20, Palette.PANEL, true, -1.0, true)
	if button_pressed:
		var left: Vector2 = Vector2(box.position.x + 20, size.y / 2)
		draw_polyline(PackedVector2Array([left + Vector2(0, 1), left + Vector2(8, 9), left + Vector2(23, -8)]), Palette.TEXT_SCENE, 6.0, true)
