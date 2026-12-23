class_name Notice
extends PanelContainer
## Dòng báo ngắn ở giữa phía trên, tự ẩn sau hai giây.

var _label: Label
var _timer: Timer


func _init() -> void:
	theme_type_variation = "ToastPanel"
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_label = UiKit.label("", "ToastLabel", HORIZONTAL_ALIGNMENT_CENTER)
	add_child(_label)
	_timer = Timer.new()
	_timer.one_shot = true
	_timer.timeout.connect(hide)
	add_child(_timer)
	hide()


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_CENTER_TOP)
	grow_horizontal = Control.GROW_DIRECTION_BOTH


func say(text: String, seconds: float = 2.0) -> void:
	_label.text = text
	reset_size()
	# Trên đảo thì nằm dưới dải tài nguyên; đang mở màn con thì nằm trong thanh tiêu đề để không che nội dung.
	position.y = 84.0 if Router.depth() == 0 else 38.0
	show()
	Juice.slide_in(self, -24)
	_timer.start(seconds)
