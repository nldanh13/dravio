class_name ConceptTip
extends PanelContainer
## Lời giải thích ngắn hiện trên đầu màn khi người chơi gặp một khái niệm lần đầu. Không chặn thao tác: chạm chỗ khác là đóng.
## Mỗi lần mở game nói nhiều nhất [constant PER_SESSION] điều, mỗi điều chỉ một lần trên máy này (DRAGON_DISCLOSURE_V1 §3).

const PER_SESSION: int = 2
const TOPIC: String = "concepts"
const WAIT: float = 0.7
const WIDTH: float = 860.0
const TOP: float = 12.0

## Còn được nói mấy điều trong lần mở game này.
static var left: int = PER_SESSION

var _wait: Timer
var _screen: GameWindow
## Màn và tab lúc lời này hiện ra; đổi đi thì nó đóng.
var _context: String = ""


func _init() -> void:
	theme_type_variation = "WindowPanel"
	hide()
	_wait = Timer.new()
	_wait.one_shot = true
	_wait.wait_time = WAIT
	_wait.timeout.connect(_offer)
	add_child(_wait)


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_CENTER_TOP)
	grow_horizontal = Control.GROW_DIRECTION_BOTH
	Router.opened.connect(_on_opened)
	Router.changed.connect(_look)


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
	var words: VBoxContainer = UiKit.column(2)
	words.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	words.add_child(UiKit.label(I18n.t("ui.concept.%s.name" % concept), "HeadingLabel"))
	words.add_child(UiKit.paragraph(I18n.t("ui.concept.%s.text" % concept), "", WIDTH - 260))
	line.add_child(words)
	var close: Button = UiKit.button(I18n.t("ui.concept.close"), hide)
	close.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	line.add_child(close)
	add_child(line)
	custom_minimum_size.x = WIDTH
	reset_size()
	position.y = TOP
	show()
	Juice.slide_in(self, -24)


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
