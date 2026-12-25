class_name TutorialPanel
extends Control
## Lời thoại của 11 bước hướng dẫn. Bước nào chạm vào đảo thì chỉ hiện lời; bước nào cần bấm thì có đúng một nút vàng.

signal act(payload: String)

const DIALOGUE_WIDTH: float = 520.0

var _bubble: PanelContainer
var _content: HBoxContainer
var _create: LeaderCreate
var _shown: String = ""
var _words: Label
var _countdown: Label
var _tick: Timer


func _ready() -> void:
	UiKit.fill(self)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_content = UiKit.row(18)
	_bubble = UiKit.panel("", _content)
	_bubble.set_anchors_and_offsets_preset(Control.PRESET_CENTER_BOTTOM)
	_bubble.grow_horizontal = Control.GROW_DIRECTION_BOTH
	_bubble.grow_vertical = Control.GROW_DIRECTION_BEGIN
	_bubble.offset_bottom = -28
	add_child(_bubble)
	resized.connect(_fit_bubble)
	Settings.text_scaled.connect(_fit_bubble)
	_create = LeaderCreate.new()
	_create.submitted.connect(act.emit)
	add_child(_create)
	_tick = Timer.new()
	_tick.timeout.connect(_on_tick)
	add_child(_tick)
	hide()


func refresh(step: TutorialFlow.Step) -> void:
	visible = step != null
	var key: String = step.id + I18n.locale if step != null else ""
	if key == _shown:
		return
	_shown = key
	_tick.stop()
	_countdown = null
	_words = null
	_create.hide()
	_bubble.hide()
	UiKit.clear(_content)
	if step == null:
		return
	if step.id == "TUT_003":
		_create.open()
		return
	_bubble.show()
	if step.number >= 6:
		_content.add_child(UiKit.image(Art.species(TutorialFlow.FIRST_SPECIES), 92))
	_words = UiKit.paragraph(I18n.t(step.text_key), "HeadingLabel", DIALOGUE_WIDTH)
	_content.add_child(_words)
	match step.id:
		"TUT_002":
			_content.add_child(UiKit.button(I18n.t("ui.tut.skip"), act.emit.bind("mode=skip")))
			_content.add_child(UiKit.button(I18n.t("ui.godot.start"), act.emit.bind("mode=complete"), "PrimaryButton"))
		"TUT_006":
			_countdown = _words
			_on_tick()
			_tick.start(0.5)
		"TUT_011":
			_content.add_child(UiKit.button(I18n.t("ui.godot.done"), act.emit.bind(""), "PrimaryButton"))
	_fit_bubble()


## Giữ đủ chỗ cho nút và hình rồng, cho lời thoại xuống dòng trong vùng an toàn.
func _fit_bubble() -> void:
	if _words == null:
		return
	var fixed: float = _bubble.get_combined_minimum_size().x - _words.custom_minimum_size.x
	_words.custom_minimum_size.x = clampf(size.x - fixed, 0.0, DIALOGUE_WIDTH)
	_bubble.reset_size()


func _on_tick() -> void:
	var job: JobState = Session.state.hatch_job() if Session.state != null else null
	if job == null or _countdown == null:
		return
	var left: int = job.seconds_left(Session.server_now())
	_countdown.text = I18n.t("ui.tut.hatching", {"s": str(left)})
	if left <= 0:
		act.emit("job_id=" + job.id)
