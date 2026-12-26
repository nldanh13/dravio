class_name BootProgress
extends Control
## Phần thân màn khởi động (S01): bước đang làm, thanh tải theo bước thật, một mẹo chơi, và câu báo khi mạng chậm.
## Thanh chỉ tiến, không bao giờ quay lùi, kể cả khi phải nối lại từ đầu.

const TIP_SECONDS: float = 6.0
## Một bước quá chừng này thì nói là mạng chậm.
const SLOW_SECONDS: float = 10.0
## Chỉ những mẹo đúng với bản này.
const TIPS: Array[String] = ["2", "3", "4", "5", "7", "8", "9"]
## Mép trên của thanh trong tọa độ [BootPicture]. Chữ nằm trên vệt sáng quanh đó.
const BAR_TOP: float = 499.0
## Mẹo dài hơn chừng này (đơn vị của tranh) thì xuống dòng.
const TIP_WIDTH: float = 800.0
const EDGE: float = 8.0
const STAGE_FONT: float = 25.0
const TIP_FONT: float = 20.0
## Vệt sáng sau mẹo lan ra ngoài chữ chừng này (đơn vị của tranh), vì mẹo dài chạy quá vệt sáng có sẵn trong tranh.
const GLOW: Vector2 = Vector2(90, 26)
const LEAF: Texture2D = preload("res://assets/skins/wings_v2/boot.leaf.png")


## Hai mũi tên đuổi nhau thành vòng.
class Spinner extends Control:
	const TURN: float = 2.4

	var _color: Color
	var _angle: float = 0.0

	func _init(color: Color) -> void:
		_color = color
		mouse_filter = Control.MOUSE_FILTER_IGNORE
		size_flags_vertical = Control.SIZE_SHRINK_CENTER

	func _process(delta: float) -> void:
		if not Settings.reduced_motion:
			_angle = fmod(_angle + delta * TURN, TAU)
			queue_redraw()

	func _draw() -> void:
		var radius: float = size.x * 0.36
		draw_set_transform(size * 0.5, _angle)
		for half: int in 2:
			var from: float = PI * half
			var to: float = from + PI * 0.68
			draw_arc(Vector2.ZERO, radius, from, to, 16, _color, size.x * 0.09, true)
			var tip: Vector2 = Vector2.from_angle(to)
			var ahead: Vector2 = tip.orthogonal() * -1.0
			draw_colored_polygon([tip * radius * 0.52, tip * radius * 1.48, tip * radius + ahead * radius * 0.72], _color)


var share: float = 0.0

var _stack: VBoxContainer
var _bar: BootBar
var _stage: Label
var _lead: Label
var _tip: Label
var _slow: Label
var _slow_row: HBoxContainer
var _tip_row: HBoxContainer
var _glow: GradientTexture2D = GradientTexture2D.new()
var _spinners: Array[Spinner] = []
var _leaves: Array[TextureRect] = []
var _tip_index: int
var _tip_age: float = 0.0
var _step_age: float = 0.0


func _init() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	UiKit.fill(self)
	_stack = UiKit.column(4)
	add_child(_stack)
	_stage = _words("", "HeadingLabel", Palette.TEXT, Palette.PANEL)
	_row([_stage, _spinner(Palette.MOSS)])
	_bar = BootBar.new()
	_bar.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	_stack.add_child(_bar)
	_lead = _words(I18n.t("ui.boot.tip_lead"), "NumberLabel", Palette.TEXT, Palette.PANEL)
	_tip = _words("", "SoftLabel", Palette.TEXT, Palette.PANEL)
	_tip_row = _row([_leaf(true), _lead, _tip, _leaf(false)])
	_slow = _words(I18n.t("ui.boot.slow"), "SoftLabel", Palette.TEXT_SCENE, Palette.SEA_DEEP)
	_slow_row = _row([_spinner(Palette.TEXT_SCENE), _slow])
	_slow_row.modulate.a = 0.0
	_glow.fill = GradientTexture2D.FILL_RADIAL
	_glow.fill_from = Vector2(0.5, 0.5)
	_glow.fill_to = Vector2(1.0, 0.5)
	_glow.gradient = Gradient.new()
	_glow.gradient.offsets = [0.0, 0.6, 1.0]
	_glow.gradient.colors = [Color(Palette.PANEL, 0.75), Color(Palette.PANEL, 0.6), Color(Palette.PANEL, 0.0)]
	_stack.sort_children.connect(queue_redraw)
	_tip_row.item_rect_changed.connect(queue_redraw)
	_tip_index = randi() % TIPS.size()
	resized.connect(_fit)
	_stack.minimum_size_changed.connect(_settle)
	_show_tip()
	reach(0.2, "connect")


func _ready() -> void:
	_fit()


## Chuyển sang bước [param stage] với phần đã xong [param done] (0–1).
func reach(done: float, stage: String) -> void:
	if done <= share:
		return
	share = done
	_step_age = 0.0
	_slow_row.modulate.a = 0.0
	_bar.share = share
	_stage.text = I18n.t("ui.boot.stage." + stage)


func say_slow() -> void:
	_slow_row.modulate.a = 1.0


func _process(delta: float) -> void:
	_step_age += delta
	if _step_age >= SLOW_SECONDS:
		say_slow()
	_tip_age += delta
	if _tip_age >= TIP_SECONDS:
		_tip_index = (_tip_index + 1) % TIPS.size()
		_show_tip()


func _draw() -> void:
	var reach_out: Vector2 = GLOW * _bar.unit
	var area: Rect2 = Rect2(_stack.position + _tip_row.position, _tip_row.size)
	draw_texture_rect(_glow, Rect2(area.position - reach_out, area.size + reach_out * 2.0), false)


func _show_tip() -> void:
	_tip_age = 0.0
	_tip.text = I18n.t("ui.boot.tip." + TIPS[_tip_index])
	if is_inside_tree():
		_wrap_tip()


## Mọi cỡ theo tranh, để chữ và thanh giữ đúng chỗ trong cảnh khi màn hình to nhỏ khác nhau.
func _fit() -> void:
	if size.x <= 0.0 or not is_inside_tree():
		return
	var unit: float = BootPicture.zoom(size)
	_bar.unit = unit
	UiKit.sized(_stage, roundi(STAGE_FONT * unit))
	for node: Label in [_lead, _tip, _slow] as Array[Label]:
		UiKit.sized(node, roundi(TIP_FONT * unit))
	for node: Spinner in _spinners:
		node.custom_minimum_size = Vector2.ONE * 24.0 * unit
	for node: TextureRect in _leaves:
		node.custom_minimum_size = Vector2(17, 20.5) * unit
	_wrap_tip()


func _wrap_tip() -> void:
	var font_size: int = _tip.get_theme_font_size("font_size")
	var wide: float = _tip.get_theme_font("font").get_string_size(_tip.text, HORIZONTAL_ALIGNMENT_LEFT, -1, font_size).x
	var room: float = minf(TIP_WIDTH * _bar.unit, size.x * 0.8)
	_tip.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART if wide > room else TextServer.AUTOWRAP_OFF
	# Chia thành các dòng gần bằng nhau, để chữ "Mẹo" và hai chiếc lá vẫn sát câu.
	_tip.custom_minimum_size.x = minf(room, wide / ceilf(wide / room) * 1.15) if wide > room else 0.0
	_settle()


## Thanh nằm đúng chỗ trong tranh; chữ lớn làm phần dưới dài ra thì cả khối nhích lên cho vừa màn.
func _settle() -> void:
	if not is_inside_tree():
		return
	var need: Vector2 = _stack.get_combined_minimum_size()
	var above: float = (_stack.get_child(0) as Control).get_combined_minimum_size().y + _stack.get_theme_constant("separation")
	var bar_top: float = BootPicture.place(Rect2(0, BAR_TOP, 0, 0), size).position.y
	_stack.size = need
	_stack.position = Vector2((size.x - need.x) * 0.5, minf(bar_top - above, size.y - need.y - EDGE))
	queue_redraw()


func _words(text: String, variation: String, color: Color, edge: Color) -> Label:
	var node: Label = UiKit.label(text, variation, HORIZONTAL_ALIGNMENT_CENTER)
	node.add_theme_color_override("font_color", color)
	node.add_theme_color_override("font_outline_color", Color(edge, 0.75))
	node.add_theme_constant_override("outline_size", 8)
	return node


func _row(parts: Array[Control]) -> HBoxContainer:
	var row: HBoxContainer = UiKit.row(8)
	row.alignment = BoxContainer.ALIGNMENT_CENTER
	for part: Control in parts:
		row.add_child(part)
	_stack.add_child(row)
	return row


func _spinner(color: Color) -> Spinner:
	var node: Spinner = Spinner.new(color)
	_spinners.append(node)
	return node


func _leaf(flipped: bool) -> TextureRect:
	var node: TextureRect = TextureRect.new()
	node.texture = LEAF
	node.flip_h = flipped
	node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	node.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	node.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_leaves.append(node)
	return node
