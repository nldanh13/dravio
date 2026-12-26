class_name Juice
extends RefCounted
## Chuyển động phản hồi ngắn của giao diện. Chỉ dùng offset_transform nên không động tới bố cục hay vùng chạm;
## bật Giảm chuyển động thì không chạy cái nào.

const PRESS: float = 0.06
const OPEN: float = 0.16
## Ngón tay xê dịch dưới chừng này px vẫn là chạm.
const TAP_SLACK: float = 16.0
## Tìm câu lý do trong mấy khung bao quanh nút, không lan ra cả màn.
const REASON_STEPS: int = 3


## Rung nhẹ, chỉ khi người chơi bật rung.
static func buzz(milliseconds: int) -> void:
	if Settings.vibration:
		Input.vibrate_handheld(milliseconds, 0.3)


## Nút co nhẹ khi ngón tay còn giữ, nảy lại khi thả.
static func pressable(node: Button, small: float) -> void:
	node.button_down.connect(func() -> void: _scale(node, small, PRESS, Tween.TRANS_SINE))
	node.button_up.connect(func() -> void: _scale(node, 1.0, PRESS * 3.0, Tween.TRANS_BACK))


## Chạm nút đang khóa: lắc ngang, tiếng từ chối, và câu lý do gần đó nảy lên để mắt tìm thấy (S20 §8).
## Đợi thả tay tại chỗ mới tính là chạm, vì ngón tay đặt lên nút khóa cũng có thể là để cuộn.
static func explain_lock(node: Button) -> void:
	var from: Array[Vector2] = [Vector2.INF]
	node.gui_input.connect(func(event: InputEvent) -> void:
		var tap: InputEventMouseButton = event as InputEventMouseButton
		if tap == null or tap.button_index != MOUSE_BUTTON_LEFT:
			return
		if tap.pressed:
			from[0] = tap.global_position if node.disabled else Vector2.INF
		elif node.disabled and from[0].distance_to(tap.global_position) < TAP_SLACK:
			refuse(node))


static func refuse(node: Button) -> void:
	AudioManager.play(AudioManager.Cue.DENIED)
	var reason: Label = reason_near(node)
	if reason != null:
		bump(reason, 1.08)
	if Settings.reduced_motion or not node.is_inside_tree():
		return
	_enable(node)
	var tween: Tween = node.create_tween()
	for shift: float in [7.0, -7.0, 5.0, 0.0] as Array[float]:
		tween.tween_property(node, "offset_transform_position", Vector2(shift, 0), 0.04).set_trans(Tween.TRANS_SINE)


## Câu lý do màu đỏ đứng gần nút nhất, null nếu không có.
static func reason_near(node: Control) -> Label:
	var around: Node = node.get_parent()
	for step: int in REASON_STEPS:
		if around == null or around is GameWindow:
			return null
		for found: Node in around.find_children("*", "Label", true, false):
			var label: Label = found as Label
			if label.theme_type_variation == "ErrorLabel" and label.is_visible_in_tree():
				return label
		around = around.get_parent()
	return null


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
static func bump(node: Control, size: float = 1.22) -> void:
	if Settings.reduced_motion:
		return
	_enable(node)
	node.offset_transform_scale = Vector2.ONE * size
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
