class_name Contrast
extends RefCounted
## Chế độ tương phản cao (UX07 §2): nền đặc, chữ phụ đậm như chữ chính, mọi nút và thẻ có viền sẫm. Đích là 7:1.
## Sửa thẳng theme của dự án, nên màn nào dùng theme cũng đổi theo; tắt thì trả lại đúng bản gốc.

const INK: Color = Palette.TEXT
const EDGE: int = 3
const ERROR_INK: Color = Color("7d1f10")
## Nút vẽ bằng ảnh được thay bằng viên phẳng có viền.
const FACES: Dictionary[String, Color] = {"PrimaryButton": Palette.HONEY, "RoundButton": Palette.PANEL}

static var _on: bool = false
static var _boxes: Dictionary[String, StyleBox] = {}
static var _colors: Dictionary[String, Color] = {}


static func apply(on: bool) -> void:
	if on == _on:
		return
	_on = on
	var theme: Theme = ThemeDB.get_project_theme()
	if on:
		_raise(theme)
	else:
		for key: String in _boxes:
			theme.set_stylebox(key.get_slice("/", 1), key.get_slice("/", 0), _boxes[key])
		for key: String in _colors:
			theme.set_color(key.get_slice("/", 1), key.get_slice("/", 0), _colors[key])
		_boxes.clear()
		_colors.clear()


## Màu chữ riêng của một nhãn: tối đi khi cần tương phản cao, vì chữ đã nói hộ màu.
static func ink(color: Color) -> Color:
	return color.darkened(0.55) if _on else color


static func ratio(a: Color, b: Color) -> float:
	var one: float = a.srgb_to_linear().get_luminance() + 0.05
	var two: float = b.srgb_to_linear().get_luminance() + 0.05
	return maxf(one, two) / minf(one, two)


static func _raise(theme: Theme) -> void:
	for type: String in theme.get_color_type_list():
		for id: String in theme.get_color_list(type):
			var color: Color = theme.get_color(id, type)
			var next: Color = INK if color.is_equal_approx(Palette.TEXT_SOFT) or color.is_equal_approx(Palette.TEXT_FAINT) else ERROR_INK if color.is_equal_approx(Palette.DANGER_TEXT) else color
			if next != color:
				_colors["%s/%s" % [type, id]] = color
				theme.set_color(id, type, next)
	for type: String in theme.get_stylebox_type_list():
		var is_button: bool = type == "Button" or theme.get_type_variation_base(type) == &"Button"
		if not is_button and type != "PanelContainer" and theme.get_type_variation_base(type) != &"PanelContainer":
			continue
		for id: String in theme.get_stylebox_list(type):
			var old: StyleBox = theme.get_stylebox(id, type)
			var next: StyleBoxFlat = _solid(old, type, id)
			if next != null:
				_boxes["%s/%s" % [type, id]] = old
				theme.set_stylebox(id, type, next)


## Bản đặc và có viền của một nền, null nếu nền đó giữ nguyên.
static func _solid(old: StyleBox, type: String, id: String) -> StyleBoxFlat:
	if id == "focus":
		return null
	var box: StyleBoxFlat = null
	if old is StyleBoxFlat:
		box = old.duplicate()
	elif old is StyleBoxTexture and FACES.has(type):
		box = StyleBoxFlat.new()
		box.bg_color = Palette.SHUT if id == "disabled" else FACES[type].darkened(0.12) if id.contains("pressed") else FACES[type]
		box.set_corner_radius_all(100 if type == "RoundButton" else 24)
		for side: Side in [SIDE_LEFT, SIDE_TOP, SIDE_RIGHT, SIDE_BOTTOM]:
			box.set_content_margin(side, old.get_content_margin(side))
	else:
		return null
	box.bg_color.a = 1.0
	# Khung gỗ và thanh tiêu đề đã có viền riêng.
	if type in ["WindowPanel", "ScreenPanel", "HeaderPanel", "BadgePanel", "ToastPanel"]:
		return box
	box.border_color = INK
	for side: Side in [SIDE_LEFT, SIDE_TOP, SIDE_RIGHT, SIDE_BOTTOM]:
		box.set_border_width(side, maxi(EDGE, box.get_border_width(side)))
	return box
