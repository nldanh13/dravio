class_name Notice
extends PanelContainer
## Dòng báo ngắn ở giữa phía trên, tự ẩn sau hai giây. Nhiều việc xong cùng lúc thì báo lần lượt.

var _label: Label
var _timer: Timer
var _waiting: PackedStringArray = []


func _init() -> void:
	theme_type_variation = "ToastPanel"
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_label = UiKit.label("", "ToastLabel", HORIZONTAL_ALIGNMENT_CENTER)
	add_child(_label)
	_timer = Timer.new()
	_timer.one_shot = true
	_timer.timeout.connect(_next)
	add_child(_timer)
	hide()


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_CENTER_TOP)
	grow_horizontal = Control.GROW_DIRECTION_BOTH
	Router.opened.connect(func(_screen: Control) -> void: _place())
	Router.emptied.connect(_place)


func say(text: String, seconds: float = 2.0) -> void:
	_label.text = text
	reset_size()
	_place()
	show()
	Juice.slide_in(self, -24)
	_timer.start(seconds)


## Báo ngay khi rảnh, hoặc sau dòng đang hiện.
func add(text: String) -> void:
	if visible:
		_waiting.append(text)
	else:
		say(text)


func _next() -> void:
	hide()
	if not _waiting.is_empty():
		var text: String = _waiting[0]
		_waiting.remove_at(0)
		say(text)


## Trên đảo thì nằm dưới dải tài nguyên; đang mở màn con thì nằm trong thanh tiêu đề để không che nội dung.
func _place() -> void:
	position.y = 84.0 if Router.depth() == 0 else 38.0
