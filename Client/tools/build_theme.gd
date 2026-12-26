extends SceneTree
## Sinh theme/dravio_theme.tres. Chạy: godot --headless --path <thư mục client> -s res://tools/build_theme.gd

const SKIN: String = "res://assets/skins/dravio_v2/"
const FONTS: String = "res://assets/fonts/"
const OUT: String = "res://theme/dravio_theme.tres"


func _initialize() -> void:
	var theme: Theme = Theme.new()
	theme.default_font = load(FONTS + "Nunito-SemiBold.ttf")
	theme.default_font_size = 24
	var bold: Font = load(FONTS + "Nunito-Bold.ttf")
	var heading: Font = load(FONTS + "Baloo2-Bold.ttf")

	theme.set_color("font_color", "Label", Palette.TEXT)
	_label(theme, "TitleLabel", heading, 34, Palette.TEXT)
	_label(theme, "HeadingLabel", heading, 27, Palette.TEXT)
	_label(theme, "SoftLabel", null, 22, Palette.TEXT_SOFT)
	_label(theme, "NumberLabel", bold, 24, Palette.TEXT)
	_label(theme, "ErrorLabel", bold, 22, Palette.DANGER_TEXT)
	_label(theme, "SceneLabel", bold, 22, Palette.TEXT_SCENE)
	theme.set_color("font_outline_color", "SceneLabel", Palette.TEXT)
	theme.set_constant("outline_size", "SceneLabel", 8)
	# Tiêu đề trên thanh gỗ và chữ trên thanh chỉ số: chữ sáng có viền để đọc được trên mọi nền.
	_label(theme, "WoodLabel", heading, 34, Palette.TEXT_WOOD)
	theme.set_color("font_outline_color", "WoodLabel", Palette.WOOD_DARK)
	theme.set_constant("outline_size", "WoodLabel", 8)
	_label(theme, "BarLabel", bold, 20, Palette.TEXT_SCENE)
	theme.set_color("font_outline_color", "BarLabel", Palette.TEXT)
	theme.set_constant("outline_size", "BarLabel", 6)
	_label(theme, "ToastLabel", bold, 24, Palette.TEXT_WOOD)

	# Nút thường: viên lì có chân nổi, nhấn thì lún. Nút vàng chỉ một cái mỗi màn.
	_button(theme, "Button", bold, 24, _pill(Palette.BUTTON, Palette.BUTTON_EDGE), _pill(Palette.BUTTON.lightened(0.2), Palette.BUTTON_EDGE),
		_sunk(_pill(Palette.BUTTON.darkened(0.05), Palette.BUTTON_EDGE)), _shut())
	theme.set_type_variation("PrimaryButton", "Button")
	_button(theme, "PrimaryButton", heading, 28, _honey(Palette.HONEY), _honey(Palette.HONEY.lightened(0.15)), _sunk(_honey(Palette.HONEY.darkened(0.05))), _shut(28))
	theme.set_type_variation("RoundButton", "Button")
	_button(theme, "RoundButton", bold, 20, _round(Palette.PANEL), _round(Palette.PANEL.lightened(0.5)), _sunk(_round(Palette.RAISED)), _round(Palette.SHUT))
	theme.set_type_variation("GhostButton", "Button")
	var empty: StyleBoxEmpty = StyleBoxEmpty.new()
	_button(theme, "GhostButton", bold, 24, empty, empty, empty, empty)
	theme.set_type_variation("TabButton", "Button")
	var tab: Color = Palette.PANEL.darkened(0.03)
	_button(theme, "TabButton", bold, 24, _pill(tab, Palette.PLANK), _pill(Palette.PANEL, Palette.PLANK),
		_pill(Palette.HONEY.lightened(0.1), Palette.HONEY_EDGE), _shut())

	# Ô trong lưới: chỉ đậm hơn nền một tông, không viền; ô đang chọn vàng nhạt.
	theme.set_type_variation("CellButton", "Button")
	_button(theme, "CellButton", bold, 22, _cell(Palette.CELL, Palette.PLANK), _cell(Palette.CELL.lightened(0.4), Palette.PLANK),
		_cell(Palette.SELECTED, Palette.HONEY_EDGE), _flat(Color(Palette.SHUT, 0.6), 16, 0, false))

	theme.set_stylebox("panel", "PanelContainer", _sheet(Palette.PANEL, 24, 20))
	theme.set_type_variation("CardPanel", "PanelContainer")
	theme.set_stylebox("panel", "CardPanel", _card(Palette.CARD, Palette.PLANK))
	theme.set_type_variation("ReadyPanel", "PanelContainer")
	theme.set_stylebox("panel", "ReadyPanel", _card(Palette.SELECTED, Palette.HONEY_EDGE.lerp(Palette.HONEY, 0.5)))
	# Ba bước tuổi của rồng: bước đang có được viền mật, hai bước kia để trần nhưng cùng lề.
	theme.set_type_variation("AgePanel", "PanelContainer")
	var stage: PaintedBox = _painted(Palette.SELECTED.lightened(0.35), Palette.SELECTED, 18, 6)
	stage.edge = Palette.HONEY_EDGE.lerp(Palette.HONEY, 0.5)
	stage.line = 2
	theme.set_stylebox("panel", "AgePanel", stage)
	theme.set_type_variation("PlainPanel", "PanelContainer")
	var plain: StyleBoxEmpty = StyleBoxEmpty.new()
	plain.set_content_margin_all(6)
	theme.set_stylebox("panel", "PlainPanel", plain)
	theme.set_type_variation("ToastPanel", "PanelContainer")
	var toast: PaintedBox = _painted(Color(Palette.TOAST.lightened(0.08), 0.95), Color(Palette.TOAST, 0.95), 24, 10)
	toast.rim = Color(Palette.HONEY, 0.3)
	_drop(toast, 12, 5)
	toast.content_margin_left = 26
	toast.content_margin_right = 26
	theme.set_stylebox("panel", "ToastPanel", toast)
	theme.set_type_variation("StripPanel", "PanelContainer")
	var strip: PaintedBox = _painted(Palette.CARD, Palette.PAPER, 26, 6)
	strip.edge = Palette.WOOD
	strip.line = 3
	strip.foot = 5
	strip.rim = Color(1, 1, 1, 0.9)
	_drop(strip, 8, 3)
	strip.content_margin_left = 16
	strip.content_margin_right = 16
	theme.set_stylebox("panel", "StripPanel", strip)
	theme.set_type_variation("ChipPanel", "PanelContainer")
	var chip: PaintedBox = _painted(Palette.PAPER, Palette.CARD, 18, 4)
	chip.edge = Palette.WOOD_DARK
	chip.line = 2
	chip.content_margin_left = 14
	chip.content_margin_right = 14
	theme.set_stylebox("panel", "ChipPanel", chip)
	theme.set_type_variation("BadgePanel", "PanelContainer")
	var badge: PaintedBox = _painted(Palette.DANGER, Palette.DANGER.darkened(0.1), 14, 0)
	badge.edge = Palette.CARD
	badge.line = 2
	badge.content_margin_left = 8
	badge.content_margin_right = 8
	theme.set_stylebox("panel", "BadgePanel", badge)
	# Cửa sổ nổi: khung gỗ, viền kem, nền giấy.
	theme.set_type_variation("WindowPanel", "PanelContainer")
	theme.set_stylebox("panel", "WindowPanel", _frame(24))
	# Màn con có thanh gỗ tiêu đề chạy sát khung, nên lề nội dung nằm ở bên trong.
	theme.set_type_variation("ScreenPanel", "PanelContainer")
	theme.set_stylebox("panel", "ScreenPanel", _frame(0))
	theme.set_type_variation("HeaderPanel", "PanelContainer")
	var header: PaintedBox = _painted(Palette.WOOD.lightened(0.1), Palette.WOOD.darkened(0.14), 24, 6)
	header.grain = load(SKIN + "wood.grain.png")
	header.rim = Color(1, 0.93, 0.75, 0.55)
	header.edge = Palette.WOOD_DARK
	header.foot = 5
	header.flat_base = true
	# Phủ qua mép bo của khung để không hở một đường sáng.
	header.spread = Vector4(7, 7, 7, 0)
	header.content_margin_left = 20
	header.content_margin_right = 10
	header.content_margin_bottom = 11
	theme.set_stylebox("panel", "HeaderPanel", header)

	theme.set_stylebox("background", "ProgressBar", _track())
	theme.set_stylebox("fill", "ProgressBar", _bar(Palette.MOSS))
	theme.set_font("font", "ProgressBar", bold)
	theme.set_font_size("font_size", "ProgressBar", 20)
	theme.set_color("font_color", "ProgressBar", Palette.TEXT)

	var field: StyleBoxFlat = _flat(Color.WHITE, 16, 16, false)
	field.border_color = Palette.WOOD
	field.set_border_width_all(2)
	var focused: StyleBoxFlat = field.duplicate()
	focused.border_color = Palette.BRAND
	focused.set_border_width_all(4)
	theme.set_stylebox("normal", "LineEdit", field)
	theme.set_stylebox("focus", "LineEdit", focused)
	theme.set_color("font_color", "LineEdit", Palette.TEXT)
	theme.set_color("font_placeholder_color", "LineEdit", Palette.TEXT_FAINT)
	theme.set_color("caret_color", "LineEdit", Palette.BRAND)
	theme.set_color("selection_color", "LineEdit", Palette.SELECTED)

	for slider: String in ["HSlider"]:
		var track: StyleBoxFlat = _flat(Palette.RAISED, 8, 0, false)
		track.content_margin_top = 8
		track.content_margin_bottom = 8
		var filled: StyleBoxFlat = track.duplicate()
		filled.bg_color = Palette.MOSS
		theme.set_stylebox("slider", slider, track)
		theme.set_stylebox("grabber_area", slider, filled)
		theme.set_stylebox("grabber_area_highlight", slider, filled)
		for icon: String in ["grabber", "grabber_highlight", "grabber_disabled"]:
			theme.set_icon(icon, slider, _knob())
	var thumb: StyleBoxFlat = _flat(Palette.WOOD, 5, 0, false)
	thumb.content_margin_left = 5
	thumb.content_margin_right = 5
	theme.set_stylebox("grabber", "VScrollBar", thumb)
	theme.set_stylebox("grabber_highlight", "VScrollBar", thumb)
	theme.set_stylebox("grabber_pressed", "VScrollBar", thumb)
	theme.set_stylebox("scroll", "VScrollBar", StyleBoxEmpty.new())
	# Bóng mờ ở mép cho biết danh sách còn dài.
	theme.set_color("scroll_hint_vertical_color", "ScrollContainer", Color(Palette.WOOD_DARK, 0.55))

	for box: String in ["HBoxContainer", "VBoxContainer"]:
		theme.set_constant("separation", box, 12)
	theme.set_constant("h_separation", "GridContainer", 16)
	theme.set_constant("v_separation", "GridContainer", 16)

	var error: Error = ResourceSaver.save(theme, OUT)
	print("theme: ", error_string(error))
	quit(0 if error == OK else 1)


func _knob() -> ImageTexture:
	var art: Texture2D = load(SKIN + "button.round.png")
	var picture: Image = art.get_image()
	picture.decompress()
	picture.resize(48, 48, Image.INTERPOLATE_LANCZOS)
	return ImageTexture.create_from_image(picture)


func _label(theme: Theme, type: String, font: Font, size: int, color: Color) -> void:
	theme.set_type_variation(type, "Label")
	if font != null:
		theme.set_font("font", type, font)
	theme.set_font_size("font_size", type, size)
	theme.set_color("font_color", type, color)


func _button(theme: Theme, type: String, font: Font, size: int, normal: StyleBox, hover: StyleBox, pressed: StyleBox, disabled: StyleBox) -> void:
	theme.set_stylebox("normal", type, normal)
	theme.set_stylebox("hover", type, hover)
	theme.set_stylebox("pressed", type, pressed)
	theme.set_stylebox("hover_pressed", type, pressed)
	theme.set_stylebox("disabled", type, disabled)
	var focus: StyleBoxFlat = _flat(Color.TRANSPARENT, 20, 0, false)
	focus.draw_center = false
	focus.border_color = Palette.BRAND
	focus.set_border_width_all(3)
	theme.set_stylebox("focus", type, focus)
	theme.set_font("font", type, font)
	theme.set_font_size("font_size", type, size)
	for state: String in ["font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color"]:
		theme.set_color(state, type, Palette.TEXT)
	theme.set_color("font_disabled_color", type, Palette.TEXT_SOFT)


## Viên có chân nổi, sáng ở trên và ấm dần xuống dưới.
func _pill(color: Color, edge: Color) -> PaintedBox:
	var box: PaintedBox = _painted(color.lightened(0.32), color.darkened(0.02), 22, 9)
	box.content_margin_left = 22
	box.content_margin_right = 22
	box.content_margin_bottom = 14
	box.edge = edge
	box.foot = 5
	box.rim = Color(1, 1, 1, 0.75)
	_drop(box, 4, 3)
	return box


## Nút chính: vàng mật, viền đậm ôm quanh để nổi hẳn khỏi thẻ.
func _honey(color: Color) -> PaintedBox:
	var box: PaintedBox = _pill(color, Palette.HONEY_EDGE)
	box.top = color.lightened(0.4)
	box.bottom = color.lerp(Color("ff9d2e"), 0.5)
	box.radius = 28
	box.line = 3
	box.foot = 8
	box.content_margin_left = 26
	box.content_margin_right = 26
	box.rim = Color(1, 1, 1, 0.9)
	_drop(box, 8, 4)
	return box


func _round(color: Color) -> PaintedBox:
	var box: PaintedBox = _painted(color, color.lerp(Palette.PLANK, 0.55), 100, 0)
	box.edge = Palette.WOOD
	box.line = 4
	box.foot = 8
	box.rim = Color(1, 1, 1, 0.9)
	_drop(box, 8, 4)
	return box


## Nút đang nhấn: mặt hạ xuống sát chân.
func _sunk(box: PaintedBox) -> PaintedBox:
	box.foot = maxi(box.line, 1)
	box.sink = 4
	box.shade_size = 2
	if box.content_margin_bottom > 0:
		box.content_margin_top += 4
		box.content_margin_bottom -= 4
	return box


## Nút đang khóa: phẳng và xám, không có chân.
func _shut(radius: int = 22) -> StyleBoxFlat:
	var box: StyleBoxFlat = _flat(Palette.SHUT, radius, 9, false)
	box.content_margin_left = 22
	box.content_margin_right = 22
	box.content_margin_bottom = 14
	return box


func _cell(color: Color, edge: Color) -> PaintedBox:
	var box: PaintedBox = _painted(color.lightened(0.5), color, 16, 0)
	box.edge = edge
	box.foot = 4
	box.rim = Color(1, 1, 1, 0.9)
	return box


## Thẻ sáng nằm trên giấy, mép dưới sẫm hơn một chút thay cho đường viền.
func _card(color: Color, edge: Color) -> PaintedBox:
	var box: PaintedBox = _painted(color.lightened(0.3), color, 18, 16)
	box.edge = edge
	box.foot = 3
	_drop(box, 5, 2)
	return box


func _sheet(color: Color, radius: int, margin: int) -> PaintedBox:
	var box: PaintedBox = _painted(color.lightened(0.4), color.lerp(Palette.PAPER, 0.5), radius, margin)
	box.edge = Palette.WOOD
	box.line = 4
	box.foot = 8
	box.rim = Color.WHITE
	_drop(box, 14, 6)
	return box


## Khung gỗ có vân, rãnh tối phía trong rồi tới mặt giấy.
func _frame(margin: int) -> PaintedBox:
	var paper: PaintedBox = _painted(Palette.PAPER.lightened(0.25), Palette.PAPER, 22, 0)
	paper.edge = Palette.WOOD_DARK
	paper.line = 2
	var box: PaintedBox = _painted(Palette.WOOD.lightened(0.1), Palette.WOOD.darkened(0.1), 32, margin + 8)
	box.grain = load(SKIN + "wood.grain.png")
	box.edge = Palette.WOOD_DARK
	box.line = 2
	box.foot = 6
	box.rim = Color(1, 0.93, 0.75, 0.6)
	box.inlay = paper
	box.inlay_margin = Vector4(6, 6, 6, 10)
	box.content_margin_bottom = margin + 12
	_drop(box, 24, 10)
	return box


func _track() -> PaintedBox:
	var box: PaintedBox = _painted(Palette.PLANK.darkened(0.22), Palette.PLANK, 15, 16)
	box.edge = Palette.WOOD_DARK.lerp(Palette.WOOD, 0.4)
	box.line = 2
	return box


## Ruột thanh thu vào một chút để thấy rãnh quanh nó.
func _bar(color: Color) -> PaintedBox:
	var box: PaintedBox = _painted(color.lightened(0.24), color.darkened(0.06), 12, 0)
	box.spread = Vector4(-3, -3, -3, -3)
	box.rim = Color(1, 1, 1, 0.55)
	box.content_margin_left = 12
	box.content_margin_right = 12
	return box


func _painted(top: Color, bottom: Color, radius: int, margin: int) -> PaintedBox:
	var box: PaintedBox = PaintedBox.new()
	box.top = top
	box.bottom = bottom
	box.radius = radius
	box.set_content_margin_all(margin)
	return box


func _drop(box: PaintedBox, size: int, down: float) -> void:
	box.shade = Palette.SHADOW
	box.shade_size = size
	box.shade_drop = down


func _flat(color: Color, radius: int, margin: int, shadow: bool) -> StyleBoxFlat:
	var box: StyleBoxFlat = StyleBoxFlat.new()
	box.bg_color = color
	box.set_corner_radius_all(radius)
	box.set_content_margin_all(margin)
	if shadow:
		box.shadow_color = Palette.SHADOW
		box.shadow_size = 10
		box.shadow_offset = Vector2(0, 5)
	return box

