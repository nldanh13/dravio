class_name WelcomeScreen
extends SmallWindow
## "Khi bạn vắng mặt": tóm tắt lúc quay lại và một nút thu hết.

var _lines: Array[WelcomeRules.Line]


func _init(lines: Array[WelcomeRules.Line]) -> void:
	super("ui.wb.title")
	_lines = lines


func _draw_body(body: VBoxContainer, state: IslandState) -> void:
	var waiting: Dictionary[String, int] = WelcomeRules.waiting(state, Session.server_now())
	var harvest: bool = false
	for line: WelcomeRules.Line in _lines:
		var content: HBoxContainer = UiKit.row(16)
		content.custom_minimum_size.y = 56
		content.add_child(UiKit.image(_icon(line, waiting), 52))
		var info: VBoxContainer = UiKit.column(2)
		info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		info.alignment = BoxContainer.ALIGNMENT_CENTER
		info.add_child(UiKit.paragraph(line.text, "NumberLabel", 200))
		if line.kind == WelcomeRules.Kind.FULL and not waiting.is_empty():
			harvest = true
			info.add_child(UiKit.amounts(waiting))
		content.add_child(info)
		body.add_child(UiKit.panel("CardPanel", content))
	var action: Button = WriteLock.guard(UiKit.button(I18n.t("ui.todo.harvest_all"), _harvest, "PrimaryButton")) if harvest \
		else UiKit.button(I18n.t("ui.wb.home"), Router.back, "PrimaryButton")
	body.add_child(action)


static func _icon(line: WelcomeRules.Line, waiting: Dictionary[String, int]) -> Texture2D:
	match line.kind:
		WelcomeRules.Kind.FULL: return Art.resource_icon(waiting.keys()[0] if not waiting.is_empty() else "gold")
		WelcomeRules.Kind.EVENT: return Art.event("weekend") if line.topic.is_empty() else Art.cosmetic(line.topic)
		WelcomeRules.Kind.DONE: return Art.hud("build")
		_: return Art.resource_icon("food")


## Mất mạng thì hộp ở lại để bấm lần nữa.
func _harvest() -> void:
	if Session.send(TodoRules.HARVEST_ALL, "", ""):
		Router.back()
