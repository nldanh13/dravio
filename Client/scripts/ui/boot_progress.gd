class_name BootProgress
extends VBoxContainer
## Phần thân màn khởi động (S01): thanh tải theo bước thật, một mẹo chơi, và câu báo khi mạng chậm.
## Thanh chỉ tiến, không bao giờ quay lùi, kể cả khi phải nối lại từ đầu.

const WIDTH: float = 640.0
const TIP_SECONDS: float = 6.0
## Một bước quá chừng này thì nói là mạng chậm.
const SLOW_SECONDS: float = 10.0
## Chỉ những mẹo đúng với bản này.
const TIPS: Array[String] = ["2", "3", "4", "5", "7", "8", "9"]

var share: float = 0.0

var _bar: ProgressBar
var _stage: Label
var _tip: Label
var _slow: Label
var _tip_index: int
var _tip_age: float = 0.0
var _step_age: float = 0.0


func _init() -> void:
	add_theme_constant_override("separation", 14)
	_stage = UiKit.label("", "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER)
	add_child(_stage)
	_bar = UiKit.bar(0.0)
	_bar.custom_minimum_size = Vector2(WIDTH, 16)
	_bar.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	add_child(_bar)
	_tip = UiKit.paragraph("", "SoftLabel", WIDTH)
	_tip.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	# Chừa sẵn hai dòng để logo không nhảy khi mẹo dài ngắn khác nhau.
	_tip.custom_minimum_size.y = 76
	add_child(_tip)
	_slow = UiKit.label(I18n.t("ui.boot.slow"), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER)
	_slow.modulate.a = 0.0
	add_child(_slow)
	_tip_index = randi() % TIPS.size()
	_show_tip()
	reach(0.2, "connect")


## Chuyển sang bước [param stage] với phần đã xong [param done] (0–1).
func reach(done: float, stage: String) -> void:
	if done <= share:
		return
	share = done
	_step_age = 0.0
	_slow.modulate.a = 0.0
	_bar.value = _bar.max_value * share
	_stage.text = I18n.t("ui.boot.stage." + stage)


func say_slow() -> void:
	_slow.modulate.a = 1.0


func _process(delta: float) -> void:
	_step_age += delta
	if _step_age >= SLOW_SECONDS:
		say_slow()
	_tip_age += delta
	if _tip_age >= TIP_SECONDS:
		_tip_index = (_tip_index + 1) % TIPS.size()
		_show_tip()


func _show_tip() -> void:
	_tip_age = 0.0
	_tip.text = I18n.t("ui.boot.tip." + TIPS[_tip_index])
