class_name HealthBar
extends ProgressBar
## Thanh máu trong trận: máu thật đổi ngay, vệt nhạt phía sau rút chậm để thấy vừa mất bao nhiêu.

const HOLD_SECONDS: float = 0.12
const DRAIN_SECONDS: float = 0.28

var _now: ProgressBar
var _drain: Tween


func _init(bar_size: Vector2, foe: bool = false, text: String = "") -> void:
	var made: ProgressBar = UiKit.bar(1.0)
	_now = UiKit.bar(1.0, text)
	max_value = made.max_value
	step = made.step
	value = 1.0
	made.free()
	show_percentage = false
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	size_flags_vertical = Control.SIZE_SHRINK_CENTER
	custom_minimum_size = bar_size
	size = bar_size
	_now.custom_minimum_size = Vector2.ZERO
	UiKit.fill(_now)
	_now.add_theme_stylebox_override("background", StyleBoxEmpty.new())
	add_child(_now)
	_tint(self, Color("fff1c4"))
	if foe:
		_tint(_now, Palette.DANGER.lightened(0.15))


## Chữ nằm trên thanh, chỉ có khi thanh được tạo cùng chữ.
func set_text(text: String) -> void:
	(_now.get_child(0) as Label).text = text


func set_ratio(ratio: float) -> void:
	if is_equal_approx(ratio, _now.value):
		return
	_now.value = ratio
	if _drain != null:
		_drain.kill()
	if ratio >= value or Settings.reduced_motion or not is_inside_tree():
		value = ratio
		return
	_drain = create_tween()
	_drain.tween_interval(HOLD_SECONDS)
	_drain.tween_property(self, "value", ratio, DRAIN_SECONDS).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_QUAD)


static func _tint(bar: ProgressBar, color: Color) -> void:
	var fill: StyleBoxTexture = bar.get_theme_stylebox("fill", "ProgressBar").duplicate()
	fill.modulate_color = color
	bar.add_theme_stylebox_override("fill", fill)
