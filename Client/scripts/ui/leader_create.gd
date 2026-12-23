class_name LeaderCreate
extends Control
## Tạo thủ lĩnh: chọn mẫu và đặt tên.

signal submitted(payload: String)

const BLEED: float = 400.0

var _model: String = ""
var _name: LineEdit
var _hint: Label
var _submit: Button
var _choices: Dictionary[String, Button] = {}


func _ready() -> void:
	UiKit.fill(self)
	hide()


func open() -> void:
	UiKit.clear(self)
	_choices.clear()
	_model = ""
	var scrim: ColorRect = ColorRect.new()
	scrim.color = Palette.SCRIM
	UiKit.fill(scrim)
	# Nền tối phủ cả phần tai thỏ, còn hộp nội dung vẫn ở trong vùng an toàn.
	for side: Side in [SIDE_LEFT, SIDE_TOP]:
		scrim.set_offset(side, -BLEED)
	for side: Side in [SIDE_RIGHT, SIDE_BOTTOM]:
		scrim.set_offset(side, BLEED)
	add_child(scrim)
	var content: VBoxContainer = UiKit.column(16)
	content.add_child(UiKit.label(I18n.t("ui.lc.title"), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var models: HBoxContainer = UiKit.row(24)
	models.alignment = BoxContainer.ALIGNMENT_CENTER
	var group: ButtonGroup = ButtonGroup.new()
	for model: String in ["f", "m"]:
		var choice: Button = UiKit.button("", _choose.bind(model), "TabButton")
		choice.toggle_mode = true
		choice.button_group = group
		choice.custom_minimum_size = Vector2(230, 250)
		choice.accessibility_name = I18n.t("ui.lc.model." + model)
		var stack: VBoxContainer = UiKit.column(4)
		UiKit.fill(stack)
		stack.alignment = BoxContainer.ALIGNMENT_CENTER
		stack.add_child(UiKit.image(Art.texture("portrait.leader." + model), 190))
		stack.add_child(UiKit.label(I18n.t("ui.lc.model." + model), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
		choice.add_child(stack)
		_choices[model] = choice
		models.add_child(choice)
	content.add_child(models)
	_name = LineEdit.new()
	_name.placeholder_text = I18n.t("ui.lc.name")
	_name.max_length = 16
	_name.custom_minimum_size = Vector2(520, 68)
	_name.alignment = HORIZONTAL_ALIGNMENT_CENTER
	_name.text_changed.connect(func(_text: String) -> void: _validate())
	_name.text_submitted.connect(func(_text: String) -> void: _name.release_focus())
	content.add_child(_name)
	_hint = UiKit.label("", "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER)
	content.add_child(_hint)
	_submit = UiKit.button(I18n.t("ui.godot.start"), _send, "PrimaryButton")
	content.add_child(_submit)
	var center: CenterContainer = CenterContainer.new()
	UiKit.fill(center)
	center.add_child(UiKit.panel("WindowPanel", content))
	center.add_child(KeyboardLift.new())
	add_child(center)
	show()
	_validate()


func _choose(model: String) -> void:
	_model = model
	_validate()


func _validate() -> void:
	var error: String = ""
	var hint: String = I18n.t("ui.lc.name_hint", {"min": "3", "max": "16"})
	if _model.is_empty():
		hint = I18n.t("ui.lc.need_model")
	elif not _name.text.is_empty():
		error = TutorialFlow.leader_name_error(_name.text)
	_hint.text = hint if error.is_empty() else I18n.t(error)
	_hint.theme_type_variation = "SoftLabel" if error.is_empty() else "ErrorLabel"
	_submit.disabled = _model.is_empty() or _name.text.is_empty() or not error.is_empty()


func _send() -> void:
	submitted.emit("template=%s&name=%s" % [_model, _name.text])
