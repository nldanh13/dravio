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
		_sunk(_pill(Palette.BUTTON.darkened(0.06), Palette.BUTTON_EDGE)), _shut())
	theme.set_type_variation("PrimaryButton", "Button")
	_button(theme, "PrimaryButton", heading, 28, _slice("button.primary", 40, Color.WHITE), _slice("button.primary", 40, Color(1.04, 1.04, 1.04)),
		_slice("button.primary", 40, Color(0.9, 0.87, 0.82)), _slice("button.primary", 40, Color(0.86, 0.84, 0.8, 0.6)))
	theme.set_type_variation("RoundButton", "Button")
	_button(theme, "RoundButton", bold, 20, _slice("button.round", 80, Color.WHITE, 0), _slice("button.round", 80, Color.WHITE, 0),
		_slice("button.round", 80, Color(0.9, 0.87, 0.82), 0), _slice("button.round", 80, Color(1, 1, 1, 0.5), 0))
	theme.set_type_variation("GhostButton", "Button")
	var empty: StyleBoxEmpty = StyleBoxEmpty.new()
	_button(theme, "GhostButton", bold, 24, empty, empty, empty, empty)
	theme.set_type_variation("TabButton", "Button")
	var tab: Color = Palette.PANEL.darkened(0.03)
	_button(theme, "TabButton", bold, 24, _pill(tab, Palette.PLANK), _pill(Palette.PANEL, Palette.PLANK),
		_pill(Palette.HONEY.lightened(0.2), Palette.HONEY_EDGE), _shut())

	# Ô trong lưới: chỉ đậm hơn nền một tông, không viền; ô đang chọn vàng nhạt.
	theme.set_type_variation("CellButton", "Button")
	_button(theme, "CellButton", bold, 22, _cell(Palette.RAISED.lightened(0.15), Palette.PLANK), _cell(Palette.RAISED.lightened(0.35), Palette.PLANK),
		_cell(Palette.SELECTED, Palette.HONEY_EDGE), _flat(Color(Palette.SHUT, 0.45), 14, 0, false))

	theme.set_stylebox("panel", "PanelContainer", _flat(Palette.PANEL, 22, 20, true))
	theme.set_type_variation("CardPanel", "PanelContainer")
	theme.set_stylebox("panel", "CardPanel", _flat(Palette.RAISED, 18, 16, false))
	theme.set_type_variation("ReadyPanel", "PanelContainer")
	var ready: StyleBoxFlat = _flat(Palette.SELECTED, 18, 16, false)
	ready.border_color = Palette.HONEY
	ready.border_width_left = 8
	theme.set_stylebox("panel", "ReadyPanel", ready)
	theme.set_type_variation("ToastPanel", "PanelContainer")
	var toast: StyleBoxFlat = _flat(Palette.TOAST, 24, 10, true)
	toast.content_margin_left = 26
	toast.content_margin_right = 26
	theme.set_stylebox("panel", "ToastPanel", toast)
	theme.set_type_variation("StripPanel", "PanelContainer")
	var strip: StyleBoxFlat = _flat(Color(Palette.PANEL, 0.88), 26, 6, false)
	strip.content_margin_left = 16
	strip.content_margin_right = 16
	theme.set_stylebox("panel", "StripPanel", strip)
	theme.set_type_variation("ChipPanel", "PanelContainer")
	var chip: StyleBoxFlat = _flat(Palette.RAISED, 18, 4, false)
	chip.content_margin_left = 14
	chip.content_margin_right = 14
	theme.set_stylebox("panel", "ChipPanel", chip)
	theme.set_type_variation("BadgePanel", "PanelContainer")
	var badge: StyleBoxFlat = _flat(Palette.DANGER, 14, 0, false)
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
	var header: StyleBoxFlat = _flat(Palette.WOOD, 0, 6, false)
	header.corner_radius_top_left = 20
	header.corner_radius_top_right = 20
	header.content_margin_left = 24
	header.content_margin_right = 10
	header.content_margin_bottom = 11
	header.border_color = Palette.WOOD_DARK
	# Phủ qua mép bo của khung để không hở một đường sáng.
	for side: Side in [SIDE_LEFT, SIDE_TOP, SIDE_RIGHT]:
		header.set_expand_margin(side, 3)
	header.border_width_bottom = 5
	theme.set_stylebox("panel", "HeaderPanel", header)

	theme.set_stylebox("background", "ProgressBar", _bar("bar.track", Color.WHITE))
	theme.set_stylebox("fill", "ProgressBar", _bar("bar.fill", Palette.MOSS.lightened(0.15)))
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


func _pill(color: Color, edge: Color) -> StyleBoxFlat:
	var box: StyleBoxFlat = _flat(color, 22, 9, false)
	box.content_margin_left = 22
	box.content_margin_right = 22
	box.content_margin_bottom = 14
	box.border_color = edge
	box.border_width_bottom = 5
	return box


## Nút đang nhấn: mặt hạ xuống sát chân.
func _sunk(box: StyleBoxFlat) -> StyleBoxFlat:
	box.border_width_bottom = 1
	box.expand_margin_top = -4
	box.content_margin_top += 4
	box.content_margin_bottom -= 4
	return box


## Nút đang khóa: phẳng và xám, không có chân.
func _shut() -> StyleBoxFlat:
	var box: StyleBoxFlat = _pill(Palette.SHUT, Palette.SHUT)
	box.border_width_bottom = 0
	return box


func _cell(color: Color, edge: Color) -> StyleBoxFlat:
	var box: StyleBoxFlat = _flat(color, 14, 0, false)
	box.border_color = edge
	box.border_width_bottom = 4
	return box


## Khung gỗ có cạnh dưới dày và bóng đổ mềm.
func _frame(margin: int) -> StyleBoxFlat:
	var box: StyleBoxFlat = _flat(Palette.PANEL, 28, margin + 8, true)
	box.border_color = Palette.WOOD
	box.set_border_width_all(8)
	box.border_width_bottom = 12
	box.content_margin_bottom = margin + 12
	box.shadow_size = 22
	box.shadow_offset = Vector2(0, 10)
	return box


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


func _slice(art: String, margin: int, tint: Color, padding: int = 26) -> StyleBoxTexture:
	var box: StyleBoxTexture = StyleBoxTexture.new()
	box.texture = load(SKIN + art + ".png")
	box.set_texture_margin_all(margin if padding > 0 else 0)
	box.modulate_color = tint
	box.content_margin_left = padding
	box.content_margin_right = padding
	box.content_margin_top = 8 if padding > 0 else 0
	box.content_margin_bottom = 14 if padding > 0 else 0
	return box


func _bar(art: String, tint: Color) -> StyleBoxTexture:
	var box: StyleBoxTexture = StyleBoxTexture.new()
	box.texture = load(SKIN + art + ".png")
	box.set_texture_margin_all(16)
	box.modulate_color = tint
	return box
