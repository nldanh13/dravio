class_name RenameDragonScreen
extends SmallWindow
## Đặt tên cho rồng, miễn phí. Để trống thì rồng lại mang tên loài. Tham số: `id`.

## Giữ chữ đang gõ qua các lần hộp dựng lại.
var _typed: String = ""


func _init() -> void:
	super("ui.rename.title")


func _ready() -> void:
	var dragon: DragonState = Session.state.any_dragon(str(args["id"]))
	_typed = dragon.nickname if dragon != null else ""
	super()
	add_child(KeyboardLift.new())


func _draw_body(body: VBoxContainer, state: IslandState) -> void:
	var dragon: DragonState = state.any_dragon(str(args["id"]))
	if dragon == null:
		Router.back.call_deferred()
		return
	var field: LineEdit = LineEdit.new()
	field.text = _typed
	field.placeholder_text = I18n.name_of(dragon.species_name)
	field.max_length = TutorialFlow.NAME_INPUT_LIMIT
	field.custom_minimum_size.y = 68
	field.alignment = HORIZONTAL_ALIGNMENT_CENTER
	body.add_child(field)
	var hint: Label = UiKit.centred("", "SoftLabel")
	body.add_child(hint)
	var save: Button = UiKit.button(I18n.t("ui.rename.save"), func() -> void:
		if Session.send(WorkRules.RENAME, dragon.id, "name=" + _typed):
			Router.back(), "PrimaryButton")
	save.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	body.add_child(save)
	var check: Callable = func(text: String) -> void:
		_typed = TutorialFlow.compose_name(text)
		var error: String = TutorialFlow.leader_name_error(text) if not text.is_empty() else ""
		hint.text = I18n.t("ui.rename.hint") if error.is_empty() else I18n.t(error)
		hint.theme_type_variation = "SoftLabel" if error.is_empty() else "ErrorLabel"
		save.disabled = not error.is_empty() or _typed == dragon.nickname
	field.text_changed.connect(check)
	field.text_submitted.connect(func(_text: String) -> void: field.release_focus())
	check.call(_typed)
