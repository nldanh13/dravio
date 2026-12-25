class_name Juice
extends RefCounted
## Chuyển động phản hồi ngắn của giao diện. Chỉ dùng offset_transform nên không động tới bố cục hay vùng chạm;
## bật Giảm chuyển động thì không chạy cái nào.

const PRESS: float = 0.06
const OPEN: float = 0.16


## Rung nhẹ, chỉ khi người chơi bật rung.
static func buzz(milliseconds: int) -> void:
	if Settings.vibration:
		Input.vibrate_handheld(milliseconds, 0.3)


## Nút co nhẹ khi ngón tay còn giữ, nảy lại khi thả.
static func pressable(node: Button, small: float) -> void:
	node.button_down.connect(func() -> void: _scale(node, small, PRESS, Tween.TRANS_SINE))
	node.button_up.connect(func() -> void: _scale(node, 1.0, PRESS * 3.0, Tween.TRANS_BACK))


## Cửa sổ hiện ra: to dần tới cỡ thật và rõ dần.
static func pop_in(node: Control, from: float = 0.94) -> void:
	if Settings.reduced_motion:
		return
	_enable(node)
	node.offset_transform_scale = Vector2.ONE * from
	node.modulate.a = 0.0
	var tween: Tween = node.create_tween().set_parallel()
	tween.tween_property(node, "offset_transform_scale", Vector2.ONE, OPEN).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
	tween.tween_property(node, "modulate:a", 1.0, OPEN * 0.6)


## Trượt vào từ [param distance] px phía dưới (số âm là phía trên).
static func slide_in(node: Control, distance: float) -> void:
	if Settings.reduced_motion:
		return
	_enable(node)
	node.offset_transform_position = Vector2(0, distance)
	node.create_tween().tween_property(node, "offset_transform_position", Vector2.ZERO, OPEN).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)


## Nảy một nhịp để mắt nhận ra con số vừa tăng.
static func bump(node: Control) -> void:
	if Settings.reduced_motion:
		return
	_enable(node)
	node.offset_transform_scale = Vector2.ONE * 1.22
	node.create_tween().tween_property(node, "offset_transform_scale", Vector2.ONE, 0.3).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)


## Sáng lên rồi dịu lại mãi, cho thứ đang chờ được nhận.
static func glow(node: Control) -> void:
	if Settings.reduced_motion:
		return
	node.ready.connect(func() -> void:
		var tween: Tween = node.create_tween().set_loops()
		tween.tween_property(node, "self_modulate", Color(1.3, 1.25, 1.1), 0.7).set_trans(Tween.TRANS_SINE)
		tween.tween_property(node, "self_modulate", Color.WHITE, 0.7).set_trans(Tween.TRANS_SINE))


## Sáng bừng một nhịp rồi về màu thật, cho thứ vừa hiện ra đáng để ý.
static func flash(node: Control) -> void:
	if Settings.reduced_motion:
		return
	node.modulate = Color(1.5, 1.45, 1.25)
	node.ready.connect(func() -> void:
		node.create_tween().tween_property(node, "modulate", Color.WHITE, 0.2).set_delay(OPEN))


## Lắc hai nhịp nhỏ, như trứng sắp nở.
static func wobble(node: Control) -> void:
	if Settings.reduced_motion or not node.is_inside_tree():
		return
	_enable(node)
	var tween: Tween = node.create_tween()
	for angle: float in [0.1, -0.1, 0.06, 0.0]:
		tween.tween_property(node, "offset_transform_rotation", angle, 0.1).set_trans(Tween.TRANS_SINE)


static func _scale(node: Control, to: float, seconds: float, curve: Tween.TransitionType) -> void:
	if Settings.reduced_motion or not node.is_inside_tree():
		return
	_enable(node)
	node.create_tween().tween_property(node, "offset_transform_scale", Vector2.ONE * to, seconds).set_trans(curve).set_ease(Tween.EASE_OUT)


static func _enable(node: Control) -> void:
	node.offset_transform_enabled = true
	node.offset_transform_visual_only = true
	node.offset_transform_pivot_ratio = Vector2.ONE * 0.5
