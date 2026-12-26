class_name ConceptTip
extends PanelContainer
## Lời giải thích ngắn nằm đè thanh tiêu đề khi người chơi gặp một khái niệm lần đầu, để nội dung và nút đóng vẫn thấy.
## Không chặn thao tác: chạm chỗ khác là đóng.
## Mỗi lần mở game nói nhiều nhất [constant PER_SESSION] điều, mỗi điều chỉ một lần trên máy này (DRAGON_DISCLOSURE_V1 §3).

const PER_SESSION: int = 2
const TOPIC: String = "concepts"
const WAIT: float = 0.7
const GAP: float = 8.0

## Còn được nói mấy điều trong lần mở game này.
static var left: int = PER_SESSION

var _wait: Timer
var _screen: GameWindow
## Màn và tab lúc lời này hiện ra; đổi đi thì nó đóng.
var _context: String = ""


func _init() -> void:
	theme_type_variation = "CardPanel"
	hide()
	_wait = Timer.new()
	_wait.one_shot = true
	_wait.wait_time = WAIT
	_wait.timeout.connect(_offer)
	add_child(_wait)


func _ready() -> void:
	Router.opened.connect(_on_opened)
	Router.changed.connect(_look)
	resized.connect(_sit)


func _on_opened(screen: Control) -> void:
	_screen = screen as GameWindow
	if _screen != null:
		_screen.drawn.connect(_look)


## Màn vừa đổi hoặc vừa dựng lại.
func _look() -> void:
	if visible and _context != _place():
		hide()
	if left > 0 and not visible and _wait.is_stopped() and is_inside_tree():
		_wait.start()


func _offer() -> void:
	var state: IslandState = Session.state
	if state == null or left <= 0 or visible or Session.is_busy() or Session.link != Session.Link.ONLINE:
		return
	if not is_instance_valid(_screen) or not _screen.is_visible_in_tree() or _screen.has_dialog():
		return
	var told: PackedStringArray = SeenItems.noted(TOPIC, state)
	for concept: String in ConceptRules.around(Router.current(), _tab(), _dragon(state), state):
		if not told.has(concept):
			SeenItems.note(TOPIC, state, concept)
			left -= 1
			_show(concept)
			return


func _show(concept: String) -> void:
	_context = _place()
	for part: Node in get_children():
		if part != _wait:
			part.queue_free()
	var line: HBoxContainer = UiKit.row(16)
	var title: Label = UiKit.label(I18n.t("ui.concept.%s.name" % concept), "HeadingLabel")
	line.add_child(title)
	# Cỡ này để câu ba dòng ở thứ tiếng dài vẫn vừa thanh tiêu đề.
	var words: Label = UiKit.sized(UiKit.paragraph(I18n.t("ui.concept.%s.text" % concept), "", 200), 21)
	words.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(words)
	var close: Button = UiKit.button(I18n.t("ui.concept.close"), hide)
	close.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	line.add_child(close)
	add_child(line)
	words.minimum_size_changed.connect(reset_size, CONNECT_DEFERRED)
	# Thẻ mỏng hơn thẻ thường để nằm gọn trong thanh tiêu đề. Lấy lại từ giao diện mỗi lần vì tương phản cao đổi kiểu thẻ.
	remove_theme_stylebox_override("panel")
	var thin: StyleBox = get_theme_stylebox("panel").duplicate()
	thin.content_margin_top = 8
	thin.content_margin_bottom = 10
	add_theme_stylebox_override("panel", thin)
	var room: Rect2 = _screen.title_room()
	custom_minimum_size = Vector2(room.size.x - GAP, room.size.y)
	# Chữ xuống dòng cần biết bề ngang thật trước, nếu không nó đòi chiều cao của một cột hẹp.
	words.custom_minimum_size.x = maxf(200, custom_minimum_size.x - get_theme_stylebox("panel").get_minimum_size().x - 32
		- title.get_combined_minimum_size().x - close.get_combined_minimum_size().x)
	words.size.x = words.custom_minimum_size.x
	reset_size()
	_sit()
	show()
	Juice.slide_in(self, -24)


## Đáy ngang đáy thanh tiêu đề: cao hơn thanh thì tràn lên trên, không che nội dung.
func _sit() -> void:
	if is_instance_valid(_screen):
		var room: Rect2 = _screen.title_room()
		global_position = Vector2(room.position.x, maxf(4.0, room.end.y - size.y))


## Chạm ra ngoài thì đóng, cú chạm vẫn tới nút bên dưới.
func _input(event: InputEvent) -> void:
	var tap: InputEventMouseButton = event as InputEventMouseButton
	if visible and tap != null and tap.pressed and not get_global_rect().has_point(tap.position):
		hide()


func _place() -> String:
	return "%s/%s" % [Router.current(), _tab()]


func _tab() -> String:
	return (_screen as DragonScreen).current_tab() if is_instance_valid(_screen) and _screen is DragonScreen else ""


func _dragon(state: IslandState) -> DragonState:
	return state.any_dragon((_screen as DragonScreen).dragon_id()) if _screen is DragonScreen else null
