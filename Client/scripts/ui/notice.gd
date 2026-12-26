class_name Notice
extends PanelContainer
## Dòng báo ngắn ở giữa phía trên, tự ẩn sau hai giây. Nhiều việc xong cùng lúc thì báo lần lượt.
## Có việc gỡ được ngay thì kèm một nút mở đúng màn (UX06 §2); chỉ nút đó nhận chạm.

const STEP_SECONDS: float = 5.0
const GAP: int = 16

var _label: Label
var _step: Button
var _go: Callable
var _timer: Timer
var _waiting: PackedStringArray = []
var _cards: GainCards


func _init() -> void:
	theme_type_variation = "ToastPanel"
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_label = UiKit.label("", "ToastLabel", HORIZONTAL_ALIGNMENT_CENTER)
	_label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_step = UiKit.button("", _take_step)
	_step.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	_step.hide()
	var line: HBoxContainer = UiKit.row(GAP)
	line.mouse_filter = Control.MOUSE_FILTER_IGNORE
	line.add_child(_label)
	line.add_child(_step)
	add_child(line)
	_timer = Timer.new()
	_timer.one_shot = true
	_timer.timeout.connect(_next)
	add_child(_timer)
	hide()


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_CENTER_TOP)
	grow_horizontal = Control.GROW_DIRECTION_BOTH
	if get_parent_control() != null:
		get_parent_control().resized.connect(_fit_text)
	else:
		get_viewport().size_changed.connect(_fit_text)
	Settings.text_scaled.connect(_fit_text)
	_label.minimum_size_changed.connect(reset_size, CONNECT_DEFERRED)
	Router.opened.connect(func(_screen: Control) -> void: _place())
	Router.emptied.connect(_place)


## Thẻ quà và dòng báo cùng một chỗ ở mép trên nên thay phiên nhau: thẻ hiện trước, lời báo chờ thẻ bay đi.
## Câu trả lời cho cú chạm mới thì không chờ, thẻ cũ nhường chỗ.
func share_lane(cards: GainCards) -> void:
	_cards = cards
	cards.lined_up.connect(_give_way)
	cards.visibility_changed.connect(func() -> void:
		if not visible and not cards.visible:
			_next())


func _give_way() -> void:
	if not visible:
		return
	# Lời báo có nút gỡ lỗi thì người chơi cần hơn là thẻ quà.
	if _step.visible:
		_cards.hide()
		return
	_waiting.insert(0, _label.text)
	_timer.stop()
	hide()


func _is_lane_taken() -> bool:
	return _cards != null and _cards.in_lane()


func say(text: String, seconds: float = 2.0) -> void:
	_step.hide()
	_show(text, seconds)


## Báo kèm nút [param caption]; chạm thì ẩn dòng báo rồi chạy [param go].
func offer(text: String, caption: String, go: Callable) -> void:
	_step.text = caption
	_go = go
	_step.show()
	_show(text, STEP_SECONDS)


func _take_step() -> void:
	_timer.stop()
	_next()
	_go.call()


func _show(text: String, seconds: float) -> void:
	_label.text = text
	_fit_text()
	_place()
	show()
	if _is_lane_taken():
		_cards.hide()
	Juice.slide_in(self, -24)
	_timer.start(seconds)


## Đo lại từng lời báo để câu ngắn sau câu dài không giữ bề ngang cũ.
func _fit_text() -> void:
	_label.custom_minimum_size.x = 0.0
	_label.autowrap_mode = TextServer.AUTOWRAP_OFF
	var padding := get_theme_stylebox("panel").get_minimum_size().x
	var width := get_parent_control().size.x if get_parent_control() != null else get_viewport_rect().size.x
	if _step.visible:
		padding += _step.get_combined_minimum_size().x + GAP
	var room := maxf(1.0, width - padding)
	if _label.get_minimum_size().x > room:
		_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		_label.custom_minimum_size.x = room
	reset_size()


## Báo ngay khi rảnh, hoặc sau dòng đang hiện.
func add(text: String) -> void:
	if visible or _is_lane_taken():
		_waiting.append(text)
	else:
		say(text)


func _next() -> void:
	hide()
	if not _waiting.is_empty() and not _is_lane_taken():
		var text: String = _waiting[0]
		_waiting.remove_at(0)
		say(text)


## Trên đảo thì nằm dưới dải tài nguyên; đang mở màn con thì nằm trong thanh tiêu đề để không che nội dung.
func _place() -> void:
	position.y = 84.0 if Router.depth() == 0 else 38.0
